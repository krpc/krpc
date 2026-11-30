using System.Text;
using KRPC.Server.HttpProtocol;
using NUnit.Framework;

namespace KRPC.Test.Server.HttpProtocol
{
    [TestFixture]
    public class HttpResponseTest
    {
        [TestCase (101, "Switching Protocols")]
        [TestCase (404, "Not Found")]
        [TestCase (426, "Upgrade Required")]
        [TestCase (500, "Internal Server Error")]
        [TestCase (599, "Internal Server Error")]
        public void StatusLine (int status, string reason)
        {
            Assert.AreEqual ("HTTP/1.1 " + status + " " + reason + "\r\n\r\n", new HttpResponse (status).ToString ());
        }

        [Test]
        public void HeadersAndBody ()
        {
            var response = new HttpResponse (200);
            response.AddHeader ("Foo", "Bar");
            response.AddHeader ("Baz", "Alpha");
            response.Body = Encoding.UTF8.GetBytes ("\u20ac");
            CollectionAssert.AreEqual (
                Encoding.UTF8.GetBytes ("HTTP/1.1 200 OK\r\nFoo: Bar\r\nBaz: Alpha\r\n\r\n\u20ac"), response.ToBytes ());
        }

        [Test]
        public void HeaderOutsideAscii ()
        {
            var response = new HttpResponse (200);
            response.AddHeader ("Foo", "\U0001F600");
            var bytes = response.ToBytes ();
            CollectionAssert.DoesNotContain (bytes, (byte)0);
            StringAssert.EndsWith ("\r\n\r\n", Encoding.ASCII.GetString (bytes));
        }
    }
}
