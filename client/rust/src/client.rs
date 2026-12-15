use std::collections::HashMap;
use std::path::{Path, PathBuf};
use std::pin::Pin;
use std::sync::{Arc, Mutex, OnceLock, Weak};
use std::task::{Context, Poll};
use std::time::Duration;

use prost::Message;
use tokio::io::{AsyncRead, AsyncReadExt, AsyncWrite, AsyncWriteExt, BufReader};
use tokio::runtime::Handle;
use tokio::sync::{mpsc, oneshot};
use tokio::task::JoinHandle;

use crate::error::{
    ConnectionError, ConnectionStatus, DisconnectReason, argument_error, encoding_error,
    server_error,
};
use crate::stream::StreamState;
use crate::{Error, Result, schema};

/// The protocol version the client speaks
const PROTOCOL_VERSION: u32 = 3;

/// The time `close` waits for the server to close its side
const CLOSE_WAIT: Duration = Duration::from_secs(1);

/// The size limit of a message, as the size prefix is a 32-bit value
const MAX_MESSAGE_SIZE: u64 = u32::MAX as u64;

/// The most bytes a size prefix takes
const MAX_PREFIX_LENGTH: u32 = 5;

/// The settings of a connection.
///
/// ```no_run
/// # fn example() -> krpc::Result<()> {
/// let options = krpc::Options::new().name("Example").address("192.168.1.10");
/// let conn = krpc::Connection::connect(options)?;
/// # Ok(())
/// # }
/// ```
#[derive(Clone, Debug)]
pub struct Options {
    name: String,
    address: String,
    port: u16,
    path: Option<PathBuf>,
    handshake_timeout: Option<Duration>,
    stall_timeout: Option<Duration>,
}

impl Default for Options {
    fn default() -> Self {
        Self {
            name: String::new(),
            address: "127.0.0.1".into(),
            port: 50000,
            path: None,
            handshake_timeout: Some(Duration::from_secs(5)),
            stall_timeout: Some(Duration::from_secs(30)),
        }
    }
}

impl Options {
    /// The default settings: port 50000 on the local machine, and no name.
    pub fn new() -> Self {
        Self::default()
    }

    /// The name the server shows for the client.
    #[must_use]
    pub fn name(mut self, name: impl Into<String>) -> Self {
        self.name = name.into();
        self
    }

    /// The server's address, for [`Connection::connect`]. Defaults to `127.0.0.1`.
    #[must_use]
    pub fn address(mut self, address: impl Into<String>) -> Self {
        self.address = address.into();
        self
    }

    /// The server's port, for [`Connection::connect`]. Defaults to 50000.
    #[must_use]
    pub fn port(mut self, port: u16) -> Self {
        self.port = port;
        self
    }

    /// The path of the server's socket, for [`Connection::connect_local`]. Defaults to
    /// [`default_socket_path`].
    #[must_use]
    pub fn path(mut self, path: impl Into<PathBuf>) -> Self {
        self.path = Some(path.into());
        self
    }

    /// The time the server has to accept the connection and answer the connection request, or
    /// None for no limit. Defaults to 5 seconds.
    #[must_use]
    pub fn handshake_timeout(mut self, timeout: Option<Duration>) -> Self {
        self.handshake_timeout = timeout;
        self
    }

    /// The time a message has to arrive in full once its first byte has, or None for no
    /// limit. Defaults to 30 seconds.
    #[must_use]
    pub fn stall_timeout(mut self, timeout: Option<Duration>) -> Self {
        self.stall_timeout = timeout;
        self
    }

    fn check(&self) -> Result<()> {
        if self.handshake_timeout == Some(Duration::ZERO) {
            return Err(argument_error("the handshake timeout is zero"));
        }
        if self.stall_timeout == Some(Duration::ZERO) {
            return Err(argument_error("the stall timeout is zero"));
        }
        Ok(())
    }
}

/// Connects on a runtime of the connection's own, on a thread that runs it until the
/// connection is dropped
fn connect_on_thread(
    connect: impl Future<Output = Result<Connection>> + Send + 'static,
) -> Result<Connection> {
    let thread = RuntimeThread::start()?;
    let client = block_on(&thread.handle, connect)?;
    let _ = client.inner.runtime_thread.set(thread);
    Ok(client)
}

