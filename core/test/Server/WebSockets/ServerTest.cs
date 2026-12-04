using System.Linq;
using System.Text;
using System.Threading;
using KRPC.Server;
using KRPC.Server.WebSockets;
using KRPC.Service.Messages;
using NUnit.Framework;
using ContentCase = KRPC.Schema.KRPC.Message.ContentOneofCase;
using Reason = KRPC.Schema.KRPC.Disconnect.Types.Reason;
using Status = KRPC.Schema.KRPC.ConnectionResponse.Types.Status;

namespace KRPC.Test.Server.WebSockets
{
    [TestFixture]
    public class ServerTest
    {
        const string validRequest =
            "GET / HTTP/1.1\r\n" +
            "Host: localhost\r\n" +
            "Upgrade: websocket\r\n" +
            "Connection: Upgrade\r\n" +
            "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
            "Sec-WebSocket-Version: 13\r\n\r\n";

        const string validResponse =
            "HTTP/1.1 101 Switching Protocols\r\n" +
            "Upgrade: websocket\r\n" +
            "Connection: Upgrade\r\n" +
            "Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=\r\n\r\n";

        static MessageHarness Harness (string origins = "localhost")
        {
            return new MessageHarness (byteServer => new KRPC.Server.WebSockets.Server (byteServer, new AllowedOrigins (origins)), true);
        }

        static string RequestFrom (string origin)
        {
            return validRequest.Replace ("Host: localhost\r\n", "Host: localhost\r\nOrigin: " + origin + "\r\n");
        }

        [Test]
        public void OriginOfThisMachine ()
        {
            CheckValidConnectionRequest (RequestFrom ("http://localhost:8000"));
            CheckValidConnectionRequest (RequestFrom ("http://127.0.0.1:5173"));
        }

        [TestCase ("http://example.com")]
        [TestCase ("null")]
        public void OriginRefused (string origin)
        {
            var response = CheckInvalidConnectionRequest (RequestFrom (origin));
            StringAssert.StartsWith ("HTTP/1.1 403 Forbidden\r\n", response);
        }

        [Test]
        public void OriginAllowed ()
        {
            var harness = Harness ("http://example.com");
            harness.SendBytes (Encoding.ASCII.GetBytes (RequestFrom ("http://example.com")));
            harness.Server.Update ();
            Assert.AreEqual (validResponse, Encoding.ASCII.GetString (harness.ReceiveBytes ()));
            harness = Harness ("*");
            harness.SendBytes (Encoding.ASCII.GetBytes (RequestFrom ("null")));
            harness.Server.Update ();
            Assert.AreEqual (validResponse, Encoding.ASCII.GetString (harness.ReceiveBytes ()));
        }

        static void CheckValidConnectionRequest (string request)
        {
            var harness = Harness ();
            harness.SendBytes (Encoding.ASCII.GetBytes (request));
            harness.Server.Update ();
            Assert.AreEqual (validResponse, Encoding.ASCII.GetString (harness.ReceiveBytes ()));
            Assert.AreEqual (0, harness.Server.Clients.Count ());
            harness.Handshake ();
            Assert.AreEqual (1, harness.Server.Clients.Count ());
        }

        [Test]
        public void ValidConnectionRequest ()
        {
            CheckValidConnectionRequest (validRequest);
        }

        [Test]
        public void SubprotocolIsIgnored ()
        {
            CheckValidConnectionRequest (
                "GET / HTTP/1.1\r\n" +
                "Host: localhost\r\n" +
                "Upgrade: websocket\r\n" +
                "Connection: Upgrade\r\n" +
                "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                "Sec-WebSocket-Version: 13\r\n" +
                "Sec-WebSocket-Protocol: chat, krpc.1\r\n\r\n");
        }

