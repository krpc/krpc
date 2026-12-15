//! Tests of the client's own API: iterating and borrowing a stream, awaiting an
//! event, and the rules of the blocking API. The conformance tests cover the behavior every
//! client shares.

use std::future::{IntoFuture, poll_fn};
use std::pin::Pin;

use krpc::__private::schema::{self, message::Content};
use krpc::__private::{call, codec, event_call};
use krpc::{Call, Connection, Options};
use prost::Message;
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

/// A server that accepts one client and answers each call with the next stream id
struct Server {
    socket: TcpStream,
}

async fn read(socket: &mut TcpStream) -> schema::Message {
    let mut size = 0u64;
    let mut shift = 0;
    loop {
        let byte = socket.read_u8().await.unwrap();
        size |= u64::from(byte & 0x7f) << shift;
        shift += 7;
        if byte & 0x80 == 0 {
            break;
        }
    }
    let mut data = vec![0; size as usize];
    socket.read_exact(&mut data).await.unwrap();
    schema::Message::decode(data.as_slice()).unwrap()
}

async fn write(socket: &mut TcpStream, content: Content) {
    let message = schema::Message {
        content: Some(content),
    };
    socket
        .write_all(&message.encode_length_delimited_to_vec())
        .await
        .unwrap();
}

impl Server {
    async fn start() -> (Server, krpc::Connection) {
        let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
        let port = listener.local_addr().unwrap().port();
        let accept = async {
            let (mut socket, _) = listener.accept().await.unwrap();
            read(&mut socket).await;
            write(
                &mut socket,
                Content::ConnectionResponse(schema::ConnectionResponse {
                    protocol_version: 3,
                    ..Default::default()
                }),
            )
            .await;
            socket
        };
        let (socket, client) =
            tokio::join!(accept, Connection::connect_async(Options::new().port(port)));
        (Server { socket }, client.unwrap())
    }

    /// Answers the next call with a stream id
    async fn answer(&mut self, id: u64) {
        let Some(Content::Request(request)) = read(&mut self.socket).await.content else {
            panic!("expected a request");
        };
        let mut value = Vec::new();
        codec::enc_uint64(&mut value, &id).unwrap();
        write(
            &mut self.socket,
            Content::Response(schema::Response {
                id: request.id,
                results: vec![schema::ProcedureResult {
                    value,
                    ..Default::default()
                }],
                ..Default::default()
            }),
        )
        .await;
    }

    async fn update(&mut self, id: u64, value: Vec<u8>) {
        write(
            &mut self.socket,
            Content::StreamUpdate(schema::StreamUpdate {
                results: vec![schema::StreamResult {
                    id,
                    result: Some(schema::ProcedureResult {
                        value,
                        ..Default::default()
                    }),
                }],
            }),
        )
        .await;
    }
}

fn sint32(x: i32) -> Vec<u8> {
    let mut out = Vec::new();
    codec::enc_sint32(&mut out, &x).unwrap();
    out
}

fn counter(client: &krpc::Connection) -> Call<i32> {
    call(
        Some(client),
        "TestService",
        "Counter",
        |c, d| codec::result(c, d, codec::dec_sint32),
        [],
    )
}

async fn next<T: Send + Sync + 'static>(stream: &mut krpc::Stream<T>) -> Option<krpc::Result<T>> {
    poll_fn(|cx| futures_core::Stream::poll_next(Pin::new(&mut *stream), cx)).await
}

#[tokio::test(flavor = "multi_thread")]
async fn iteration_yields_the_latest_value() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let mut stream = stream.unwrap();
    server.update(1, sint32(1)).await;
    assert_eq!(next(&mut stream).await.unwrap().unwrap(), 1);
    // A slow reader skips the values in between
    server.update(1, sint32(2)).await;
    server.update(1, sint32(3)).await;
    stream.changed_async().await.unwrap();
    while stream.get_async().await.unwrap() != 3 {
        stream.changed_async().await.unwrap();
    }
    assert_eq!(next(&mut stream).await.unwrap().unwrap(), 3);
    // Removing the stream ends the iteration
    let (removed, _) = tokio::join!(stream.remove_async(), server.answer(0));
    removed.unwrap();
    assert!(next(&mut stream).await.is_none());
}

#[tokio::test(flavor = "multi_thread")]
async fn awaiting_an_event_waits_for_it_to_fire() {
    let (mut server, client) = Server::start().await;
    let call = event_call(Some(&client), "TestService", "OnTimer", []);
    let (event, _) = tokio::join!(call.event_async(), server.answer(7));
    let event = event.unwrap();
    let mut value = Vec::new();
    codec::enc_bool(&mut value, &true).unwrap();
    let (fired, _) = tokio::join!((&event).into_future(), server.update(7, value));
    fired.unwrap();
    assert!(event.stream().get_async().await.unwrap());
}

fn uint64(client: &krpc::Connection) -> Call<u64> {
    call(
        Some(client),
        "TestService",
        "Id",
        |c, d| codec::result(c, d, codec::dec_uint64),
        [],
    )
}

#[tokio::test(flavor = "multi_thread")]
async fn a_call_waits_on_a_thread_outside_the_runtime() {
    let (mut server, client) = Server::start().await;
    let thread = std::thread::spawn(move || uint64(&client).wait());
    server.answer(5).await;
    let result = tokio::task::spawn_blocking(move || thread.join().unwrap());
    assert_eq!(result.await.unwrap().unwrap(), 5);
}

#[tokio::test(flavor = "multi_thread")]
#[should_panic(expected = "Cannot block the current thread from within a runtime")]
async fn waiting_within_a_runtime_panics() {
    let (_server, client) = Server::start().await;
    let _ = uint64(&client).wait();
}

