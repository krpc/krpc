//! The stream and event commands, and the streams and events the testee holds by handle. A
//! copy of a handle names the same stream or event.

use std::any::Any;
use std::collections::HashMap;
use std::future::Future;
use std::pin::Pin;
use std::sync::{Arc, LazyLock, Mutex};
use std::time::Duration;

use krpc::{Connection, Event, Stream};

use crate::testee::{self, command::Command as C, reply};
use crate::values::*;

type BoxFuture<'a, T> = Pin<Box<dyn Future<Output = T> + Send + 'a>>;

/// A stream the testee holds, with its values converted to Values
pub trait StreamHandle: Send + Sync {
    fn get(&self) -> BoxFuture<'_, R<Value>>;
    /// Waits for the next value, up to the timeout. Whether the value arrived first.
    fn changed(&self, timeout: Option<Duration>) -> BoxFuture<'_, R<bool>>;
    fn remove(&self) -> BoxFuture<'_, R<()>>;
    fn set_rate(&self, rate: f32) -> BoxFuture<'_, R<()>>;
    fn rate(&self) -> f32;
    fn copy(&self) -> Arc<dyn StreamHandle>;
    fn equals(&self, other: &dyn StreamHandle) -> bool;
    fn hash(&self) -> u64;
    fn as_any(&self) -> &dyn Any;
}

struct Typed<T: 'static> {
    stream: Stream<T>,
    result: Arc<dyn Fn(&T) -> Value + Send + Sync>,
}

/// The testee's handle to a stream of the client
pub fn stream_of<T: Send + Sync + 'static>(
    stream: Stream<T>,
    result: impl Fn(&T) -> Value + Send + Sync + 'static,
) -> Arc<dyn StreamHandle> {
    Arc::new(Typed {
        stream,
        result: Arc::new(result),
    })
}

impl<T: Send + Sync + 'static> StreamHandle for Typed<T> {
    fn get(&self) -> BoxFuture<'_, R<Value>> {
        Box::pin(async move {
            let value = method!(self.stream.get_async(), self.stream.get())?;
            Ok((self.result)(&value))
        })
    }

    fn changed(&self, timeout: Option<Duration>) -> BoxFuture<'_, R<bool>> {
        let stream = &self.stream;
        Box::pin(async move {
            method!(
                within(timeout, stream.changed_async()),
                match timeout {
                    None => stream.changed().map(|_| true),
                    Some(timeout) => stream.changed_timeout(timeout),
                }
            )
            .map_err(Into::into)
        })
    }

    fn remove(&self) -> BoxFuture<'_, R<()>> {
        Box::pin(async move { Ok(method!(self.stream.remove_async(), self.stream.remove())?) })
    }

    fn set_rate(&self, rate: f32) -> BoxFuture<'_, R<()>> {
        Box::pin(async move {
            Ok(method!(
                self.stream.set_rate_async(rate),
                self.stream.set_rate(rate)
            )?)
        })
    }

    fn rate(&self) -> f32 {
        self.stream.rate()
    }

    fn copy(&self) -> Arc<dyn StreamHandle> {
        Arc::new(Typed {
            stream: self.stream.clone(),
            result: self.result.clone(),
        })
    }

    fn equals(&self, other: &dyn StreamHandle) -> bool {
        other
            .as_any()
            .downcast_ref::<Typed<T>>()
            .is_some_and(|x| x.stream == self.stream)
    }

    fn hash(&self) -> u64 {
        crate::values::hash_of(&self.stream)
    }

    fn as_any(&self) -> &dyn Any {
        self
    }
}

/// The value of a stream of a procedure with no return value
pub fn result_void(_: &()) -> Value {
    result_null()
}

#[derive(Clone)]
enum Handle {
    Stream(Arc<dyn StreamHandle>),
    Event(Event),
}

struct Handles {
    next: u64,
    handles: HashMap<u64, Handle>,
}

static HANDLES: LazyLock<Mutex<Handles>> = LazyLock::new(|| {
    Mutex::new(Handles {
        next: 1,
        handles: HashMap::new(),
    })
});