/// Connects on the current tokio runtime, or on a runtime of the connection's own when the
/// future is awaited on another executor
async fn on_any_executor(
    connect: impl Future<Output = Result<Connection>> + Send + 'static,
) -> Result<Connection> {
    if Handle::try_current().is_ok() {
        return connect.await;
    }
    let thread = RuntimeThread::start()?;
    let client = thread
        .handle
        .spawn(connect)
        .await
        .unwrap_or_else(|_| Err(runtime_stopped()))?;
    let _ = client.inner.runtime_thread.set(thread);
    Ok(client)
}

fn runtime_stopped() -> Error {
    ConnectionError::new("the runtime of the connection has stopped").into()
}

/// A runtime on a thread of its own. Dropping it stops the runtime, which ends the tasks on it.
struct RuntimeThread {
    handle: Handle,
    _stop: oneshot::Sender<()>,
}

impl RuntimeThread {
    fn start() -> Result<Self> {
        let failed = |e| ConnectionError::caused_by("failed to start the connection's runtime", e);
        let runtime = tokio::runtime::Builder::new_current_thread()
            .enable_all()
            .build()
            .map_err(failed)?;
        let handle = runtime.handle().clone();
        let (stop, stopped) = oneshot::channel::<()>();
        std::thread::Builder::new()
            .name("krpc".into())
            .spawn(move || {
                let _ = runtime.block_on(stopped);
            })
            .map_err(failed)?;
        Ok(Self {
            handle,
            _stop: stop,
        })
    }
}

/// Panics within an async runtime, as a blocking method does whether or not it has to wait
pub(crate) fn check_blocking() {
    // tokio's own check, which allows a thread of its blocking pool
    let (tx, rx) = oneshot::channel();
    let _ = tx.send(());
    let _ = rx.blocking_recv();
}

/// Runs a future on a runtime, blocking the thread until it finishes
fn block_on<T: Send + 'static>(
    runtime: &Handle,
    future: impl Future<Output = Result<T>> + Send + 'static,
) -> Result<T> {
    // Before the future starts, as it acts on the connection
    check_blocking();
    let (tx, rx) = oneshot::channel();
    runtime.spawn(async move {
        let _ = tx.send(future.await);
    });
    rx.blocking_recv()
        .unwrap_or_else(|_| Err(runtime_stopped()))
}

/// Connects a stream to the socket at a path
#[cfg(unix)]
async fn connect_socket(path: &Path) -> std::io::Result<tokio::net::UnixStream> {
    tokio::net::UnixStream::connect(path).await
}

/// Connects a stream to the socket at a path. tokio has no Unix domain sockets on Windows, so
/// we open one with socket2 and hand it to tokio as a TCP stream, which tokio polls in the
/// same way.
#[cfg(windows)]
async fn connect_socket(path: &Path) -> std::io::Result<tokio::net::TcpStream> {
    use socket2::{Domain, SockAddr, Socket, Type};
    let address = SockAddr::unix(path)?;
    // The connect blocks, so it runs off the runtime
    let socket = tokio::task::spawn_blocking(move || {
        let socket = Socket::new(Domain::UNIX, Type::STREAM, None)?;
        socket.connect(&address)?;
        socket.set_nonblocking(true)?;
        Ok::<_, std::io::Error>(std::net::TcpStream::from(socket))
    })
    .await
    .map_err(std::io::Error::other)??;
    tokio::net::TcpStream::from_std(socket)
}

/// The size of the path of a socket address, with its terminating NUL
const SOCKET_PATH_SIZE: usize = if cfg!(any(target_os = "linux", windows)) {
    108
} else {
    104
};

/// The path [`Connection::connect_local`] connects to when the options give none: `krpc.sock` in
/// `XDG_RUNTIME_DIR`, and otherwise `krpc-<user>.sock` in `/tmp`. On Windows, `krpc.sock` in
/// `LOCALAPPDATA`, and otherwise `krpc-<user>.sock` in the temporary directory.
pub fn default_socket_path() -> Result<PathBuf> {
    #[cfg(unix)]
    let (dir, temp, user) = ("XDG_RUNTIME_DIR", PathBuf::from("/tmp"), user_name);
    #[cfg(windows)]
    let (dir, temp, user) = ("LOCALAPPDATA", std::env::temp_dir(), || {
        std::env::var("USERNAME").ok()
    });
    if let Some(dir) = std::env::var_os(dir).filter(|x| !x.is_empty()) {
        return Ok(PathBuf::from(dir).join("krpc.sock"));
    }
    let user =
        user().ok_or_else(|| ConnectionError::new("no user name for the default socket path"))?;
    Ok(temp.join(format!("krpc-{user}.sock")))
}

