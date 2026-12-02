using System.IO;
using System.Text;
using KRPC.Server;
using KRPC.Settings;
using Moq;
using NUnit.Framework;

namespace KRPC.Test.Server.HTTP
{
    [TestFixture]
    public class ServerTest
    {
        MemoryStream input;
        MemoryStream output;
        TestStream stream;
        KRPC.Server.HTTP.Server server;

        [SetUp]
        public void SetUp ()
        {
            // The definitions the server serves carry the core's version
            new Core (new SettingsStore (new Configuration ()));
            input = new MemoryStream ();
            output = new MemoryStream ();
            stream = new TestStream (input, output);
            var byteServer = new Mock<IServer<IByteStream>> ();
            byteServer.Setup (x => x.Running).Returns (true);
            byteServer.Setup (x => x.Address).Returns ("localhost:50003");
            server = new KRPC.Server.HTTP.Server (byteServer.Object, new AllowedOrigins ("http://allowed.example"));
            server.Start ();
            byteServer.Raise (m => m.OnClientConnected += null, new ClientConnectedEventArgs<IByteStream> (new TestClient (stream)));
        }

        // Send the bytes and run an update, returning what the server wrote
        string Send (string request)
        {
            var position = input.Position;
            input.Seek (0, SeekOrigin.End);
            var bytes = Encoding.UTF8.GetBytes (request);
            input.Write (bytes, 0, bytes.Length);
            input.Position = position;
            var start = output.Length;
            server.Update ();
            var written = output.ToArray ();
            return Encoding.UTF8.GetString (written, (int)start, written.Length - (int)start);
        }

        static string Error (string status, string description, string headers = "", bool close = true)
        {
            var body = "{\"error\": {\"service\": \"\", \"name\": \"\", \"description\": \"" + description +
                "\", \"stack_trace\": \"\"}}\n";
            return "HTTP/1.1 " + status + "\r\n" +
                "Content-Type: application/json; charset=utf-8\r\n" +
                "Content-Length: " + Encoding.UTF8.GetByteCount (body) + "\r\n" +
                headers + (close ? "Connection: close\r\n" : string.Empty) + "\r\n" + body;
        }

        const string healthy = "HTTP/1.1 200 OK\r\nContent-Length: 0\r\n\r\n";

        [Test]
        public void HealthCheck ()
        {
            Assert.AreEqual (healthy, Send ("GET / HTTP/1.1\r\nHost: localhost\r\n\r\n"));
        }

        [Test]
        public void HeaderNamesIgnoreCase ()
        {
            Assert.AreEqual (healthy, Send ("GET / HTTP/1.1\r\nHOST: localhost\r\n\r\n"));
        }

        [Test]
        public void EmptyFieldValue ()
        {
            Assert.AreEqual (healthy, Send ("GET / HTTP/1.1\r\nHost: localhost\r\nX-Empty:\r\n\r\n"));
        }

        [Test]
        public void Http10ClosesByDefault ()
        {
            Assert.AreEqual ("HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n",
                Send ("GET / HTTP/1.0\r\nHost: localhost\r\n\r\n"));
        }

        [Test]
        public void Preflight ()
        {
            Assert.AreEqual (
                "HTTP/1.1 204 No Content\r\n" +
                "Access-Control-Allow-Origin: http://allowed.example\r\n" +
                "Vary: Origin\r\n" +
                "Access-Control-Allow-Methods: GET\r\n" +
                "Access-Control-Allow-Headers: Content-Type\r\n" +
                "Access-Control-Max-Age: 600\r\n\r\n",
                Send ("OPTIONS / HTTP/1.1\r\nHost: localhost\r\nOrigin: http://allowed.example\r\n\r\n"));
        }

        [Test]
        public void MethodNotAllowed ()
        {
            Assert.AreEqual (Error ("405 Method Not Allowed", "/ takes GET", "Allow: GET\r\n", false),
                Send ("POST / HTTP/1.1\r\nHost: localhost\r\n\r\n"));
        }

        [Test]
        public void RepeatedFieldsAreJoined ()
        {
            Assert.AreEqual (Error ("403 Forbidden",
                "Requests from http://a.example, http://b.example are not allowed. Add the origin to the server's allowed origins", string.Empty, false),
                Send ("GET / HTTP/1.1\r\nHost: localhost\r\nOrigin: http://a.example\r\nOrigin: http://b.example\r\n\r\n"));
        }

        [Test]
        public void ContinueForAnExpectList ()
        {
            Assert.AreEqual ("HTTP/1.1 100 Continue\r\n\r\n",
                Send ("POST /a HTTP/1.1\r\nHost: localhost\r\nContent-Length: 2\r\nExpect: 100-continue\r\nExpect: 100-continue\r\n\r\n"));
        }

        [Test]
        public void MalformedRequestLine ()
        {
            Assert.AreEqual (Error ("400 Bad Request", "Malformed request line"), Send ("GET foo HTTP/1.1\r\nHost: localhost\r\n\r\n"));
        }

        [Test]
        public void UnsupportedVersion ()
        {
            Assert.AreEqual (Error ("505 HTTP Version Not Supported", "Unsupported version HTTP/2.0"),
                Send ("GET / HTTP/2.0\r\nHost: localhost\r\n\r\n"));
        }

        [Test]
        public void MalformedField ()
        {
            Assert.AreEqual (Error ("400 Bad Request", "Malformed header field"), Send ("GET / HTTP/1.1\r\nHost: localhost\r\nX-Test: a\nb\r\n\r\n"));
        }

        [Test]
        public void MalformedContentLength ()
        {
            Assert.AreEqual (Error ("400 Bad Request", "Malformed Content-Length"),
                Send ("POST /a HTTP/1.1\r\nHost: localhost\r\nContent-Length: x\r\n\r\n"));
        }

        // The header is the request up to the blank line that ends it
        static string RequestWithHeaderOf (int length)
        {
            const string start = "GET / HTTP/1.1\r\nHost: localhost\r\nX-Pad: ";
            return start + new string ('a', length - start.Length) + "\r\n\r\n";
        }

        [Test]
        public void HeaderAtTheLimit ()
        {
            Assert.AreEqual (healthy, Send (RequestWithHeaderOf (16 * 1024)));
        }

        [Test]
        public void HeaderOverTheLimit ()
        {
            Assert.AreEqual (Error ("431 Request Header Fields Too Large", "The request header is larger than 16384 bytes"),
                Send (RequestWithHeaderOf (16 * 1024 + 1)));
        }

        [Test]
        public void HeaderWithNoEndOverTheLimit ()
        {
            Assert.AreEqual (string.Empty, Send ("GET / HTTP/1.1\r\nX-Pad: " + new string ('a', 16 * 1024 - 30)));
            Assert.AreEqual (Error ("431 Request Header Fields Too Large", "The request header is larger than 16384 bytes"),
                Send (new string ('a', 100)));
        }
    }
}
