use std::future::{Future, IntoFuture};
use std::pin::Pin;
use std::sync::{Arc, Mutex};
use std::task::{Context, Poll};
use std::time::Duration;

use tokio::sync::watch;

use crate::call::{Decoder, decode_result, no_connection};
use crate::client::check_blocking;
use crate::error::{StreamError, encoding_error, server_error};
use crate::{Call, Connection, Error, Result, codec, schema};

/// The state of a stream on the server, which every handle to it shares
pub(crate) struct StreamState {
    id: u64,
    // Whether the stream is an event's, which counts its firings
    event: bool,
    inner: Mutex<Inner>,
    // Sent on each change, to wake the tasks waiting on the stream
    changed: watch::Sender<()>,
    // Whether a value decodes as the stream's type
    check: Check,
}

type Check = Box<dyn Fn(&[u8]) -> bool + Send + Sync>;

/// The check that a value decodes as the type of a stream's decoder
pub(crate) fn check<T: 'static>(decode: Decoder<T>) -> Check {
    Box::new(move |data| decode(None, Some(data)).is_ok())
}

/// The decoder of an event's stream
fn event_value(client: Option<&Connection>, data: Option<&[u8]>) -> Result<bool> {
    codec::result(client, data, codec::dec_bool)
}

/// Waits up to a timeout for a future, false when the timeout passes first
async fn timed(timeout: Duration, future: impl Future<Output = Result<()>>) -> Result<bool> {
    match tokio::time::timeout(timeout, future).await {
        Ok(result) => result.map(|_| true),
        Err(_) => Ok(false),
    }
}

struct Inner {
    // The latest result
    value: Option<Arc<schema::ProcedureResult>>,
    // The number of values the stream has had, and the number read or waited for
    version: u64,
    seen: u64,
    // The number of an event's firings, and the number waited for
    firings: u64,
    seen_firings: u64,
    // The error that ended the stream, and whether the end discards an unseen firing and ends
    // an iteration with no error, as a remove or a close does
    error: Option<Error>,
    discard: bool,
    rate: f32,
}

impl StreamState {
    fn new(id: u64, event: bool, check: Check) -> Arc<Self> {
        Arc::new(Self {
            id,
            event,
            inner: Mutex::new(Inner {
                value: None,
                version: 0,
                seen: 0,
                firings: 0,
                seen_firings: 0,
                error: None,
                discard: false,
                rate: 0.0,
            }),
            changed: watch::Sender::new(()),
            check,
        })
    }

    fn lock(&self) -> std::sync::MutexGuard<'_, Inner> {
        self.inner.lock().unwrap()
    }

    /// Takes a result of the stream. An error ends the stream, and a value that fails to
    /// decode is dropped. True if the result ended the stream.
    fn apply(&self, result: schema::ProcedureResult) -> bool {
        if let Some(e) = &result.error {
            self.end(server_error(e), false);
            return true;
        }
        // A null is kept, so that reading it at a type that cannot hold null fails
        if !result.is_null && !(self.check)(&result.value) {
            return false;
        }
        {
            let mut inner = self.lock();
            if inner.error.is_some() {
                return false;
            }
            if self.event && codec::dec_bool(None, &result.value).unwrap_or(false) {
                inner.firings += 1;
            }
            inner.value = Some(Arc::new(result));
            inner.version += 1;
        }
        self.changed.send_replace(());
        false
    }

    /// Ends the stream with an error, unless it has ended already. A discarding end drops an
    /// unseen firing. True if it ended the stream.
    pub(crate) fn end(&self, error: Error, discard: bool) -> bool {
        {
            let mut inner = self.lock();
            if inner.error.is_some() {
                return false;
            }
            inner.error = Some(error);
            inner.discard = discard;
        }
        self.changed.send_replace(());
        true
    }

    /// Waits until the condition holds of the stream, and returns what it gives
    async fn wait_until<R>(&self, mut condition: impl FnMut(&mut Inner) -> Option<R>) -> R {
        let mut changed = self.changed.subscribe();
        loop {
            if let Some(x) = condition(&mut self.lock()) {
                return x;
            }
            // The sender lives as long as the state
            let _ = changed.changed().await;
        }
    }
}