/// The name of the user, from the account database, as USER is unset in a process started
/// without a login shell
#[cfg(unix)]
fn user_name() -> Option<String> {
    let mut buffer = vec![0 as libc::c_char; 16384];
    let mut entry: libc::passwd = unsafe { std::mem::zeroed() };
    let mut result = std::ptr::null_mut();
    // SAFETY: the buffers outlive the call, which writes the entry's strings into buffer
    let status = unsafe {
        libc::getpwuid_r(
            libc::getuid(),
            &mut entry,
            buffer.as_mut_ptr(),
            buffer.len(),
            &mut result,
        )
    };
    if status != 0 || result.is_null() || entry.pw_name.is_null() {
        return None;
    }
    // SAFETY: getpwuid_r succeeded, so pw_name is a NUL terminated string in buffer
    let name = unsafe { std::ffi::CStr::from_ptr(entry.pw_name) };
    name.to_str().ok().map(String::from)
}

type Reader = BufReader<Box<dyn AsyncRead + Send + Unpin>>;
type Writer = Box<dyn AsyncWrite + Send + Unpin>;

/// The reader and writer of a connected stream's halves
fn halves(
    reader: impl AsyncRead + Send + Unpin + 'static,
    writer: impl AsyncWrite + Send + Unpin + 'static,
) -> (Reader, Writer) {
    (BufReader::new(Box::new(reader)), Box::new(writer))
}

/// A connection to the server. Clones are the same connection, and calls from many tasks
/// share it.
#[derive(Clone)]
pub struct Connection {
    inner: Arc<Inner>,
}

impl std::fmt::Debug for Connection {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.write_str("Connection")
    }
}

struct Inner {
    client_id: Vec<u8>,
    writes: mpsc::UnboundedSender<Write>,
    state: Mutex<State>,
    reader: Mutex<Option<JoinHandle<()>>>,
    writer: Mutex<Option<JoinHandle<()>>>,
    // The runtime the connection's tasks run on, and the thread running it for a connection
    // made by connect or connect_local
    runtime: Handle,
    runtime_thread: OnceLock<RuntimeThread>,
}

/// The last handle of the connection closes it: the writer sends the disconnect and shuts its
/// side down, and the runtime thread stops after it, within the close wait. The drop does not
/// wait for either.
impl Drop for Inner {
    fn drop(&mut self) {
        let state = self.state.get_mut().unwrap();
        if state.error.is_none() {
            let _ = self.writes.send(Write::Frame(frame(&disconnect_message(
                schema::disconnect::Reason::Closed,
                String::new(),
            ))));
        }
        let _ = self.writes.send(Write::Shutdown);
        let writer = self.writer.get_mut().unwrap().take();
        let reader = self.reader.get_mut().unwrap().take();
        let thread = self.runtime_thread.take();
        self.runtime.spawn(async move {
            if let Some(writer) = writer {
                let _ = tokio::time::timeout(CLOSE_WAIT, writer).await;
            }
            if let Some(reader) = reader {
                reader.abort();
            }
            drop(thread);
        });
    }
}

/// A disconnect the client sends, with its reason
fn disconnect_message(reason: schema::disconnect::Reason, message: String) -> schema::Message {
    schema::Message {
        content: Some(schema::message::Content::Disconnect(schema::Disconnect {
            reason: reason as i32,
            message,
        })),
    }
}

pub(crate) struct State {
    next_id: u64,
    // The calls waiting for their responses, by request id, and the requests whose callers
    // stopped waiting, with the hook each runs on its result
    pending: HashMap<u64, Pending>,
    abandoned: HashMap<u64, Option<OnResult>>,
    // The streams the client holds, by id
    pub(crate) streams: HashMap<u64, Arc<StreamState>>,
    // The value and parameter types of the server side functions the client has run, by id
    pub(crate) signatures: HashMap<u64, Arc<crate::function::Signature>>,
    // The error that ended the connection, once it has ended
    pub(crate) error: Option<Error>,
}

impl State {
    /// Whether the client has closed the connection
    fn closed(&self) -> bool {
        self.error.as_ref().is_some_and(Error::is_closed)
    }
}

/// A hook run by the reader with a call's result, before it reads the next message
pub(crate) type OnResult = Box<dyn FnOnce(&Connection, &schema::ProcedureResult) + Send>;

struct Pending {
    tx: oneshot::Sender<Result<schema::Response>>,
    on_result: Option<OnResult>,
}