fn add_handle(handle: Handle) -> u64 {
    let mut handles = HANDLES.lock().unwrap();
    let id = handles.next;
    handles.next += 1;
    handles.handles.insert(id, handle);
    id
}

fn handle_at(id: u64) -> R<Handle> {
    HANDLES
        .lock()
        .unwrap()
        .handles
        .get(&id)
        .cloned()
        .ok_or_else(|| other(format!("no stream or event with handle {id}")))
}

fn stream_at(id: u64) -> R<Arc<dyn StreamHandle>> {
    match handle_at(id)? {
        Handle::Stream(x) => Ok(x),
        Handle::Event(_) => Err(other(format!("no stream with handle {id}"))),
    }
}

fn event_at(id: u64) -> R<Event> {
    match handle_at(id)? {
        Handle::Event(x) => Ok(x),
        Handle::Stream(_) => Err(other(format!("no event with handle {id}"))),
    }
}

/// Drops every stream and event handle
pub fn clear() {
    let handles = std::mem::take(&mut HANDLES.lock().unwrap().handles);
    drop(handles);
}

/// The kind of an event a call returns, which it passes as a handle
pub struct EventKind;

impl Conv for EventKind {
    type T = Event;

    fn arg(_: &Value) -> R<Event> {
        Err(unsupported("an event is not an argument"))
    }

    fn result(event: &Event) -> Value {
        Value {
            value: Some(testee::value::Value::Event(add_handle(Handle::Event(
                event.clone(),
            )))),
        }
    }

    fn enc(_: &mut Vec<u8>, _: &Event) -> krpc::Result<()> {
        Err(no_encoding())
    }

    fn dec(_: Option<&Connection>, _: &[u8]) -> krpc::Result<Event> {
        Err(no_encoding())
    }
}

fn no_encoding() -> krpc::Error {
    krpc::Error::Encoding(krpc::EncodingError {
        message: "an event has no encoding".into(),
    })
}

async fn add_stream(client: &Connection, c: &testee::Invoke) -> R<Arc<dyn StreamHandle>> {
    if c.through.is_some() {
        return Err(unsupported("Rust calls a static method through its class"));
    }
    match c.service.as_str() {
        "KRPC" => {
            crate::krpc_dispatch::add_stream_krpc(client, &c.procedure, &c.arguments, c.bound).await
        }
        "TestService" | "TestServiceExtensions" => {
            crate::test_service_dispatch::add_stream_test_service(
                client,
                &c.procedure,
                &c.arguments,
                c.bound,
            )
            .await
        }
        "ConformanceService" => {
            crate::conformance_service_dispatch::add_stream_conformance_service(
                client,
                &c.procedure,
                &c.arguments,
                c.bound,
            )
            .await
        }
        x => Err(unsupported(format!("the testee cannot stream service {x}"))),
    }
}

/// The timeout of a wait, in seconds, where none is no limit
fn wait_timeout(timeout: Option<f64>) -> R<Option<Duration>> {
    Ok(timeout.map(crate::duration).transpose()?.flatten())
}

/// Waits up to a timeout. Whether the wait returned before the timeout. A wait checks for a
/// pending update before the timeout, so a zero timeout returns true at once when one is
/// pending.
#[cfg(feature = "async")]
async fn within(
    timeout: Option<Duration>,
    wait: impl Future<Output = krpc::Result<()>>,
) -> krpc::Result<bool> {
    match timeout {
        None => wait.await.map(|_| true),
        Some(timeout) => match tokio::time::timeout(timeout, wait).await {
            Ok(result) => result.map(|_| true),
            Err(_) => Ok(false),
        },
    }
}

/// Waits for an event, up to the timeout. Whether the event fired first.
async fn wait_event(event: &Event, timeout: Option<Duration>) -> R<bool> {
    Ok(method!(
        within(timeout, event.wait_async()),
        match timeout {
            None => event.wait().map(|_| true),
            Some(timeout) => event.wait_timeout(timeout),
        }
    )?)
}