/// The latest result of a stream and its version, once it has one, which marks it read
fn latest(inner: &mut Inner) -> Option<Result<(Arc<schema::ProcedureResult>, u64)>> {
    if let Some(e) = &inner.error {
        return Some(Err(e.clone()));
    }
    let value = inner.value.clone()?;
    inner.seen = inner.version;
    Some(Ok((value, inner.version)))
}

/// Whether a stream has a value past the versions seen, which marks it seen
fn changed_since(seen: u64) -> impl FnMut(&mut Inner) -> Option<Result<()>> {
    move |inner| {
        if let Some(e) = &inner.error {
            return Some(Err(e.clone()));
        }
        if inner.version > seen {
            inner.seen = inner.seen.max(inner.version);
            return Some(Ok(()));
        }
        None
    }
}

/// Whether an event has fired past the firings seen, which marks the firing seen
fn fired_since(seen: u64) -> impl FnMut(&mut Inner) -> Option<Result<()>> {
    move |inner| {
        // An end that discards drops an unseen firing
        if inner.firings > seen && !inner.discard {
            inner.seen_firings = inner.seen_firings.max(inner.firings);
            return Some(Ok(()));
        }
        inner.error.clone().map(Err)
    }
}

/// Passes each result of a stream update to its stream. An update for an id the client holds
/// no stream for is dropped. A stream that an error ends leaves the registry, as the server
/// removes it.
pub(crate) fn update(client: &Connection, update: schema::StreamUpdate) {
    let results: Vec<_> = {
        let state = client.state();
        update
            .results
            .into_iter()
            .filter_map(|x| Some((state.streams.get(&x.id)?.clone(), x.result?)))
            .collect()
    };
    for (stream, result) in results {
        if stream.apply(result) {
            unregister(client, &stream);
        }
    }
}

/// Drops a stream from the connection's registry
fn unregister(client: &Connection, stream: &Arc<StreamState>) {
    let mut state = client.state();
    if state
        .streams
        .get(&stream.id)
        .is_some_and(|x| Arc::ptr_eq(x, stream))
    {
        state.streams.remove(&stream.id);
    }
}

/// The state of the stream with an id the server returned, registered with the connection.
/// A connection that has ended ends the stream.
fn register(client: &Connection, id: u64, event: bool, check: Check) -> Arc<StreamState> {
    let stream = StreamState::new(id, event, check);
    let mut state = client.state();
    match state.error.clone() {
        // As end_calls ends the streams, a close discarding the unseen firings
        Some(error) => {
            let close = error.is_closed();
            stream.end(error, close);
        }
        None => {
            state.streams.insert(id, stream.clone());
        }
    }
    stream
}

/// Calls a procedure that adds a stream, and registers the stream as its result arrives,
/// before the reader reads the stream's first update. A caller that stops waiting leaves the
/// stream with no handle, so the stream is removed.
async fn add(
    client: &Connection,
    call: schema::ProcedureCall,
    event: bool,
    check: Check,
) -> Result<Handle> {
    let slot: Arc<Mutex<Slot>> = Arc::new(Mutex::new(Slot::Waiting));
    let hook_slot = slot.clone();
    let _guard = AddGuard {
        client,
        slot: &slot,
    };
    let result = client
        .submit(
            call,
            Some(Box::new(move |client, result| {
                if let Ok(id) = decode_result(client, result, stream_id) {
                    let mut slot = hook_slot.lock().unwrap();
                    match *slot {
                        Slot::Abandoned => client.send(remove_call(id)),
                        _ => *slot = Slot::Registered(register(client, id, event, check)),
                    }
                }
            })),
        )?
        .await?;
    decode_result(client, &result, stream_id)?;
    let Slot::Registered(state) = std::mem::replace(&mut *slot.lock().unwrap(), Slot::Waiting)
    else {
        return Err(encoding_error("the stream was not registered"));
    };
    Ok(Handle {
        client: client.clone(),
        state,
    })
}

/// The id of a stream, from the result of the call that adds it
fn stream_id(client: Option<&Connection>, data: Option<&[u8]>) -> Result<u64> {
    codec::result(client, data, codec::dec_uint64)
}

/// The stream an add registers, once its result arrives
enum Slot {
    Waiting,
    Registered(Arc<StreamState>),
    // The caller stopped waiting before the result arrived
    Abandoned,
}