enum Write {
    Frame(Vec<u8>),
    Shutdown,
}

/// A protocol failure, which the client answers with a disconnect giving the reason
struct ProtocolFailure {
    reason: schema::disconnect::Reason,
    message: String,
}

enum ReadError {
    Io(std::io::Error),
    Protocol(ProtocolFailure),
    // The server ended the connection, with this error
    Disconnected(Error),
}

impl Connection {
    /// Connects to the server over TCP/IP, from async code. The connection runs on the tokio
    /// runtime this is awaited on, and on a thread of its own when awaited on another executor.
    pub async fn connect_async(options: Options) -> Result<Self> {
        on_any_executor(Self::dial(options)).await
    }

    /// Connects over TCP/IP on the current tokio runtime
    async fn dial(options: Options) -> Result<Self> {
        options.check()?;
        let address = format!("{}:{}", options.address, options.port);
        let dial = async {
            let stream = tokio::net::TcpStream::connect(&address)
                .await
                .map_err(|e| {
                    ConnectionError::caused_by(format!("failed to connect to {address}"), e)
                })?;
            let _ = stream.set_nodelay(true);
            let (reader, writer) = stream.into_split();
            Ok::<_, Error>(halves(reader, writer))
        };
        Connection::open(dial, options).await
    }

    /// Connects to the server over a local socket, from async code. The connection runs on the
    /// tokio runtime this is awaited on, and on a thread of its own when awaited on another
    /// executor.
    pub async fn connect_local_async(options: Options) -> Result<Self> {
        on_any_executor(Self::dial_local(options)).await
    }

    /// Connects over a local socket on the current tokio runtime
    async fn dial_local(options: Options) -> Result<Self> {
        options.check()?;
        let path = match &options.path {
            Some(path) => path.clone(),
            None => default_socket_path()?,
        };
        // The operating system copies the path into a fixed size address, with a terminating NUL
        let size = path.as_os_str().len();
        if size >= SOCKET_PATH_SIZE {
            return Err(argument_error(format!(
                "the socket path is {size} bytes, where the limit is {}",
                SOCKET_PATH_SIZE - 1
            )));
        }
        let dial = async {
            let stream = connect_socket(&path).await.map_err(|e| {
                ConnectionError::caused_by(format!("failed to connect to {}", path.display()), e)
            })?;
            let (reader, writer) = stream.into_split();
            Ok::<_, Error>(halves(reader, writer))
        };
        Connection::open(dial, options).await
    }

    /// Connects to the server over TCP/IP. The connection runs on a thread of its own.
    ///
    /// # Panics
    ///
    /// Panics when called from within an async runtime, where [`Connection::connect_async`] is awaited
    /// instead.
    pub fn connect(options: Options) -> Result<Self> {
        connect_on_thread(Self::dial(options))
    }

    /// Connects to the server over a local socket. The connection runs on a thread of its own.
    ///
    /// # Panics
    ///
    /// Panics when called from within an async runtime, where [`Connection::connect_local_async`] is awaited
    /// instead.
    pub fn connect_local(options: Options) -> Result<Self> {
        connect_on_thread(Self::dial_local(options))
    }

    async fn open(
        dial: impl Future<Output = Result<(Reader, Writer)>>,
        options: Options,
    ) -> Result<Connection> {
        let handshake = async {
            let (mut reader, mut writer) = dial.await?;
            let request = schema::Message {
                content: Some(schema::message::Content::ConnectionRequest(
                    schema::ConnectionRequest {
                        client_name: options.name.clone(),
                        protocol_version: PROTOCOL_VERSION,
                    },
                )),
            };
            write_frame(&mut writer, &frame(&request))
                .await
                .map_err(|e| {
                    ConnectionError::caused_by("failed to send the connection request", e)
                })?;
            // The handshake timeout covers the whole response, so no stall timeout applies
            let message = read_message(&mut reader, None).await.map_err(|e| match e {
                ReadError::Io(e) => {
                    ConnectionError::caused_by("failed to receive the connection response", e)
                        .into()
                }
                ReadError::Protocol(p) => ConnectionError::new(format!(
                    "failed to receive the connection response: {}",
                    p.message
                ))
                .into(),
                ReadError::Disconnected(e) => e,
            })?;
            let client_id = handshake_response(message)?;
            Ok::<_, Error>((reader, writer, client_id))
        };
        let (reader, writer, client_id) = match options.handshake_timeout {
            None => handshake.await?,
            Some(timeout) => tokio::time::timeout(timeout, handshake)
                .await
                .map_err(|_| {
                    ConnectionError::new("timed out waiting for the connection response")
                })??,
        };

        let (writes, queue) = mpsc::unbounded_channel();
        let inner = Arc::new(Inner {
            client_id,
            writes,
            state: Mutex::new(State {
                next_id: 0,
                pending: HashMap::new(),
                abandoned: HashMap::new(),
                streams: HashMap::new(),
                signatures: HashMap::new(),
                error: None,
            }),
            reader: Mutex::new(None),
            writer: Mutex::new(None),
            runtime: Handle::current(),
            runtime_thread: OnceLock::new(),
        });
        let task = tokio::spawn(write_loop(Arc::downgrade(&inner), writer, queue));
        *inner.writer.lock().unwrap() = Some(task);
        let task = tokio::spawn(read_loop(
            Arc::downgrade(&inner),
            reader,
            options.stall_timeout,
        ));
        *inner.reader.lock().unwrap() = Some(task);
        Ok(Connection { inner })
    }

