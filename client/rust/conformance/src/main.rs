//! The conformance testee for the Rust client. It reads commands from the conformance driver
//! on standard input, runs them against the client, and writes the replies to standard output.
//! See testee.proto in the conformance suite for the protocol.
//!
//! The testee makes every call through the blocking API. Each task the driver names is a
//! thread, which drives its commands without a runtime, and an interrupt is unsupported.
//!
//! Built with the `async` feature, the testee makes every call through the async API. Each
//! task is then a tokio task, which runs the task's commands in order. An interrupt cancels
//! the task's running command, as dropping its future does.

/// Calls an async form of the client, or its blocking form
#[cfg(feature = "async")]
macro_rules! method {
    ($async:expr, $blocking:expr) => {
        $async.await
    };
}

#[cfg(not(feature = "async"))]
macro_rules! method {
    ($async:expr, $blocking:expr) => {
        $blocking
    };
}

#[allow(clippy::all, dead_code)]
mod testee;

/// Runs an expression with the dispatch module of the service a command names, as `$d`. The
/// stubs of TestService have the members TestServiceExtensions adds to its classes.
macro_rules! dispatch {
    ($service:expr, |$d:ident| $body:expr, $other:expr) => {
        match $service {
            "KRPC" => {
                use crate::krpc_dispatch as $d;
                $body
            }
            "TestService" | "TestServiceExtensions" => {
                use crate::test_service_dispatch as $d;
                $body
            }
            "TestService2" => {
                use crate::test_service2_dispatch as $d;
                $body
            }
            "ConformanceService" => {
                use crate::conformance_service_dispatch as $d;
                $body
            }
            _ => $other,
        }
    };
}

/// Whether a procedure is a property's setter, named set_X or Class_set_X
fn is_setter(procedure: &str) -> bool {
    procedure.starts_with("set_") || procedure.contains("_set_")
}

/// Fails a command that calls a static method through an object of its class
fn check_not_through(c: &testee::Invoke) -> R<()> {
    if c.through.is_some() {
        return Err(unsupported("Rust calls a static method through its class"));
    }
    Ok(())
}

mod codecs;
mod conformance_service_dispatch;
mod deprecation_signals;
mod functions;
mod krpc_dispatch;
mod streams;
mod test_service2_dispatch;
mod test_service_dispatch;
mod values;

use std::collections::HashMap;
use std::io::Write;
use std::sync::{Arc, Mutex};
use std::time::Duration;

use krpc::{Connection, Options};

use testee::{command::Command as C, reply, value::Value as V};
use values::*;

const PROFILES: &[&str] = &[
    "core",
    "error-types",
    "defaults",
    "skipped-arguments",
    "streams",
    "events",
    "connections",
    "inheritance",
    "concurrency",
    "bound-classes",
    "functions",
    "function-types",
    "ordering",
];

const PROTOCOLS: &[&str] = &["tcpip", "localsocket"];

/// The name the replies give the default task
const DEFAULT_TASK: &str = "main";

/// The descriptors of the testee protocol, for its messages in the proto3 JSON mapping
static POOL: std::sync::LazyLock<prost_reflect::DescriptorPool> = std::sync::LazyLock::new(|| {
    prost_reflect::DescriptorPool::decode(testee::FILE_DESCRIPTOR_SET)
        .expect("the testee protocol's descriptors decode")
});

fn descriptor(name: &str) -> prost_reflect::MessageDescriptor {
    POOL.get_message_by_name(name)
        .expect("the testee protocol declares the message")
}

/// Parses a command from its JSON form, rejecting a field the schema does not define
fn parse(line: &str) -> Result<testee::Command, String> {
    let mut json = serde_json::Deserializer::from_str(line);
    let message = prost_reflect::DynamicMessage::deserialize(
        descriptor("krpc.conformance.Command"),
        &mut json,
    )
    .map_err(|e| e.to_string())?;
    json.end().map_err(|e| e.to_string())?;
    message.transcode_to().map_err(|e| e.to_string())
}

/// Writes a message to the driver, whole on a line
fn write(output: testee::output::Content) {
    use prost::Message;
    static OUTPUT: Mutex<()> = Mutex::new(());
    let message = testee::Output {
        content: Some(output),
    };
    let message = prost_reflect::DynamicMessage::decode(
        descriptor("krpc.conformance.Output"),
        message.encode_to_vec().as_slice(),
    )
    .expect("an output message transcodes");
    let line = serde_json::to_string(&message).expect("an output message encodes");
    let _lock = OUTPUT.lock().unwrap();
    let mut stdout = std::io::stdout().lock();
    stdout.write_all(line.as_bytes()).unwrap();
    stdout.write_all(b"\n").unwrap();
    stdout.flush().unwrap();
}