/// Removes the stream of an add whose caller stopped waiting, or has the hook remove it when
/// its result arrives. After a completed add the slot is empty, and the guard does nothing.
struct AddGuard<'a> {
    client: &'a Connection,
    slot: &'a Mutex<Slot>,
}

impl Drop for AddGuard<'_> {
    fn drop(&mut self) {
        let registered = std::mem::replace(&mut *self.slot.lock().unwrap(), Slot::Abandoned);
        if let Slot::Registered(state) = registered {
            drop(Handle {
                client: self.client.clone(),
                state,
            });
        }
    }
}

/// The handle to a stream, which every `Stream` and `Event` of it shares. Dropping it, with
/// the last of them, removes the stream.
struct Handle {
    client: Connection,
    state: Arc<StreamState>,
}

impl Handle {
    /// Waits for a condition of the stream, blocking the thread. A condition that holds
    /// already returns from the calling thread.
    fn wait_blocking<R: Send + 'static>(
        &self,
        mut condition: impl FnMut(&mut Inner) -> Option<Result<R>> + Send + 'static,
    ) -> Result<R> {
        check_blocking();
        if let Some(x) = condition(&mut self.state.lock()) {
            return x;
        }
        let state = self.state.clone();
        self.client
            .block_on(async move { state.wait_until(condition).await })
    }

    async fn remove(&self) -> Result<()> {
        if !self.end_removed() {
            return Ok(());
        }
        let result = self
            .client
            .submit(remove_call(self.state.id), None)?
            .await?;
        decode_result(&self.client, &result, codec::result_void)
    }

    /// Ends the stream as removed, and stops its updates. False if it has ended already.
    fn end_removed(&self) -> bool {
        let error = Error::Stream(StreamError {
            message: "the stream was removed".into(),
        });
        let ended = self.state.end(error, true);
        if ended {
            unregister(&self.client, &self.state);
        }
        ended
    }
}

impl Drop for Handle {
    fn drop(&mut self) {
        if self.end_removed() {
            self.client.send(remove_call(self.state.id));
        }
    }
}

/// The message of a call of a procedure of the KRPC service, with its arguments
fn krpc_call(
    procedure: &str,
    arguments: impl IntoIterator<Item = Option<Result<schema::Argument>>>,
) -> Result<schema::ProcedureCall> {
    crate::call::call(None, "KRPC", procedure, codec::result_void, arguments).procedure_call()
}

fn remove_call(id: u64) -> schema::ProcedureCall {
    krpc_call(
        "RemoveStream",
        [Some(codec::arg(0, &id, codec::enc_uint64))],
    )
    .expect("the call encodes")
}

/// A stream of the value of a call, which the server sends as the value changes. Clones are
/// the same stream. Dropping the last handle to a stream removes it.
///
/// A stream is also a [`futures_core::Stream`] of its values. Each item is the latest value,
/// so a slow reader skips the values in between. A stream that is removed, or whose client is
/// closed, ends the iteration. One that fails yields its error, then ends.
#[must_use = "a stream is removed when its last handle is dropped"]
pub struct Stream<T> {
    handle: Arc<Handle>,
    decode: Decoder<T>,
    // The latest value [`Stream::borrow`] decoded, with its version
    borrowed: Mutex<Option<(u64, Arc<T>)>>,
    // The version the stream's iteration has yielded, ENDED once it has ended, and its wait
    // for the next
    cursor: u64,
    // In a mutex only so that the stream is Sync, as poll_next has the future by &mut
    next: Option<Mutex<NextFuture<T>>>,
}

/// The cursor of an iteration that has ended
const ENDED: u64 = u64::MAX;

/// The next item of an iteration, and the cursor after it
type NextFuture<T> = Pin<Box<dyn Future<Output = (Option<Result<T>>, u64)> + Send>>;

impl<T> Clone for Stream<T> {
    fn clone(&self) -> Self {
        Self {
            handle: self.handle.clone(),
            decode: self.decode,
            borrowed: Mutex::new(None),
            cursor: 0,
            next: None,
        }
    }
}

impl<T> std::fmt::Debug for Stream<T> {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        write!(f, "Stream({})", self.handle.state.id)
    }
}

impl<T> PartialEq for Stream<T> {
    fn eq(&self, other: &Self) -> bool {
        Arc::ptr_eq(&self.handle, &other.handle)
    }
}