    /// The client's identifier, which `KRPC.GetClientID` also returns.
    pub fn client_id(&self) -> &[u8] {
        &self.inner.client_id
    }

    /// Whether two handles are the same connection.
    pub fn same_connection(&self, other: &Connection) -> bool {
        Arc::ptr_eq(&self.inner, &other.inner)
    }

    /// Runs a future on the connection's runtime, blocking the thread until it finishes
    pub(crate) fn block_on<T: Send + 'static>(
        &self,
        future: impl Future<Output = Result<T>> + Send + 'static,
    ) -> Result<T> {
        block_on(&self.inner.runtime, future)
    }

    pub(crate) fn state(&self) -> std::sync::MutexGuard<'_, State> {
        self.inner.state.lock().unwrap()
    }

    /// Queues a request with one call, whose result the returned request waits for. The
    /// request is queued before the function returns, so it reaches the server ahead of any
    /// later request. The hook, when given, runs on the reader with the call's result, unless
    /// the call failed as a whole, even once the request is dropped.
    pub(crate) fn submit(
        &self,
        call: schema::ProcedureCall,
        on_result: Option<OnResult>,
    ) -> Result<Request> {
        let (tx, rx) = oneshot::channel();
        let id = {
            let mut state = self.state();
            if let Some(e) = &state.error {
                return Err(e.clone());
            }
            state.next_id += 1;
            let id = state.next_id;
            state.pending.insert(id, Pending { tx, on_result });
            id
        };
        self.queue(&schema::Message {
            content: Some(schema::message::Content::Request(schema::Request {
                id,
                calls: vec![call],
            })),
        });
        Ok(Request {
            client: self.clone(),
            id,
            response: rx,
            answered: false,
        })
    }

    /// Sends a request with one call, without waiting for its response, which is dropped.
    /// The request is queued before the function returns, so it reaches the server ahead of
    /// any later request.
    pub(crate) fn send(&self, call: schema::ProcedureCall) {
        let _ = self.submit(call, None);
    }

    /// Queues a message for the writer. A write error ends the connection.
    fn queue(&self, message: &schema::Message) {
        // The writer is gone once the runtime of a connection made by connect_async stops
        if self
            .inner
            .writes
            .send(Write::Frame(frame(message)))
            .is_err()
        {
            self.fail(runtime_stopped());
        }
    }

    /// Ends the connection with an error, failing the calls waiting for responses and ending
    /// the streams
    fn fail(&self, error: Error) {
        {
            let mut state = self.state();
            if state.error.is_none() {
                state.error = Some(error);
            }
        }
        self.end_calls(false);
    }

    /// Fails the calls waiting for responses, and ends the streams, with the connection's
    /// error. A close discards the events' unseen firings.
    fn end_calls(&self, close: bool) {
        let (error, pending, streams) = {
            let mut state = self.state();
            let error = state.error.clone().expect("the connection has ended");
            (
                error,
                std::mem::take(&mut state.pending),
                std::mem::take(&mut state.streams),
            )
        };
        for (_, call) in pending {
            let _ = call.tx.send(Err(error.clone()));
        }
        for (_, stream) in streams {
            stream.end(error.clone(), close);
        }
    }

    /// Closes the connection. The async form of [`Connection::close`].
    ///
    /// Cancel safe: the close runs as a task on the connection's runtime, which finishes it when
    /// the future is dropped.
    pub async fn close_async(&self) -> Result<()> {
        let client = self.clone();
        self.inner
            .runtime
            .spawn(async move { client.close_on_runtime().await })
            .await
            .unwrap_or_else(|_| Err(runtime_stopped()))
    }

    /// Closes the connection, on the connection's runtime
    async fn close_on_runtime(&self) -> Result<()> {
        let ended = {
            let mut state = self.state();
            if state.closed() {
                return Ok(());
            }
            // A call after the close fails as closed, also on a connection already lost
            state
                .error
                .replace(ConnectionError::closed().into())
                .is_some()
        };
        // The calls waiting for responses fail now, as the server may answer them before it
        // reads the disconnect
        self.end_calls(true);
        if !ended {
            self.queue(&disconnect_message(
                schema::disconnect::Reason::Closed,
                String::new(),
            ));
        }
        // The writer shuts its side down after the disconnect, and the server then closes. A
        // write that stays blocked, such as on a full send buffer, leaves the wait to time out.
        let _ = self.inner.writes.send(Write::Shutdown);
        let reader = self.inner.reader.lock().unwrap().take();
        let writer = self.inner.writer.lock().unwrap().take();
        // The writer ends once it has sent the disconnect, which after a failure answers a
        // protocol error. The reader ends once the server closes, which a failure rules out.
        let deadline = tokio::time::Instant::now() + CLOSE_WAIT;
        for (task, wait) in [(writer, true), (reader, !ended)] {
            let Some(mut task) = task else { continue };
            if !wait || tokio::time::timeout_at(deadline, &mut task).await.is_err() {
                task.abort();
                let _ = task.await;
            }
        }
        Ok(())
    }

    /// Closes the connection. It sends a disconnect, and waits up to a second for the server
    /// to close. Every handle of the connection then gets the closed error. Closing a closed
    /// connection does nothing. Dropping the last handle of a connection also closes it.
    ///
    /// # Panics
    ///
    /// Panics when called from within an async runtime, where [`Connection::close_async`] is
    /// awaited instead.
    pub fn close(&self) -> Result<()> {
        let client = self.clone();
        self.block_on(async move { client.close_on_runtime().await })
    }
}

