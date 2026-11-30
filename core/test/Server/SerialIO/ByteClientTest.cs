using KRPC.Server.SerialIO;
using System.IO.Ports;
using NUnit.Framework;

namespace KRPC.Test.Server.SerialIO
{
    [TestFixture]
    public class ClientTest
    {
        [Test]
        public void Equality ()
        {
            var clientA = new ByteClient (new BufferedPort (new SerialPortAdapter (new SerialPort ())));
            ByteClient clientA2 = clientA;
            var clientB = new ByteClient (new BufferedPort (new SerialPortAdapter (new SerialPort ())));
            Assert.IsTrue (clientA.Equals (clientA));
            Assert.IsFalse (clientA.Equals (clientB));
            Assert.IsTrue (clientA.Equals (clientA2));
            Assert.AreEqual (clientA.GetHashCode (), clientA2.GetHashCode ());
        }

        [Test]
        public void NotConnected ()
        {
            var client = new ByteClient (new BufferedPort (new SerialPortAdapter (new SerialPort ())));
            Assert.IsFalse (client.Connected);
            Assert.AreEqual (client.Guid.ToString (), client.Name);
            Assert.AreEqual (new SerialPort ().PortName, client.Address);
            Assert.DoesNotThrow (client.Close);
        }
    }
}