/// Runs a stream or event command, or returns None for another command
pub async fn command(
    command: &testee::Command,
    reply: &mut testee::Reply,
) -> Option<R<Option<Value>>> {
    let c = command.command.as_ref()?;
    let result = match c {
        C::AddStream(c) => add(command, c, reply).await,
        C::Get(c) => async { Ok(Some(stream_at(c.stream)?.get().await?)) }.await,
        C::Wait(c) => {
            async {
                let stream = stream_at(c.stream)?;
                let changed = stream.changed(wait_timeout(c.timeout)?).await?;
                Ok(Some(Bool::result(&changed)))
            }
            .await
        }
        C::SetRate(c) => {
            async {
                stream_at(c.stream)?.set_rate(c.rate).await?;
                Ok(Some(result_none()))
            }
            .await
        }
        C::GetRate(c) => stream_at(c.stream).map(|x| Some(Float::result(&x.rate()))),
        C::Remove(c) => {
            async {
                match handle_at(c.stream)? {
                    Handle::Event(x) => method!(x.remove_async(), x.remove())?,
                    Handle::Stream(x) => x.remove().await?,
                }
                Ok(Some(result_none()))
            }
            .await
        }
        C::WaitEvent(c) => {
            async {
                let event = event_at(c.event)?;
                let fired = wait_event(&event, wait_timeout(c.timeout)?).await?;
                Ok(Some(Bool::result(&fired)))
            }
            .await
        }
        C::EventStream(c) => event_at(c.event).map(|x| {
            let stream = stream_of(x.stream(), Bool::result);
            reply.result = Some(reply::Result::Stream(add_handle(Handle::Stream(stream))));
            None
        }),
        C::ScopeEvent(c) => {
            async {
                let client = crate::connected(command)?;
                let value = crate::invoke(
                    &client,
                    c.invoke.as_ref().ok_or_else(|| other("no invoke"))?,
                )
                .await?;
                let Some(testee::value::Value::Event(id)) = value.value else {
                    return Err(other("the call returned no event"));
                };
                let event = event_at(id)?;
                HANDLES.lock().unwrap().handles.remove(&id);
                // Leaving the scope drops the last handle, which removes the event
                let stream = event.stream();
                let result = method!(stream.get_async(), stream.get());
                drop(stream);
                drop(event);
                result?;
                Ok(Some(result_none()))
            }
            .await
        }
        C::CopyStream(c) => handle_at(c.stream).map(|x| {
            let copy = match x {
                Handle::Stream(x) => Handle::Stream(x.copy()),
                Handle::Event(x) => Handle::Event(x.clone()),
            };
            reply.result = Some(reply::Result::Stream(add_handle(copy)));
            None
        }),
        C::DropHandle(c) => {
            let handle = HANDLES.lock().unwrap().handles.remove(&c.stream);
            drop(handle);
            Ok(Some(result_none()))
        }
        C::CompareHandles(c) => (|| {
            let equal = match (handle_at(c.a)?, handle_at(c.b)?) {
                (Handle::Stream(a), Handle::Stream(b)) => a.equals(b.as_ref()),
                (Handle::Event(a), Handle::Event(b)) => a == b,
                _ => false,
            };
            Ok(Some(Bool::result(&equal)))
        })(),
        C::HashHandle(c) => handle_at(c.stream).map(|x| {
            let hash = match x {
                Handle::Stream(x) => x.hash(),
                Handle::Event(x) => crate::values::hash_of(&x),
            };
            Some(Uint64::result(&hash))
        }),
        _ => return None,
    };
    Some(result)
}

async fn add(
    command: &testee::Command,
    c: &testee::AddStream,
    reply: &mut testee::Reply,
) -> R<Option<Value>> {
    let client = crate::connected(command)?;
    let invoke = c.invoke.as_ref().ok_or_else(|| other("no invoke"))?;
    let stream = add_stream(&client, invoke).await?;
    if c.scoped {
        // Leaving the scope drops the last handle, which removes the stream
        let result = stream.get().await;
        drop(stream);
        result?;
        return Ok(Some(result_none()));
    }
    reply.result = Some(reply::Result::Stream(add_handle(Handle::Stream(stream))));
    Ok(None)
}