impl<T> Eq for Stream<T> {}

impl<T> std::hash::Hash for Stream<T> {
    fn hash<H: std::hash::Hasher>(&self, state: &mut H) {
        Arc::as_ptr(&self.handle).hash(state);
    }
}

impl<T: Send + Sync + 'static> Call<T> {
    /// Adds a stream of the call, blocking the thread. The stream runs until it is removed
    /// or the connection ends.
    pub fn stream(self) -> Result<Stream<T>> {
        let client = self.connection().cloned().ok_or_else(no_connection)?;
        client.block_on(self.stream_async())
    }

    /// Adds a stream of the call. The async form of [`Call::stream`].
    ///
    /// Cancel safe: a dropped future removes the stream its response adds.
    pub async fn stream_async(self) -> Result<Stream<T>> {
        let (client, call, decode) = self.parts()?;
        let request = krpc_call(
            "AddStream",
            [Some(codec::arg(0, &call, codec::enc_message))],
        )?;
        add_stream(&client, request, decode).await
    }
}

/// Adds a stream with a call of the procedure that adds it, `AddStream` or another
pub(crate) async fn add_stream<T: Send + Sync + 'static>(
    client: &Connection,
    request: schema::ProcedureCall,
    decode: Decoder<T>,
) -> Result<Stream<T>> {
    let handle = add(client, request, false, check(decode)).await?;
    Ok(Stream::from_handle(Arc::new(handle), decode))
}

impl<T: 'static> Stream<T> {
    fn from_handle(handle: Arc<Handle>, decode: Decoder<T>) -> Self {
        Self {
            handle,
            decode,
            borrowed: Mutex::new(None),
            cursor: 0,
            next: None,
        }
    }

    /// The server's id for the stream.
    pub fn id(&self) -> u64 {
        self.handle.state.id
    }

    /// The stream's latest result and its version, once it has one, which marks it read
    async fn latest(&self) -> Result<(Arc<schema::ProcedureResult>, u64)> {
        self.handle.state.wait_until(latest).await
    }

    /// The stream's latest value. The async form of [`Stream::get`].
    ///
    /// Cancel safe.
    pub async fn get_async(&self) -> Result<T> {
        let (result, _) = self.latest().await?;
        decode_result(&self.handle.client, &result, self.decode)
    }

    /// The stream's latest value, shared. The async form of [`Stream::borrow`].
    ///
    /// Cancel safe.
    pub async fn borrow_async(&self) -> Result<StreamRef<T>> {
        let (result, version) = self.latest().await?;
        self.borrowed(result, version)
    }

    /// A guard of the value of a result, decoding it unless it is the value already decoded
    fn borrowed(&self, result: Arc<schema::ProcedureResult>, version: u64) -> Result<StreamRef<T>> {
        let mut borrowed = self.borrowed.lock().unwrap();
        if let Some((x, value)) = borrowed.as_ref()
            && *x == version
        {
            return Ok(StreamRef(value.clone()));
        }
        let value = Arc::new(decode_result(&self.handle.client, &result, self.decode)?);
        *borrowed = Some((version, value.clone()));
        Ok(StreamRef(value))
    }

    /// Waits for the stream's next value. The async form of [`Stream::changed`].
    ///
    /// Cancel safe: a dropped future marks no value as seen.
    pub async fn changed_async(&self) -> Result<()> {
        let state = &self.handle.state;
        // The values seen when the wait began, so that each of several waits returns on a
        // value
        let seen = state.lock().seen;
        state.wait_until(changed_since(seen)).await
    }

    /// The stream's rate, in Hertz. Zero is no limit.
    pub fn rate(&self) -> f32 {
        self.handle.state.lock().rate
    }

    /// Sets the stream's rate, in Hertz. The async form of [`Stream::set_rate`].
    ///
    /// Not cancel safe: a dropped future may leave the rate set or unset.
    pub async fn set_rate_async(&self, rate: f32) -> Result<()> {
        let call = krpc_call(
            "SetStreamRate",
            [
                Some(codec::arg(0, &self.handle.state.id, codec::enc_uint64)),
                Some(codec::arg(1, &rate, codec::enc_float)),
            ],
        )?;
        // The reader stores the rate as the response arrives, so that of two sets the later
        // response wins, as on the server
        let state = self.handle.state.clone();
        let result = self
            .handle
            .client
            .submit(
                call,
                Some(Box::new(move |_, result| {
                    if result.error.is_none() {
                        state.lock().rate = rate;
                    }
                })),
            )?
            .await?;
        decode_result(&self.handle.client, &result, codec::result_void)
    }

    /// Removes the stream. The async form of [`Stream::remove`].
    ///
    /// Cancel safe: the stream ends as the future is first polled, and the server removes it
    /// whether or not the future then completes.
    pub async fn remove_async(&self) -> Result<()> {
        self.handle.remove().await
    }
}