        [Test]
        public void QueryStringIsIgnored ()
        {
            CheckValidConnectionRequest (
                "GET /?name=Test%20Client HTTP/1.1\r\n" +
                "Host: localhost\r\n" +
                "Upgrade: websocket\r\n" +
                "Connection: Upgrade\r\n" +
                "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                "Sec-WebSocket-Version: 13\r\n\r\n");
        }

        [Test]
        public void ValidConnectionRequestWithKeepAlive ()
        {
            CheckValidConnectionRequest (
                "GET / HTTP/1.1\r\n" +
                "Host: localhost\r\n" +
                "Upgrade: websocket\r\n" +
                "Connection: keep-alive, Upgrade\r\n" +
                "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                "Sec-WebSocket-Version: 13\r\n\r\n");
        }

        [Test]
        public void ValidConnectionRequestCaseInsensitive ()
        {
            CheckValidConnectionRequest (
                "get / HTTP/1.1\r\n" +
                "HOST: localhost\r\n" +
                "Upgrade: WebSocket\r\n" +
                "Connection: UPGRADE\r\n" +
                "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                "Sec-WEBSOCKET-Version: 13\r\n\r\n");
        }

        [Test]
        public void ValidConnectionRequestSplitAcrossReads ()
        {
            var harness = Harness ();
            var requestBytes = Encoding.ASCII.GetBytes (validRequest);
            var split = requestBytes.Length / 2;
            harness.SendBytes (requestBytes.Take (split).ToArray ());
            harness.Server.Update ();
            Assert.AreEqual (0, harness.ReceiveBytes ().Length);
            harness.SendBytes (requestBytes.Skip (split).ToArray ());
            harness.Server.Update ();
            Assert.AreEqual (validResponse, Encoding.ASCII.GetString (harness.ReceiveBytes ()));
        }

        static string CheckInvalidConnectionRequest (string request)
        {
            return CheckInvalidConnectionRequest (Encoding.ASCII.GetBytes (request));
        }

        static string CheckInvalidConnectionRequest (byte[] request)
        {
            var harness = Harness ();
            harness.SendBytes (request);
            harness.Server.Update ();
            Assert.AreEqual (0, harness.Server.Clients.Count ());
            Assert.IsTrue (harness.Stream.HalfClosed);
            return Encoding.ASCII.GetString (harness.ReceiveBytes ());
        }

        [Test]
        public void HandshakeInABinaryMessage ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ("Test Client");
            Assert.AreEqual ("Test Client", client.Name);
        }

        [Test]
        public void UnsupportedProtocolVersion ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            harness.Send (MessageHarness.ConnectionRequest (1));
            harness.Server.Update ();
            Assert.AreEqual (Status.WrongProtocolVersion, harness.ReceiveOne ().ConnectionResponse.Status);
            Assert.IsTrue (harness.ReceivedClose);
            Assert.AreEqual (0, harness.Server.Clients.Count ());
        }

        [Test]
        public void ResponsesToRequestsReadAheadGoOutInOneWrite ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.Send (MessageHarness.Request (1));
            harness.Send (MessageHarness.Request (2));
            harness.Server.Update ();
            var writes = harness.Stream.Writes;
            Assert.AreEqual (1, client.Stream.Read ().Id);
            client.Stream.Write (new KRPC.Service.Messages.Response { Id = 1 });
            // Held back, as the client has another request queued
            Assert.AreEqual (writes, harness.Stream.Writes);
            Assert.AreEqual (2, client.Stream.Read ().Id);
            client.Stream.Write (new KRPC.Service.Messages.Response { Id = 2 });
            Assert.AreEqual (writes + 1, harness.Stream.Writes);
            var messages = harness.Receive ();
            Assert.AreEqual (2, messages.Count);
            Assert.AreEqual (1, messages [0].Response.Id);
            Assert.AreEqual (2, messages [1].Response.Id);
        }

        [Test]
        public void FlushSendsAResponseHeldBack ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.Send (MessageHarness.Request (1));
            harness.Send (MessageHarness.Request (2));
            harness.Server.Update ();
            Assert.AreEqual (1, client.Stream.Read ().Id);
            client.Stream.Write (new KRPC.Service.Messages.Response { Id = 1 });
            Assert.AreEqual (0, harness.Receive ().Count);
            harness.Server.Flush ();
            Assert.AreEqual (1, harness.ReceiveOne ().Response.Id);
        }