/// A request waiting for its response. Dropping it abandons the request, so that its
/// response is dropped. Its hook still runs on its result.
pub(crate) struct Request {
    client: Connection,
    id: u64,
    response: oneshot::Receiver<Result<schema::Response>>,
    // Whether the response has arrived, or the connection ended, either of which takes the
    // request out of pending
    answered: bool,
}

impl Request {
    /// Blocks the thread until the result arrives
    pub(crate) fn wait(mut self) -> Result<schema::ProcedureResult> {
        // blocking_recv consumes the receiver, which Drop keeps the request from giving up
        let (_, closed) = oneshot::channel();
        let response = std::mem::replace(&mut self.response, closed).blocking_recv();
        self.answered = true;
        self.result(response)
    }

    fn result(
        &self,
        response: std::result::Result<Result<schema::Response>, oneshot::error::RecvError>,
    ) -> Result<schema::ProcedureResult> {
        let mut response = response.map_err(|_| {
            self.client
                .state()
                .error
                .clone()
                .unwrap_or_else(|| ConnectionError::new("the connection ended").into())
        })??;
        if let Some(e) = &response.error {
            return Err(server_error(e));
        }
        if response.results.len() != 1 {
            return Err(encoding_error(format!(
                "a response holds {} results, where 1 is expected",
                response.results.len()
            )));
        }
        Ok(response.results.remove(0))
    }
}

impl Future for Request {
    type Output = Result<schema::ProcedureResult>;

    fn poll(mut self: Pin<&mut Self>, cx: &mut Context<'_>) -> Poll<Self::Output> {
        let response = std::task::ready!(Pin::new(&mut self.response).poll(cx));
        self.answered = true;
        Poll::Ready(self.result(response))
    }
}

impl Drop for Request {
    fn drop(&mut self) {
        if self.answered {
            return;
        }
        let mut state = self.client.state();
        if let Some(pending) = state.pending.remove(&self.id) {
            state.abandoned.insert(self.id, pending.on_result);
        }
    }
}