#[tokio::test(flavor = "multi_thread")]
#[should_panic(expected = "Cannot block the current thread from within a runtime")]
async fn reading_a_stream_within_a_runtime_panics_with_a_value_to_read() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let stream = stream.unwrap();
    server.update(1, sint32(1)).await;
    stream.changed_async().await.unwrap();
    let _ = stream.get();
}

#[tokio::test(flavor = "multi_thread")]
async fn a_stream_reads_on_a_thread_of_the_blocking_pool() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let stream = stream.unwrap();
    server.update(1, sint32(1)).await;
    stream.changed_async().await.unwrap();
    let value = tokio::task::spawn_blocking(move || stream.get());
    assert_eq!(value.await.unwrap().unwrap(), 1);
}

#[test]
fn calls_fail_once_the_runtime_of_the_connection_stops() {
    let runtime = tokio::runtime::Runtime::new().unwrap();
    let (mut server, client) = runtime.block_on(Server::start());
    let waiting = std::thread::spawn({
        let client = client.clone();
        move || uint64(&client).wait()
    });
    runtime.block_on(read(&mut server.socket));
    drop(runtime);
    let stopped = |e: krpc::Error| e.to_string().contains("runtime of the connection");
    assert!(stopped(waiting.join().unwrap().unwrap_err()));
    assert!(stopped(uint64(&client).wait().unwrap_err()));
}

#[tokio::test(flavor = "multi_thread")]
async fn borrow_reads_the_latest_value() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let stream = stream.unwrap();
    server.update(1, sint32(1)).await;
    assert_eq!(*stream.borrow_async().await.unwrap(), 1);
    server.update(1, sint32(2)).await;
    stream.changed_async().await.unwrap();
    assert_eq!(*stream.borrow_async().await.unwrap(), 2);
}

#[tokio::test(flavor = "multi_thread")]
async fn closing_the_client_ends_the_iteration() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let mut stream = stream.unwrap();
    server.update(1, sint32(1)).await;
    assert_eq!(next(&mut stream).await.unwrap().unwrap(), 1);
    client.close_async().await.unwrap();
    assert!(next(&mut stream).await.is_none());
    assert!(stream.get_async().await.unwrap_err().is_closed());
}

#[test]
fn handles_are_send_and_sync() {
    fn check<T: Send + Sync>() {}
    check::<Connection>();
    check::<Call<i32>>();
    check::<krpc::Stream<i32>>();
    check::<krpc::Event>();
    check::<krpc::EventCall>();
}

#[tokio::test(flavor = "multi_thread")]
async fn removing_a_stream_ends_the_iteration_before_an_unread_value() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let mut stream = stream.unwrap();
    server.update(1, sint32(1)).await;
    assert_eq!(next(&mut stream).await.unwrap().unwrap(), 1);
    server.update(1, sint32(2)).await;
    while stream.get_async().await.unwrap() != 2 {
        stream.changed_async().await.unwrap();
    }
    let (removed, _) = tokio::join!(stream.remove_async(), server.answer(0));
    removed.unwrap();
    assert!(next(&mut stream).await.is_none());
}

#[tokio::test(flavor = "multi_thread")]
async fn a_value_the_iteration_yields_is_read() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let mut stream = stream.unwrap();
    server.update(1, sint32(1)).await;
    assert_eq!(next(&mut stream).await.unwrap().unwrap(), 1);
    let changed = tokio::time::timeout(
        std::time::Duration::from_millis(100),
        stream.changed_async(),
    )
    .await;
    assert!(changed.is_err());
}

#[tokio::test(flavor = "multi_thread")]
async fn two_borrows_are_held_at_once() {
    let (mut server, client) = Server::start().await;
    let (stream, _) = tokio::join!(counter(&client).stream_async(), server.answer(1));
    let stream = stream.unwrap();
    server.update(1, sint32(3)).await;
    let a = stream.borrow_async().await.unwrap();
    let b = stream.borrow_async().await.unwrap();
    assert_eq!((*a, *b), (3, 3));
}

#[tokio::test(flavor = "multi_thread")]
async fn a_call_after_closing_a_lost_connection_is_closed() {
    let (server, client) = Server::start().await;
    drop(server);
    let lost = uint64(&client).await.unwrap_err();
    assert!(!lost.is_closed());
    client.close_async().await.unwrap();
    assert!(uint64(&client).await.unwrap_err().is_closed());
}

#[tokio::test(flavor = "multi_thread")]
async fn a_close_after_a_protocol_error_sends_the_disconnect() {
    let (mut server, client) = Server::start().await;
    // A request larger than the socket's buffers holds the writer until the server reads it
    let argument = schema::Argument {
        value: vec![0; 32 << 20],
        ..Default::default()
    };
    let large = call(
        Some(&client),
        "TestService",
        "Large",
        |c, d| codec::result(c, d, codec::dec_uint64),
        [Some(Ok(argument))],
    );
    // A size prefix over 32 bits
    let malformed = server
        .socket
        .write_all(&[0xff, 0xff, 0xff, 0xff, 0xff, 0x01]);
    let (result, sent) = tokio::join!(large, malformed);
    sent.unwrap();
    assert!(!result.unwrap_err().is_closed());
    let (closed, disconnect) = tokio::join!(client.close_async(), async {
        read(&mut server.socket).await;
        read(&mut server.socket).await
    });
    closed.unwrap();
    let Some(Content::Disconnect(disconnect)) = disconnect.content else {
        panic!("expected a disconnect");
    };
    assert_eq!(
        disconnect.reason(),
        schema::disconnect::Reason::MalformedMessage
    );
}