        [Test]
        public void ReadRequestAndWriteResponse ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.Send (MessageHarness.Request (3));
            Assert.IsTrue (client.Stream.DataAvailable);
            Assert.AreEqual (3, client.Stream.Read ().Id);
            var writes = harness.Stream.Writes;
            client.Stream.Write (new KRPC.Service.Messages.Response { Id = 3 });
            Assert.AreEqual (writes + 1, harness.Stream.Writes);
            var message = harness.ReceiveOne ();
            Assert.AreEqual (ContentCase.Response, message.ContentCase);
            Assert.AreEqual (3, message.Response.Id);
        }

        [Test]
        public void WriteStreamUpdate ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            var update = new StreamUpdate ();
            update.Results.Add (new StreamResult { Id = 3, Result = new ProcedureResult { Value = 42, Spec = KRPC.Service.TypeSpec.Create (typeof (int)) } });
            ((IMessageStream)client.Stream).Write (update);
            var message = harness.ReceiveOne ();
            Assert.AreEqual (ContentCase.StreamUpdate, message.ContentCase);
            Assert.AreEqual (1, message.StreamUpdate.Results.Count);
            Assert.AreEqual (3, message.StreamUpdate.Results [0].Id);
        }

        [Test]
        public void RequestInFragmentsInterleavedWithAPing ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            var payload = Google.Protobuf.MessageExtensions.ToByteArray (MessageHarness.Request (4));
            var maskingKey = new byte[] { 1, 2, 3, 4 };
            var frame1 = new Frame (OpCode.Binary, payload.Take (3).ToArray ());
            frame1.Header.FinalFragment = false;
            frame1.Header.MaskingKey = maskingKey;
            var ping = new Frame (OpCode.Ping, new byte[] { 9 });
            ping.Header.MaskingKey = maskingKey;
            var frame2 = new Frame (OpCode.Continue, payload.Skip (3).ToArray ());
            frame2.Header.MaskingKey = maskingKey;
            harness.SendBytes (frame1.ToBytes ());
            harness.SendBytes (ping.ToBytes ());
            harness.SendBytes (frame2.ToBytes ());
            Assert.IsTrue (client.Stream.DataAvailable);
            Assert.AreEqual (4, client.Stream.Read ().Id);
            var pong = harness.ReceiveBytes ();
            Assert.AreEqual (Frame.Pong (new byte[] { 9 }).ToBytes (), pong);

            // A second message after the fragmented one
            harness.Send (MessageHarness.Request (5));
            Assert.IsTrue (client.Stream.DataAvailable);
            Assert.AreEqual (5, client.Stream.Read ().Id);
        }

        static Frame Fragment (OpCode opCode, byte[] payload, bool final)
        {
            var frame = new Frame (opCode, payload);
            frame.Header.FinalFragment = final;
            frame.Header.MaskingKey = new byte[] { 1, 2, 3, 4 };
            return frame;
        }

        [Test]
        public void ConnectionRequestInFragmentsOverTheSizeLimit ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            harness.SendBytes (Fragment (OpCode.Binary, new byte [40 * 1024], false).ToBytes ());
            harness.SendBytes (Fragment (OpCode.Continue, new byte [30 * 1024], false).ToBytes ());
            harness.Server.Update ();
            harness.Server.Update ();
            Assert.AreEqual (Frame.Close (1009, "Message is too large").ToBytes (), harness.ReceiveBytes ());
        }

        [Test]
        public void TextFrameRefusedAtItsStart ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            // A partial first fragment, whose payload is not valid UTF-8
            var first = Fragment (OpCode.Text, new byte[] { 0x61, 0xff, 0x62, 0x63 }, false);
            harness.SendBytes (first.ToBytes ().Take (first.ToBytes ().Length - 2).ToArray ());
            Assert.IsFalse (client.Stream.DataAvailable);
            Assert.AreEqual (Frame.Close (1003, "Text frames are not permitted").ToBytes (), harness.ReceiveBytes ());
        }

        [Test]
        public void StalledFragmentedMessageEndsTheConnection ()
        {
            var harness = Harness ();
            harness.Server.StallTimeout = 0.1;
            harness.Upgrade ();
            var client = harness.Handshake ();
            // The first fragment of a message whose last fragment never arrives
            var payload = Google.Protobuf.MessageExtensions.ToByteArray (MessageHarness.Request (4));
            var frame = new Frame (OpCode.Binary, payload.Take (3).ToArray ());
            frame.Header.FinalFragment = false;
            frame.Header.MaskingKey = new byte[] { 1, 2, 3, 4 };
            harness.SendBytes (frame.ToBytes ());
            Assert.IsFalse (client.Stream.DataAvailable);
            Thread.Sleep (200);
            Assert.IsFalse (client.Stream.DataAvailable);
            Assert.AreEqual (Reason.Timeout, harness.ReceiveOne ().Disconnect.Reason);
            Assert.IsTrue (harness.ReceivedClose);
        }

        [Test]
        public void UnmaskedFrameEndsTheConnection ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.SendBytes (new Frame (OpCode.Binary, new byte[] { 1, 2 }).ToBytes ());
            Assert.IsFalse (client.Stream.DataAvailable);
            Assert.AreEqual (Frame.Close (1002, "Payload is not masked").ToBytes (), harness.ReceiveBytes ());
            Assert.IsFalse (harness.Stream.Closed);
            var close = Frame.Close (1002);
            close.Header.MaskingKey = new byte[] { 1, 2, 3, 4 };
            harness.SendBytes (close.ToBytes ());
            harness.Server.Update ();
            Assert.IsTrue (harness.Stream.Closed);
            Assert.AreEqual (0, harness.ReceiveBytes ().Length);
        }

        [Test]
        public void InvalidFrameBeforeTheHandshakeWritesOneCloseFrame ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            harness.SendBytes (new Frame (OpCode.Binary, new byte[] { 1, 2 }).ToBytes ());
            harness.Server.Update ();
            Assert.AreEqual (Frame.Close (1002, "Payload is not masked").ToBytes (), harness.ReceiveBytes ());
            Assert.AreEqual (0, harness.Server.Clients.Count ());
        }

        [Test]
        public void FrameLengthOutOfRange ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.SendBytes (new byte[] { 0x82, 0xff, 0x7f, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 1, 2, 3, 4 });
            Assert.IsFalse (client.Stream.DataAvailable);
            Assert.AreEqual (Frame.Close (1009, "Frame is too large").ToBytes (), harness.ReceiveBytes ());
            Assert.IsFalse (harness.Stream.Closed);
            harness.Client.PeerClosed = true;
            harness.Server.Update ();
            Assert.IsTrue (harness.Stream.Closed);
        }

        [Test]
        public void StopBeforeTheUpgradeWritesNoFrame ()
        {
            var harness = Harness ();
            harness.Client.PeerClosed = true;
            harness.Server.Stop ();
            Assert.AreEqual (0, harness.ReceiveBytes ().Length);
            Assert.IsTrue (harness.Stream.HalfClosed);
        }

        [Test]
        public void StopWritesADisconnectThenOneCloseFrame ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            harness.Handshake ();
            harness.Client.PeerClosed = true;
            harness.Server.Stop ();
            var disconnect = new KRPC.Schema.KRPC.Message { Disconnect = new KRPC.Schema.KRPC.Disconnect {
                    Reason = Reason.ServerStopped,
                    Message = "The server stopped"
                } };
            var expected = Frame.Binary (Google.Protobuf.MessageExtensions.ToByteArray (disconnect)).ToBytes ()
                .Concat (Frame.Close (1000).ToBytes ()).ToArray ();
            Assert.AreEqual (expected, harness.ReceiveBytes ());
        }

        [Test]
        public void DrainEndsAtTheClosingFrameFromTheClient ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            ((KRPC.Server.IMessageStream)client.Stream).Disconnect (KRPC.Server.DisconnectReason.Timeout, "Timed out");
            Assert.AreEqual (Reason.Timeout, harness.ReceiveOne ().Disconnect.Reason);
            Assert.IsTrue (harness.ReceivedClose);
            var maskingKey = new byte[] { 1, 2, 3, 4 };
            harness.SendBytes (Frame.Binary (new byte[] { 1, 2, 3 }, maskingKey).ToBytes ());
            harness.Server.Update ();
            Assert.IsFalse (harness.Stream.Closed);
            var close = Frame.Close (1000);
            close.Header.MaskingKey = maskingKey;
            harness.SendBytes (close.ToBytes ());
            harness.Server.Update ();
            Assert.IsTrue (harness.Stream.Closed);
            Assert.AreEqual (0, harness.ReceiveBytes ().Length);
        }

        [Test]
        public void MalformedMessageInASession ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.SendBytes (Frame.Binary (new byte[] { 0xff, 0xff }, new byte[] { 1, 2, 3, 4 }).ToBytes ());
            Assert.IsFalse (client.Stream.DataAvailable);
            var messages = harness.Receive ();
            Assert.AreEqual (Reason.MalformedMessage, messages [0].Disconnect.Reason);
            Assert.IsTrue (harness.ReceivedClose);
        }

        [Test]
        public void DisconnectIsAnsweredWithACloseFrame ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.Send (MessageHarness.Disconnect (Reason.Closed));
            Assert.IsFalse (client.Stream.DataAvailable);
            Assert.AreEqual (0, harness.Receive ().Count);
            Assert.IsTrue (harness.ReceivedClose);
            Assert.IsFalse (harness.Stream.Closed);
            var close = Frame.Close (1000);
            close.Header.MaskingKey = new byte[] { 1, 2, 3, 4 };
            harness.SendBytes (close.ToBytes ());
            harness.Server.Update ();
            Assert.IsTrue (harness.Stream.Closed);
        }

        // The bytes the server writes in reply to a close frame from the client
        static byte[] CloseReply (byte[] payload)
        {
            var harness = Harness ();
            harness.Upgrade ();
            harness.Handshake ();
            var close = new Frame (OpCode.Close, payload);
            close.Header.MaskingKey = new byte[] { 1, 2, 3, 4 };
            harness.SendBytes (close.ToBytes ());
            harness.Server.Update ();
            return harness.ReceiveBytes ();
        }

        [Test]
        public void CloseFrameStatusChecks ()
        {
            Assert.AreEqual (Frame.Close ().ToBytes (), CloseReply (new byte [0]));
            Assert.AreEqual (Frame.Close (1002).ToBytes (), CloseReply (new byte[] { 3 }));
            Assert.AreEqual (Frame.Close (1002).ToBytes (), CloseReply (new byte[] { 0x03, 0xe7 }));
            Assert.AreEqual (Frame.Close (1002).ToBytes (), CloseReply (new byte[] { 0x03, 0xec }));
            Assert.AreEqual (Frame.Close (4000).ToBytes (), CloseReply (new byte[] { 0x0f, 0xa0, 0x62, 0x79, 0x65 }));
            Assert.AreEqual (Frame.Close (1002).ToBytes (), CloseReply (new byte[] { 0x03, 0xe8, 0xff }));
            Assert.AreEqual (new byte [0], CloseReply (new byte[] { 0x13, 0x88 }));
        }

        [Test]
        public void RequestsBeforeACloseFrameAreRead ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            harness.Send (MessageHarness.Request (1));
            var close = Frame.Close (1000);
            close.Header.MaskingKey = new byte[] { 1, 2, 3, 4 };
            harness.SendBytes (close.ToBytes ());
            // Read ahead on the game thread
            harness.Server.Update ();
            Assert.IsTrue (client.Connected);
            Assert.AreEqual (1, client.Stream.Read ().Id);
            Assert.IsFalse (client.Stream.DataAvailable);
            Assert.IsFalse (client.Connected);
        }

        [Test]
        public void CloseFrameFromTheClientIsAnsweredThenClosed ()
        {
            var harness = Harness ();
            harness.Upgrade ();
            var client = harness.Handshake ();
            var close = Frame.Close (1000);
            close.Header.MaskingKey = new byte[] { 1, 2, 3, 4 };
            harness.SendBytes (close.ToBytes ());
            Assert.IsFalse (client.Stream.DataAvailable);
            Assert.AreEqual (Frame.Close (1000).ToBytes (), harness.ReceiveBytes ());
            Assert.IsFalse (harness.Stream.Closed);
            harness.Server.Update ();
            Assert.IsTrue (harness.Stream.Closed);
        }

        [Test]
        public void InvalidConnectionRequestGarbage ()
        {
            var response = CheckInvalidConnectionRequest ("deadbeef\r\n\r\n");
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nMalformed request line", response);
        }

        [Test]
        public void InvalidConnectionRequestDuplicateFields ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 13\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nA header field is repeated.", response);
        }

        [Test]
        public void InvalidConnectionRequestWrongProtocolVersion ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/2\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 13\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 505 HTTP Version Not Supported\r\n\r\nUnsupported version HTTP/2", response);
        }

        [Test]
        public void InvalidConnectionRequestWrongURI ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET /foo HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 13\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 404 Not Found\r\n\r\nExpected the path /.", response);
        }

        [Test]
        public void InvalidConnectionRequestWrongMethod ()
        {
            var response = CheckInvalidConnectionRequest (
                               "POST / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 13\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 405 Method Not Allowed\r\n\r\nExpected a GET request.", response);
        }

        [Test]
        public void InvalidConnectionRequestHostFieldMissing ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nHost field not set.", response);
        }

        [Test]
        public void InvalidConnectionRequestUpgradeFieldMissing ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nUpgrade field not set to websocket.", response);
        }

        [Test]
        public void InvalidConnectionRequestUpgradeFieldMalformed ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: foo\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nUpgrade field not set to websocket.", response);
        }

        [Test]
        public void InvalidConnectionRequestConnectionFieldMissing ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nConnection field not set to Upgrade.", response);
        }

        [Test]
        public void InvalidConnectionRequestConnectionFieldMalformed ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: foo\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nConnection field not set to Upgrade.", response);
        }

        [Test]
        public void InvalidConnectionRequestWebSocketKeyMissing ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nSec-WebSocket-Key field not set.", response);
        }

        [Test]
        public void InvalidConnectionRequestWebSocketKeyTooShort ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: Zm9v\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nFailed to decode Sec-WebSocket-Key\nExpected 16 bytes, got 3 bytes.", response);
        }

        [Test]
        public void InvalidConnectionRequestWebSocketKeyMalformed ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: foo\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nFailed to decode Sec-WebSocket-Key\nNot a valid base64 string.", response);
        }

        [Test]
        public void InvalidConnectionRequestWebSocketKeyRepeated ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==, dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 13\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nSec-WebSocket-Key field holds more than one value.", response);
        }

        [Test]
        public void InvalidConnectionRequestWebSocketVersionMissing ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 426 Upgrade Required\r\nSec-WebSocket-Version: 13\r\n\r\nExpected Sec-WebSocket-Version 13.", response);
        }

        [Test]
        public void InvalidConnectionRequestWrongWebSocketVersion ()
        {
            var response = CheckInvalidConnectionRequest (
                               "GET / HTTP/1.1\r\n" +
                               "Host: localhost\r\n" +
                               "Upgrade: websocket\r\n" +
                               "Connection: Upgrade\r\n" +
                               "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                               "Sec-WebSocket-Version: 12\r\n\r\n"
                           );
            Assert.AreEqual ("HTTP/1.1 426 Upgrade Required\r\nSec-WebSocket-Version: 13\r\n\r\nExpected Sec-WebSocket-Version 13.", response);
        }

        [Test]
        public void InvalidConnectionRequestHttp10 ()
        {
            var response = CheckInvalidConnectionRequest (validRequest.Replace ("HTTP/1.1", "HTTP/1.0"));
            Assert.AreEqual ("HTTP/1.1 505 HTTP Version Not Supported\r\n\r\nExpected HTTP/1.1.", response);
        }

        [Test]
        public void InvalidConnectionRequestLowerCaseVersion ()
        {
            var response = CheckInvalidConnectionRequest (validRequest.Replace ("HTTP/1.1", "http/1.1"));
            Assert.AreEqual ("HTTP/1.1 505 HTTP Version Not Supported\r\n\r\nUnsupported version http/1.1", response);
        }

        [Test]
        public void InvalidConnectionRequestAbsoluteTarget ()
        {
            var response = CheckInvalidConnectionRequest (validRequest.Replace ("GET / ", "GET http://localhost/ "));
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nMalformed request line", response);
        }

        [Test]
        public void InvalidConnectionRequestEmptyVersion ()
        {
            var response = CheckInvalidConnectionRequest (validRequest.Replace ("GET / HTTP/1.1", "GET / "));
            Assert.AreEqual ("HTTP/1.1 505 HTTP Version Not Supported\r\n\r\nUnsupported version ", response);
        }

        [Test]
        public void InvalidConnectionRequestHostFieldEmpty ()
        {
            var response = CheckInvalidConnectionRequest (validRequest.Replace ("Host: localhost\r\n", "Host:\r\n"));
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nHost field not set.", response);
        }

        [Test]
        public void ConnectionRequestWithEmptyFieldValue ()
        {
            CheckValidConnectionRequest (validRequest.Replace ("Host: localhost\r\n", "Host: localhost\r\nX-Empty:\r\n"));
        }

        [Test]
        public void InvalidConnectionRequestBareLineFeedInAField ()
        {
            var response = CheckInvalidConnectionRequest (validRequest.Replace ("Host: localhost\r\n", "Host: localhost\r\nX-Test: a\nb\r\n"));
            Assert.AreEqual ("HTTP/1.1 400 Bad Request\r\n\r\nMalformed header field", response);
        }

        [Test]
        public void InvalidConnectionRequestHeaderTooLarge ()
        {
            var response = CheckInvalidConnectionRequest ("GET / HTTP/1.1\r\nX-Long: " + new string ('a', 20000));
            Assert.AreEqual ("HTTP/1.1 431 Request Header Fields Too Large\r\n\r\nThe request header is larger than 16384 bytes", response);
        }

        [Test]
        public void OriginWithACommaRefused ()
        {
            var response = CheckInvalidConnectionRequest (RequestFrom ("http://a.example, http://b.example"));
            Assert.AreEqual ("HTTP/1.1 403 Forbidden\r\n\r\n" +
                "Connections from http://a.example, http://b.example are not allowed. Add the origin to the server's allowed origins.", response);
        }

        [Test]
        public void UpgradeAndFirstFrameInOneRead ()
        {
            var harness = Harness ();
            var frame = Frame.Binary (Google.Protobuf.MessageExtensions.ToByteArray (MessageHarness.ConnectionRequest (KRPC.Server.ProtocolVersion.Current)), new byte[] { 1, 2, 3, 4 });
            harness.SendBytes (Encoding.ASCII.GetBytes (validRequest).Concat (frame.ToBytes ()).ToArray ());
            harness.Server.Update ();
            harness.Server.Update ();
            var bytes = harness.ReceiveBytes ();
            StringAssert.StartsWith (validResponse, Encoding.ASCII.GetString (bytes));
            Assert.AreEqual (1, harness.Server.Clients.Count ());
        }
    }
}