fn handshake_response(message: schema::Message) -> Result<Vec<u8>> {
    match message.content {
        Some(schema::message::Content::ConnectionResponse(response)) => {
            if response.status != schema::connection_response::Status::Ok as i32 {
                return Err(ConnectionError {
                    status: Some(ConnectionStatus::from_i32(response.status)),
                    ..ConnectionError::new(format!(
                        "the server refused the connection: {}",
                        response.message
                    ))
                }
                .into());
            }
            if response.protocol_version != PROTOCOL_VERSION {
                return Err(ConnectionError::new(format!(
                    "the server accepted protocol version {}, where {PROTOCOL_VERSION} was requested",
                    response.protocol_version
                ))
                .into());
            }
            Ok(response.client_identifier)
        }
        Some(schema::message::Content::Disconnect(d)) => Err(disconnect_error(&d)),
        _ => Err(ConnectionError::new(
            "the server sent a message other than the connection response",
        )
        .into()),
    }
}

fn disconnect_error(d: &schema::Disconnect) -> Error {
    let reason = DisconnectReason::from_i32(d.reason);
    let mut message = format!("the server ended the connection ({})", reason.name());
    if !d.message.is_empty() {
        message += ": ";
        message += &d.message;
    }
    ConnectionError {
        reason: Some(reason),
        ..ConnectionError::new(message)
    }
    .into()
}

fn frame(message: &schema::Message) -> Vec<u8> {
    message.encode_length_delimited_to_vec()
}

/// Reads one message. Once its first byte arrives, the rest must arrive within the stall
/// timeout.
async fn read_message(
    reader: &mut Reader,
    stall_timeout: Option<Duration>,
) -> std::result::Result<schema::Message, ReadError> {
    let first = reader.read_u8().await.map_err(ReadError::Io)?;
    let rest = async {
        let mut size = u64::from(first & 0x7f);
        let mut byte = first;
        let mut shift = 7;
        while byte & 0x80 != 0 {
            if shift == 7 * MAX_PREFIX_LENGTH {
                return Err(malformed("malformed message size"));
            }
            byte = reader.read_u8().await.map_err(eof_partway)?;
            size |= u64::from(byte & 0x7f) << shift;
            shift += 7;
        }
        if size > MAX_MESSAGE_SIZE {
            return Err(malformed("message size over 32 bits"));
        }
        // The buffer grows past its first 64 KiB as the data arrives, so a corrupt size allocates
        // no more than the data sent
        let mut data = Vec::with_capacity(size.min(64 * 1024) as usize);
        (&mut *reader)
            .take(size)
            .read_to_end(&mut data)
            .await
            .map_err(eof_partway)?;
        if data.len() as u64 != size {
            return Err(eof_partway(std::io::ErrorKind::UnexpectedEof.into()));
        }
        schema::Message::decode(data.as_slice())
            .map_err(|e| malformed(&format!("malformed message: {e}")))
    };
    match stall_timeout {
        None => rest.await,
        Some(timeout) => tokio::time::timeout(timeout, rest)
            .await
            .unwrap_or_else(|_| {
                Err(ReadError::Protocol(ProtocolFailure {
                    reason: schema::disconnect::Reason::Timeout,
                    message: "a message stalled partway".into(),
                }))
            }),
    }
}

fn eof_partway(e: std::io::Error) -> ReadError {
    if e.kind() == std::io::ErrorKind::UnexpectedEof {
        ReadError::Io(std::io::Error::new(
            std::io::ErrorKind::UnexpectedEof,
            "the connection ended partway through a message",
        ))
    } else {
        ReadError::Io(e)
    }
}

fn malformed(message: &str) -> ReadError {
    ReadError::Protocol(ProtocolFailure {
        reason: schema::disconnect::Reason::MalformedMessage,
        message: message.into(),
    })
}

fn protocol_error(message: String) -> ReadError {
    ReadError::Protocol(ProtocolFailure {
        reason: schema::disconnect::Reason::ProtocolError,
        message,
    })
}

/// Writes the queued messages until a shutdown, or until a write fails, which ends the
/// connection
async fn write_loop(
    inner: Weak<Inner>,
    mut writer: Writer,
    mut queue: mpsc::UnboundedReceiver<Write>,
) {
    while let Some(write) = queue.recv().await {
        let Write::Frame(mut data) = write else {
            let _ = writer.shutdown().await;
            break;
        };
        // The frames queued in the meantime go out in the same write
        let mut shutdown = false;
        while let Ok(write) = queue.try_recv() {
            match write {
                Write::Frame(frame) => data.extend_from_slice(&frame),
                Write::Shutdown => {
                    shutdown = true;
                    break;
                }
            }
        }
        if let Err(e) = write_frame(&mut writer, &data).await {
            if let Some(inner) = inner.upgrade() {
                Connection { inner }
                    .fail(ConnectionError::caused_by("failed to send a request", e).into());
            }
            break;
        }
        if shutdown {
            let _ = writer.shutdown().await;
            break;
        }
    }
}