/// The stream's methods, which block the thread. Each panics when called from within an async
/// runtime, where its `_async` form is awaited instead.
impl<T: Send + Sync + 'static> Stream<T> {
    /// The stream's latest value. Waits for the first value, and returns the error that
    /// ended the stream once it has ended.
    pub fn get(&self) -> Result<T> {
        let (result, _) = self.latest_blocking()?;
        decode_result(&self.handle.client, &result, self.decode)
    }

    /// The stream's latest value, shared in place of a clone, for a large value such as a
    /// `Vec<Part>`. Waits for the first value, as [`Stream::get`] does. Borrows of one update
    /// share its decoded value.
    pub fn borrow(&self) -> Result<StreamRef<T>> {
        let (result, version) = self.latest_blocking()?;
        self.borrowed(result, version)
    }

    /// Waits for the stream's next value. Returns at once when the stream has a value that
    /// has not been read or waited for, and returns the error that ended the stream once it
    /// has ended.
    pub fn changed(&self) -> Result<()> {
        let seen = self.handle.state.lock().seen;
        self.handle.wait_blocking(changed_since(seen))
    }

    /// Waits up to a timeout for the stream's next value, as [`Stream::changed`] does. False
    /// when the timeout passes first.
    pub fn changed_timeout(&self, timeout: Duration) -> Result<bool> {
        let stream = self.clone();
        self.handle
            .client
            .block_on(async move { timed(timeout, stream.changed_async()).await })
    }

    /// Sets the stream's rate, in Hertz. Zero is no limit.
    pub fn set_rate(&self, rate: f32) -> Result<()> {
        let stream = self.clone();
        self.handle
            .client
            .block_on(async move { stream.set_rate_async(rate).await })
    }

    /// Removes the stream. It ends at once, and reading it returns a stream error. Removing
    /// a stream that has ended does nothing.
    pub fn remove(&self) -> Result<()> {
        let handle = self.handle.clone();
        self.handle
            .client
            .block_on(async move { handle.remove().await })
    }

    /// The stream's latest result and its version, blocking the thread
    fn latest_blocking(&self) -> Result<(Arc<schema::ProcedureResult>, u64)> {
        self.handle.wait_blocking(latest)
    }
}

/// A stream's value, which [`Stream::borrow`] returns. It shares the value decoded from one
/// update with the stream's other borrows, and holds no lock, so the stream updates while it
/// is held.
pub struct StreamRef<T>(Arc<T>);

impl<T> std::ops::Deref for StreamRef<T> {
    type Target = T;

    fn deref(&self) -> &T {
        &self.0
    }
}

impl<T: std::fmt::Debug> std::fmt::Debug for StreamRef<T> {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        std::fmt::Debug::fmt(&**self, f)
    }
}

// No field is pinned: the future of the next item is boxed
impl<T> Unpin for Stream<T> {}

