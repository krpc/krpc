using System.Collections.Generic;
using System.Text;
using KRPC.Server.HttpProtocol;
using NUnit.Framework;

namespace KRPC.Test.Server.HttpProtocol
{
    [TestFixture]
    public class HttpRequestTest
    {
        static HttpRequest Parse (string header)
        {
            var data = Encoding.ASCII.GetBytes (header + "\r\n\r\nbody");
            var request = HttpRequest.Read (data, 0, data.Length);
            Assert.AreEqual (header.Length + 4, request.Length);
            return request;
        }

        static void CheckMalformed (int status, string message, string header)
        {
            var e = Assert.Throws<RequestException> (() => Parse (header));
            Assert.AreEqual (status, e.Status);
            Assert.AreEqual (message, e.Message);
        }

        [Test]
        public void ValidRequest ()
        {
            var request = Parse (
                "GET /path/to/resource?arg=value HTTP/1.1\r\n" +
                "Header1: Value1\r\n" +
                "Header2:Value2\r\n" +
                "Header3: Value3, Value4\r\n" +
                "HEADER1: Value5\r\n" +
                "Empty:");
            Assert.AreEqual ("GET", request.Method);
            Assert.AreEqual ("/path/to/resource?arg=value", request.Target);
            Assert.AreEqual ("/path/to/resource", request.Path);
            Assert.AreEqual ("HTTP/1.1", request.Version);
            var expected = new Dictionary<string, string> {
                { "header1", "Value1, Value5" },
                { "header2", "Value2" },
                { "header3", "Value3, Value4" },
                { "empty", string.Empty }
            };
            CollectionAssert.AreEquivalent (expected, request.Headers);
            Assert.IsTrue (request.RepeatedField);
            Assert.AreEqual ("Value1, Value5", request.Header ("header1"));
            Assert.IsNull (request.Header ("missing"));
        }

        [Test]
        public void Values ()
        {
            var request = Parse ("GET / HTTP/1.1\r\nA: x ,Y\r\nA: z\r\nB:");
            CollectionAssert.AreEqual (new [] { "x", "Y", "z" }, request.Values ("a"));
            CollectionAssert.AreEqual (new [] { string.Empty }, request.Values ("b"));
            CollectionAssert.IsEmpty (request.Values ("c"));
            Assert.IsTrue (request.HasToken ("a", "y"));
            Assert.IsFalse (request.HasToken ("a", "w"));
        }

        [Test]
        public void NameOfTokenCharacters ()
        {
            Assert.AreEqual ("v", Parse ("GET / HTTP/1.1\r\nX-A_b.1!#$%&'*+^`|~: v").Header ("x-a_b.1!#$%&'*+^`|~"));
        }

        [Test]
        public void NoRepeatedField ()
        {
            Assert.IsFalse (Parse ("GET / HTTP/1.1\r\nA: 1\r\nB: 2").RepeatedField);
        }

        [TestCase ("HTTP/1.1", "", true)]
        [TestCase ("HTTP/1.1", "keep-alive, Close", false)]
        [TestCase ("HTTP/1.0", "", false)]
        [TestCase ("HTTP/1.0", "Keep-Alive", true)]
        [TestCase ("HTTP/1.1", "closed", true)]
        [TestCase ("HTTP/1.0", "x-keep-alive", false)]
        public void KeepAlive (string version, string connection, bool keepAlive)
        {
            var request = Parse ("GET / " + version + (connection.Length > 0 ? "\r\nConnection: " + connection : string.Empty));
            Assert.AreEqual (keepAlive, request.KeepAlive);
        }

        [TestCase ("GET HTTP/1.1")]
        [TestCase (" / HTTP/1.1")]
        [TestCase ("GET http://localhost/ HTTP/1.1")]
        [TestCase ("GET / HTTP/1.1 x")]
        public void MalformedRequestLine (string header)
        {
            CheckMalformed (400, "Malformed request line", header);
        }

        [TestCase ("GET / HTTP/2.0", "HTTP/2.0")]
        [TestCase ("GET / http/1.1", "http/1.1")]
        [TestCase ("GET / ", "")]
        public void UnsupportedVersion (string header, string version)
        {
            CheckMalformed (505, "Unsupported version " + version, header);
        }