/// Reads a command from its JSON form, exiting on a malformed one
fn read_command(line: &str) -> testee::Command {
    match parse(line.trim_end_matches('\r')) {
        Ok(x) => x,
        Err(e) => {
            eprintln!("malformed command: {e}");
            std::process::exit(1);
        }
    }
}

fn task_name(task: &str) -> String {
    if task.is_empty() {
        DEFAULT_TASK.to_string()
    } else {
        task.to_string()
    }
}

fn start() {
    write(testee::output::Content::Hello(testee::Hello {
        client: "rust".into(),
        profiles: PROFILES.iter().map(|x| x.to_string()).collect(),
        protocols: PROTOCOLS.iter().map(|x| x.to_string()).collect(),
    }));
}

#[cfg(feature = "async")]
use tokio::sync::{mpsc, oneshot};

/// A task runs its commands in order. Sending on cancel interrupts the running command.
#[cfg(feature = "async")]
struct Task {
    commands: mpsc::UnboundedSender<testee::Command>,
    cancel: Arc<Mutex<Option<oneshot::Sender<()>>>>,
}

#[cfg(feature = "async")]
fn spawn_task(name: String) -> (Task, tokio::task::JoinHandle<()>) {
    let (tx, mut rx) = mpsc::unbounded_channel::<testee::Command>();
    let cancel: Arc<Mutex<Option<oneshot::Sender<()>>>> = Arc::new(Mutex::new(None));
    let task_cancel = cancel.clone();
    let handle = tokio::spawn(async move {
        while let Some(command) = rx.recv().await {
            let (cancel_tx, cancel_rx) = oneshot::channel();
            *task_cancel.lock().unwrap() = Some(cancel_tx);
            let id = command.id;
            // Cancel first, as the held response can arrive before the task is polled
            let mut reply = tokio::select! {
                biased;
                _ = cancel_rx => testee::Reply {
                    id,
                    result: Some(reply::Result::Error(to_error(&TError::Interrupt))),
                    ..Default::default()
                },
                reply = run(command) => reply,
            };
            task_cancel.lock().unwrap().take();
            reply.task = name.clone();
            write(testee::output::Content::Reply(reply));
        }
    });
    (
        Task {
            commands: tx,
            cancel,
        },
        handle,
    )
}

#[cfg(feature = "async")]
#[tokio::main(flavor = "multi_thread")]
async fn main() {
    use tokio::io::AsyncBufReadExt;
    start();
    let mut tasks: HashMap<String, Task> = HashMap::new();
    let mut handles = Vec::new();
    let mut lines = tokio::io::BufReader::new(tokio::io::stdin()).lines();
    while let Some(line) = lines.next_line().await.expect("standard input reads") {
        let command = read_command(&line);
        if let Some(C::Interrupt(interrupt)) = &command.command {
            // Run here, as the task to interrupt is busy
            if let Some(task) = tasks.get(&interrupt.task)
                && let Some(cancel) = task.cancel.lock().unwrap().take()
            {
                let _ = cancel.send(());
            }
            write(testee::output::Content::Reply(testee::Reply {
                id: command.id,
                result: Some(reply::Result::Value(result_none())),
                ..Default::default()
            }));
            continue;
        }
        let task = tasks.entry(command.task.clone()).or_insert_with(|| {
            let (task, handle) = spawn_task(task_name(&command.task));
            handles.push(handle);
            task
        });
        let _ = task.commands.send(command);
    }
    drop(tasks);
    for handle in handles {
        let _ = handle.await;
    }
    let clients: Vec<Connection> = connections().drain().map(|(_, c)| c).collect();
    for client in clients {
        let _ = client.close_async().await;
    }
}

#[cfg(not(feature = "async"))]
fn main() {
    start();
    let mut tasks: HashMap<String, std::sync::mpsc::Sender<testee::Command>> = HashMap::new();
    let mut threads = Vec::new();
    for line in std::io::stdin().lines() {
        let command = read_command(&line.expect("standard input reads"));
        if let Some(C::Interrupt(_)) = &command.command {
            write(testee::output::Content::Reply(testee::Reply {
                id: command.id,
                result: Some(reply::Result::Error(to_error(&unsupported(
                    "a blocking call cannot be interrupted",
                )))),
                ..Default::default()
            }));
            continue;
        }
        let task = tasks.entry(command.task.clone()).or_insert_with(|| {
            let name = task_name(&command.task);
            let (tx, rx) = std::sync::mpsc::channel::<testee::Command>();
            threads.push(std::thread::spawn(move || {
                for command in rx {
                    let mut reply = block_on(run(command));
                    reply.task = name.clone();
                    write(testee::output::Content::Reply(reply));
                }
            }));
            tx
        });
        let _ = task.send(command);
    }
    drop(tasks);
    for thread in threads {
        let _ = thread.join();
    }
    let clients: Vec<Connection> = connections().drain().map(|(_, c)| c).collect();
    for client in clients {
        let _ = client.close();
    }
}

