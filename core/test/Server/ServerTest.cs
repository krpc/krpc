using NUnit.Framework;

namespace KRPC.Test.Server
{
    [TestFixture]
    public class ServerTest
    {
        [TestCase ("Port = 50000", "Port", "50000")]
        [TestCase ("Address: 127.0.0.1", "Address", "127.0.0.1")]
        [TestCase ("Path: a = b", "Path: a", "b")]
        [TestCase ("Ratio: 1: 2", "Ratio", "1: 2")]
        [TestCase ("No separator", null, "No separator")]
        [TestCase ("a=b", null, "a=b")]
        public void SplitInfoLine (string line, string name, string value)
        {
            var row = KRPC.Server.Server.SplitInfoLine (line);
            Assert.AreEqual (name, row.Key);
            Assert.AreEqual (value, row.Value);
        }
    }
}