        [TestCase ("Key Value")]
        [TestCase (":Value")]
        [TestCase ("Key: a\nb")]
        [TestCase ("Key: a\rb")]
        [TestCase ("Key : Value")]
        [TestCase (" Key: Value")]
        [TestCase ("\tKey: Value")]
        [TestCase ("A Key: Value")]
        [TestCase (" : Value")]
        [TestCase ("X@Y: Value")]
        [TestCase ("X(A): Value")]
        public void MalformedHeaderField (string field)
        {
            CheckMalformed (400, "Malformed header field", "GET / HTTP/1.1\r\n" + field);
        }

        [Test]
        public void HeaderNotEnded ()
        {
            var data = Encoding.ASCII.GetBytes ("GET / HTTP/1.1\r\nKey: Value\r\n");
            Assert.IsNull (HttpRequest.Read (data, 0, data.Length));
        }

        [Test]
        public void HeaderAtAnOffset ()
        {
            var data = Encoding.ASCII.GetBytes ("xxGET / HTTP/1.1\r\n\r\nbody");
            var request = HttpRequest.Read (data, 2, data.Length - 2);
            Assert.AreEqual ("/", request.Target);
            Assert.AreEqual (18, request.Length);
        }

        [Test]
        public void HeaderTooLarge ()
        {
            var limit = HttpRequest.MaxHeaderBytes;
            const string start = "GET / HTTP/1.1\r\nX: ";
            var data = Encoding.ASCII.GetBytes (start + new string ('a', limit - start.Length) + "\r\n\r\n");
            Assert.AreEqual (limit + 4, HttpRequest.Read (data, 0, data.Length).Length);
            data = Encoding.ASCII.GetBytes (start + new string ('a', limit + 1 - start.Length) + "\r\n\r\n");
            Assert.AreEqual (431, Assert.Throws<RequestException> (() => HttpRequest.Read (data, 0, data.Length)).Status);
            data = Encoding.ASCII.GetBytes (new string ('a', limit + 4));
            Assert.AreEqual (431, Assert.Throws<RequestException> (() => HttpRequest.Read (data, 0, data.Length)).Status);
        }

        [Test]
        public void HeaderAtTheLimitWithItsBlankLineSplit ()
        {
            const string start = "GET / HTTP/1.1\r\nX: ";
            var data = Encoding.ASCII.GetBytes (start + new string ('a', HttpRequest.MaxHeaderBytes - start.Length) + "\r\n\r");
            Assert.IsNull (HttpRequest.Read (data, 0, data.Length));
        }

        static HttpRequest WithBody (string header, string rest, out byte[] data)
        {
            data = Encoding.ASCII.GetBytes (header + "\r\n\r\n" + rest);
            return HttpRequest.Read (data, 0, data.Length);
        }

        [Test]
        public void Body ()
        {
            byte[] data;
            var request = WithBody ("POST / HTTP/1.1\r\nContent-Length: 4", "bodyafter", out data);
            Assert.IsTrue (request.ReadBody (data, 0, data.Length));
            Assert.AreEqual ("body", Encoding.ASCII.GetString (request.Body));
        }

        [Test]
        public void NoBody ()
        {
            byte[] data;
            var request = WithBody ("GET / HTTP/1.1", "next", out data);
            Assert.IsTrue (request.ReadBody (data, 0, data.Length));
            Assert.AreEqual (0, request.Body.Length);
        }

        [Test]
        public void BodyNotArrived ()
        {
            byte[] data;
            var request = WithBody ("POST / HTTP/1.1\r\nContent-Length: 10", "part", out data);
            Assert.IsFalse (request.ReadBody (data, 0, data.Length));
            Assert.IsNull (request.Body);
        }

        [TestCase ("Transfer-Encoding: chunked", 501)]
        [TestCase ("Content-Length: x", 400)]
        [TestCase ("Content-Length: -1", 400)]
        [TestCase ("Content-Length: 16777217", 413)]
        public void BodyRefused (string field, int status)
        {
            byte[] data;
            var request = WithBody ("POST / HTTP/1.1\r\n" + field, string.Empty, out data);
            Assert.AreEqual (status, Assert.Throws<RequestException> (() => request.ReadBody (data, 0, data.Length)).Status);
        }
    }
}