/// Polls a future on the thread until it finishes. The commands' futures make their calls
/// through the blocking API, so they wait on no runtime.
#[cfg(not(feature = "async"))]
fn block_on<F: std::future::Future>(future: F) -> F::Output {
    struct Unpark(std::thread::Thread);
    impl std::task::Wake for Unpark {
        fn wake(self: Arc<Self>) {
            self.0.unpark();
        }
    }
    let waker = std::task::Waker::from(Arc::new(Unpark(std::thread::current())));
    let mut cx = std::task::Context::from_waker(&waker);
    let mut future = std::pin::pin!(future);
    loop {
        if let std::task::Poll::Ready(x) = future.as_mut().poll(&mut cx) {
            return x;
        }
        std::thread::park();
    }
}

// The connections, by the driver's name for each

static CONNECTIONS: std::sync::LazyLock<Mutex<HashMap<String, Connection>>> =
    std::sync::LazyLock::new(|| Mutex::new(HashMap::new()));

fn connections() -> std::sync::MutexGuard<'static, HashMap<String, Connection>> {
    CONNECTIONS.lock().unwrap()
}

fn connected(command: &testee::Command) -> R<Connection> {
    connections()
        .get(&command.connection)
        .cloned()
        .ok_or_else(|| other("not connected"))
}

async fn run(command: testee::Command) -> testee::Reply {
    let mut reply = testee::Reply {
        id: command.id,
        ..Default::default()
    };
    match dispatch(&command, &mut reply).await {
        Err(e) => reply.result = Some(reply::Result::Error(to_error(&e))),
        Ok(Some(value)) => reply.result = Some(reply::Result::Value(value)),
        Ok(None) => {}
    }
    reply
}