/// Reads messages until the connection ends, passing each response to its call
async fn read_loop(inner: Weak<Inner>, mut reader: Reader, stall_timeout: Option<Duration>) {
    let _stopped = RuntimeStopped(inner.clone());
    loop {
        let message = read_message(&mut reader, stall_timeout).await;
        let Some(inner) = inner.upgrade() else {
            break;
        };
        let client = Connection { inner };
        let error = match message {
            Err(e) => Some(e),
            Ok(message) => handle(&client, message).err(),
        };
        if let Some(error) = error {
            let error = match error {
                ReadError::Io(e) => {
                    if e.kind() == std::io::ErrorKind::UnexpectedEof {
                        ConnectionError::caused_by("the server closed the connection", e).into()
                    } else {
                        ConnectionError::caused_by("the connection ended", e).into()
                    }
                }
                ReadError::Protocol(failure) => {
                    // The reader queues the disconnect without waiting for the write, which a
                    // server blocked on its own send would never let finish
                    client.queue(&disconnect_message(failure.reason, failure.message.clone()));
                    let cause = std::io::Error::new(
                        std::io::ErrorKind::InvalidData,
                        failure.message.clone(),
                    );
                    ConnectionError::caused_by(failure.message, cause).into()
                }
                ReadError::Disconnected(e) => e,
            };
            client.fail(error);
            let _ = client.inner.writes.send(Write::Shutdown);
            break;
        }
    }
}

/// Fails the connection when the reader is dropped before it ends the connection, as when the
/// runtime of a connection made by connect_async stops, so that no call waits for a response
/// that cannot arrive
struct RuntimeStopped(Weak<Inner>);

impl Drop for RuntimeStopped {
    fn drop(&mut self) {
        if let Some(inner) = self.0.upgrade() {
            Connection { inner }.fail(runtime_stopped());
        }
    }
}

/// Handles a message from the server. A disconnect ends the connection with its reason.
fn handle(client: &Connection, message: schema::Message) -> std::result::Result<(), ReadError> {
    use schema::message::Content;
    match message.content {
        Some(Content::Response(response)) => deliver(client, response),
        Some(Content::StreamUpdate(update)) => {
            crate::stream::update(client, update);
            Ok(())
        }
        Some(Content::Disconnect(d)) => Err(ReadError::Disconnected(disconnect_error(&d))),
        // A message of a type the schema does not declare
        None => Ok(()),
        Some(_) => Err(protocol_error(
            "a message from the server in the wrong direction".into(),
        )),
    }
}

/// Passes a response to the call waiting for it
fn deliver(client: &Connection, response: schema::Response) -> std::result::Result<(), ReadError> {
    let (tx, on_result) = {
        let mut state = client.state();
        if let Some(pending) = state.pending.remove(&response.id) {
            (Some(pending.tx), pending.on_result)
        } else if let Some(on_result) = state.abandoned.remove(&response.id) {
            (None, on_result)
        } else if state.closed() {
            // A response that arrives once the client has sent its disconnect reaches no call
            return Ok(());
        } else {
            return Err(protocol_error(format!(
                "a response with id {}, which matches no request",
                response.id
            )));
        }
    };
    if let Some(hook) = on_result
        && response.error.is_none()
        && response.results.len() == 1
    {
        hook(client, &response.results[0]);
    }
    if let Some(tx) = tx {
        let _ = tx.send(Ok(response));
    }
    Ok(())
}

// The write fault of the conformance tests

#[cfg(feature = "test-hooks")]
static WRITE_FAULT: Mutex<Option<String>> = Mutex::new(None);

/// Arms a write fault: the client's next write to a connection fails with the given message.
#[cfg(feature = "test-hooks")]
pub fn arm_write_fault(message: &str) {
    *WRITE_FAULT.lock().unwrap() = Some(message.into());
}

/// Writes a frame, unless a write fault is armed
async fn write_frame(writer: &mut Writer, data: &[u8]) -> std::io::Result<()> {
    #[cfg(feature = "test-hooks")]
    if let Some(message) = WRITE_FAULT.lock().unwrap().take() {
        return Err(std::io::Error::other(message));
    }
    writer.write_all(data).await
}