impl<T: Send + Sync + 'static> futures_core::Stream for Stream<T> {
    type Item = Result<T>;

    fn poll_next(self: Pin<&mut Self>, cx: &mut Context<'_>) -> Poll<Option<Result<T>>> {
        let this = self.get_mut();
        if this.cursor == ENDED {
            return Poll::Ready(None);
        }
        let next = this.next.get_or_insert_with(|| {
            let handle = this.handle.clone();
            let decode = this.decode;
            let cursor = this.cursor;
            Mutex::new(Box::pin(async move {
                let next = handle
                    .state
                    .wait_until(|inner| {
                        // An end that discards drops a value the iteration has not yielded
                        if inner.version > cursor && !inner.discard {
                            inner.seen = inner.seen.max(inner.version);
                            return Some(Ok((inner.value.clone()?, inner.version)));
                        }
                        inner.error.clone().map(|e| Err((e, inner.discard)))
                    })
                    .await;
                match next {
                    Ok((value, version)) => {
                        (Some(decode_result(&handle.client, &value, decode)), version)
                    }
                    // A stream that was removed or closed ends, and one that failed ends with
                    // its error
                    Err((_, true)) => (None, ENDED),
                    Err((e, false)) => (Some(Err(e)), ENDED),
                }
            }))
        });
        let Poll::Ready((item, cursor)) = next.get_mut().unwrap().as_mut().poll(cx) else {
            return Poll::Pending;
        };
        this.next = None;
        this.cursor = cursor;
        Poll::Ready(item)
    }
}

/// An event, which fires each time its stream's value becomes true. Clones are the same
/// event. Dropping the last handle to an event removes it.
///
/// [`Event::wait`] waits for the event to fire. In async code, `event.await` waits for one
/// firing, and [`Event::wait_async`] waits more than once.
#[must_use = "an event is removed when its last handle is dropped"]
#[derive(Clone, PartialEq, Eq, Hash)]
pub struct Event {
    stream: Stream<bool>,
}

impl std::fmt::Debug for Event {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        write!(f, "Event({})", self.id())
    }
}

impl Event {
    /// The server's id for the event's stream.
    pub fn id(&self) -> u64 {
        self.stream.id()
    }

    /// The event's stream, of a bool that is false until the event fires.
    pub fn stream(&self) -> Stream<bool> {
        self.stream.clone()
    }

    /// Waits for the event to fire. The async form of [`Event::wait`].
    ///
    /// Cancel safe: a dropped future marks no firing as seen.
    pub async fn wait_async(&self) -> Result<()> {
        let state = &self.stream.handle.state;
        // The firings seen when the wait began, so that each of several waits returns on a
        // firing
        let seen = state.lock().seen_firings;
        state.wait_until(fired_since(seen)).await
    }

    /// Removes the event. The async form of [`Event::remove`].
    ///
    /// Cancel safe, as [`Stream::remove_async`] is.
    pub async fn remove_async(&self) -> Result<()> {
        self.stream.remove_async().await
    }

    /// Waits for the event to fire, blocking the thread. Returns at once for a firing that
    /// has not been waited for, which several firings make one of. Returns the error that
    /// ended the event once it has ended and has no firing left. Panics when called from
    /// within an async runtime.
    pub fn wait(&self) -> Result<()> {
        let seen = self.stream.handle.state.lock().seen_firings;
        self.stream.handle.wait_blocking(fired_since(seen))
    }

    /// Waits up to a timeout for the event to fire, as [`Event::wait`] does. False when the
    /// timeout passes first.
    pub fn wait_timeout(&self, timeout: Duration) -> Result<bool> {
        let event = self.clone();
        self.block_on(async move { timed(timeout, event.wait_async()).await })
    }

    /// Removes the event, blocking the thread. Waiting for it then returns a stream error.
    /// Removing an event that has ended does nothing.
    pub fn remove(&self) -> Result<()> {
        self.stream.remove()
    }

    fn block_on<R: Send + 'static>(
        &self,
        future: impl Future<Output = Result<R>> + Send + 'static,
    ) -> Result<R> {
        self.stream.handle.client.block_on(future)
    }
}

impl IntoFuture for Event {
    type Output = Result<()>;
    type IntoFuture = Pin<Box<dyn Future<Output = Result<()>> + Send>>;

    fn into_future(self) -> Self::IntoFuture {
        Box::pin(async move { self.wait_async().await })
    }
}

impl<'a> IntoFuture for &'a Event {
    type Output = Result<()>;
    type IntoFuture = Pin<Box<dyn Future<Output = Result<()>> + Send + 'a>>;

    fn into_future(self) -> Self::IntoFuture {
        Box::pin(self.wait_async())
    }
}

/// Calls a procedure that returns an event, registering the event's stream
pub(crate) async fn add_event(client: &Connection, call: schema::ProcedureCall) -> Result<Event> {
    let handle = add(client, call, true, check(event_value)).await?;
    Ok(Event {
        stream: Stream::from_handle(Arc::new(handle), event_value),
    })
}