async fn dispatch(command: &testee::Command, reply: &mut testee::Reply) -> R<Option<Value>> {
    if let Some(result) = streams::command(command, reply).await {
        return result;
    }
    if let Some(result) = functions::command(command, reply).await {
        return result;
    }
    let Some(c) = &command.command else {
        return Err(unsupported("the command is empty"));
    };
    let value = match c {
        C::Connect(c) => {
            connect(&command.connection, c).await?;
            result_none()
        }
        C::Close(c) => {
            if c.interrupted {
                return Err(unsupported("Rust has no interrupt of a thread"));
            }
            let client = connected(command)?;
            method!(client.close_async(), client.close())?;
            result_none()
        }
        C::Invoke(c) => invoke(&connected(command)?, c).await?,
        C::Compare(c) => compare(arg(&c.a)?, arg(&c.b)?)?,
        C::Hash(c) => hash(arg(&c.a)?)?,
        C::Order(c) => order(arg(&c.a)?, arg(&c.b)?)?,
        C::ObjectId(c) => {
            let value = arg(&c.a)?;
            if is_null(value) {
                return Err(unsupported(
                    "Rust has no null object, as an Option holds a nullable one",
                ));
            }
            Uint64::result(&krpc::object_id(&arg_object::<AnyObject>(value)?))
        }
        // The stubs are compiled from the service definitions
        C::Members(_) => result_null(),
        C::Encode(c) => codecs::encode(&c.r#type, arg(&c.value)?)?,
        C::Decode(c) => codecs::decode(connected(command).ok().as_ref(), &c.r#type, &c.data)?,
        C::FlagsUnion(c) => flags(&c.a, &c.b, |a, b| a | b)?,
        C::FlagsDifference(c) => flags(&c.a, &c.b, |a, b| a - b)?,
        C::FlagsContains(c) => {
            let (a, b) = (flag(&c.a)?, flag(&c.b)?);
            Bool::result(&a.contains(b))
        }
        C::FailWrite(c) => {
            krpc::__private::arm_write_fault(&c.message);
            result_none()
        }
        C::Pause(_) => return Err(other("the client has no race points")),
        C::DeprecationSignals(c) => {
            let mut member = c.service.clone();
            if !c.member.is_empty() {
                member += &format!(".{}", c.member);
            }
            if !c.r#use.is_empty() {
                member += &format!(":{}", c.r#use);
            } else if c.invoke.as_ref().is_some_and(|x| is_setter(&x.procedure)) {
                member += ":set";
            }
            let (_, signals) = deprecation_signals::DEPRECATION_SIGNALS
                .iter()
                .find(|(x, _)| *x == member)
                .ok_or_else(|| other(format!("no use of {member} is compiled")))?;
            List::<Str>::result(&signals.iter().map(|x| x.to_string()).collect())
        }
        _ => return Err(unsupported("the testee has no such command")),
    };
    Ok(Some(value))
}

fn arg(value: &Option<Value>) -> R<&Value> {
    value.as_ref().ok_or_else(|| other("a value is missing"))
}

async fn connect(name: &str, c: &testee::Connect) -> R<()> {
    let closed: Vec<Connection> = {
        let mut connections = connections();
        if name.is_empty() {
            connections.drain().map(|(_, c)| c).collect()
        } else {
            connections.remove(name).into_iter().collect()
        }
    };
    for client in closed {
        method!(client.close_async(), client.close())?;
    }
    if name.is_empty() {
        clear_handles();
        streams::clear();
        set_default_client(None);
    }
    if c.connect_timeout.is_some() {
        return Err(unsupported("the handshake timeout bounds the dial"));
    }
    let mut options = Options::new().name(c.name.clone());
    if let Some(x) = c.handshake_timeout {
        options = options.handshake_timeout(duration(x)?);
    }
    if let Some(x) = c.stall_timeout {
        options = options.stall_timeout(duration(x)?);
    }
    let client = match c.protocol.as_str() {
        "tcpip" => {
            if !c.address.is_empty() {
                options = options.address(c.address.clone());
            }
            if c.port != 0 {
                options = options.port(c.port as u16);
            }
            method!(
                Connection::connect_async(options),
                Connection::connect(options)
            )?
        }
        "localsocket" => {
            if !c.path.is_empty() {
                options = options.path(c.path.clone());
            }
            method!(
                Connection::connect_local_async(options),
                Connection::connect_local(options)
            )?
        }
        x => return Err(unsupported(format!("unknown protocol {x}"))),
    };
    connections().insert(name.to_string(), client.clone());
    if name.is_empty() {
        set_default_client(Some(client));
    }
    Ok(())
}

/// A timeout in seconds as the client takes it: infinity is None, which is no limit
fn duration(seconds: f64) -> R<Option<Duration>> {
    if seconds.is_infinite() && seconds > 0.0 {
        return Ok(None);
    }
    if seconds.is_nan() || seconds < 0.0 {
        return Err(unsupported("a Duration cannot hold a negative or NaN time"));
    }
    Ok(Some(Duration::from_secs_f64(seconds)))
}

/// Calls a procedure through the generated stubs
async fn invoke(client: &Connection, c: &testee::Invoke) -> R<Value> {
    check_not_through(c)?;
    let service = c.service.as_str();
    dispatch!(
        service,
        |d| d::invoke(client, &c.procedure, &c.arguments, c.bound).await,
        Err(unsupported(format!(
            "the testee cannot call service {service}"
        )))
    )
}

use test_service_dispatch as d;
use test_services::test_service as ts;

/// A value as the Rust value a call would give, for a value with no static type. A structure
/// stays a Value, which the dispatch of the test service compares by its name.
#[derive(PartialEq)]
enum Any<'a> {
    Object(AnyObject),
    Enum(ts::TestEnum),
    Flags(ts::TestFlags),
    Struct(&'a str, &'a Value),
    Double(f64),
    Sint32(i32),
    String(String),
}

fn any(value: &Value) -> R<Any<'_>> {
    Ok(match &value.value {
        Some(V::Object(_)) => Any::Object(arg_object(value)?),
        Some(V::Enum(x)) if x.name == "TestFlags" => Any::Flags(d::TestFlags::arg(value)?),
        Some(V::Enum(_)) => Any::Enum(d::TestEnum::arg(value)?),
        Some(V::Struct(x)) => Any::Struct(&x.name, value),
        Some(V::Double(x)) => Any::Double(*x),
        Some(V::Sint32(x)) => Any::Sint32(*x),
        Some(V::String(x)) => Any::String(x.clone()),
        _ => return Err(unsupported(format!("the testee cannot compare {value:?}"))),
    })
}

fn no_struct(name: &str) -> TError {
    unsupported(format!("the testee has no struct {name}"))
}

/// Compares two values with ==
fn compare(a: &Value, b: &Value) -> R<Value> {
    // A value is not equal to null, as Some is not equal to None
    if is_null(a) || is_null(b) {
        return Ok(Bool::result(&(is_null(a) && is_null(b))));
    }
    let equal = match (any(a)?, any(b)?) {
        (Any::Struct(x, a), Any::Struct(y, b)) if x == y => {
            d::struct_eq(x, a, b)?.ok_or_else(|| no_struct(x))?
        }
        (a, b) => a == b,
    };
    Ok(Bool::result(&equal))
}

/// Orders two objects or two structures, checking that each comparison operator agrees with
/// the ordering
fn order(a: &Value, b: &Value) -> R<Value> {
    let result = match (any(a)?, any(b)?) {
        (Any::Object(a), Any::Object(b)) => ordering(&a, &b)?,
        (Any::Struct(x, a), Any::Struct(y, b)) if x == y => {
            d::struct_order(x, a, b)?.ok_or_else(|| no_struct(x))?
        }
        (Any::Struct(..), Any::Struct(..)) => {
            return Err(unsupported("the testee orders two structures of one type"));
        }
        _ => {
            return Err(unsupported(
                "the testee orders two objects or two structures",
            ));
        }
    };
    Ok(Sint32::result(&result))
}

/// Hashes a value with the language's hash, for a type that has one
fn hash(a: &Value) -> R<Value> {
    Ok(match any(a)? {
        Any::Object(x) => Uint64::result(&hash_of(&x)),
        Any::Enum(x) => Uint64::result(&hash_of(&x)),
        Any::Flags(x) => Uint64::result(&hash_of(&x)),
        Any::Struct(name, x) => match d::struct_hash(name, x)? {
            Some(hash) => Uint64::result(&hash),
            None => result_null(),
        },
        _ => result_null(),
    })
}

fn flag(value: &Option<Value>) -> R<ts::TestFlags> {
    d::TestFlags::arg(arg(value)?)
}

fn flags(
    a: &Option<Value>,
    b: &Option<Value>,
    op: impl Fn(ts::TestFlags, ts::TestFlags) -> ts::TestFlags,
) -> R<Value> {
    Ok(d::TestFlags::result(&op(flag(a)?, flag(b)?)))
}

/// The types an error matches: the type its variant holds, and the exception type of a
/// service. A remote error also matches Error::is_remote, which stands for the remote error
/// type, as every error is a krpc::Error.
fn native_types(error: &krpc::Error) -> Vec<String> {
    let variant = match error {
        krpc::Error::Connection(_) => Some("krpc::ConnectionError"),
        krpc::Error::Server(_) => Some("krpc::ServerError"),
        krpc::Error::Stream(_) => Some("krpc::StreamError"),
        krpc::Error::Encoding(_) => Some("krpc::EncodingError"),
        krpc::Error::Argument(_) => Some("krpc::ArgumentError"),
        _ => None,
    };
    let exception = match error {
        krpc::Error::Server(e) => dispatch!(e.service.as_str(), |d| d::exception_type(error), None),
        _ => None,
    };
    let remote = error.is_remote().then_some("krpc::Error::is_remote");
    [variant, exception, remote]
        .into_iter()
        .flatten()
        .map(String::from)
        .collect()
}

/// The reply's form of an error
fn to_error(error: &TError) -> testee::Error {
    use testee::error::Kind;
    let mut e = testee::Error::default();
    match error {
        TError::Unsupported(message) => {
            e.kind = Kind::Unsupported as i32;
            e.message = message.clone();
        }
        TError::Interrupt => {
            e.kind = Kind::Interrupt as i32;
            e.message = "the task was interrupted".into();
        }
        TError::Other(message) => {
            e.kind = Kind::Server as i32;
            e.message = message.clone();
        }
        TError::Connection(error) => {
            e.message = error.to_string();
            e.native_types = native_types(error);
            e.kind = match error {
                krpc::Error::Stream(_) => Kind::Stream,
                krpc::Error::Connection(c) => {
                    e.status = c.status.map(|x| x.name()).unwrap_or_default();
                    e.reason = c.reason.map(|x| x.name()).unwrap_or_default();
                    if let Some(cause) = &c.cause {
                        e.cause = cause.to_string();
                    }
                    Kind::Connection
                }
                krpc::Error::Encoding(_) => Kind::Encoding,
                krpc::Error::Argument(_) => Kind::Argument,
                krpc::Error::Server(s) => {
                    e.service = s.service.clone();
                    e.name = s.name.clone();
                    Kind::Server
                }
                _ => Kind::Server,
            } as i32;
        }
    }
    e
}
