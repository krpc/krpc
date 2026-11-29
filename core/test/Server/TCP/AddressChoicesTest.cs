using System.Net;
using KRPC.Server.TCP;
using NUnit.Framework;

namespace KRPC.Test.Server.TCP
{
    [TestFixture]
    public class AddressChoicesTest
    {
        [Test]
        public void Entries ()
        {
            var choices = new AddressChoices ();
            Assert.AreEqual ("localhost", choices.Names [0]);
            Assert.AreEqual ("Any", choices.Names [1]);
            Assert.AreEqual ("Manual", choices.Names [choices.Manual]);
            Assert.AreEqual (choices.Names.Count - 1, choices.Manual);
            Assert.AreEqual (IPAddress.Loopback.ToString (), choices.Address (0));
            Assert.AreEqual (IPAddress.Any.ToString (), choices.Address (1));
            Assert.IsNull (choices.Address (choices.Manual));
            for (var i = 2; i < choices.Manual; i++)
                Assert.AreEqual (choices.Names [i], choices.Address (i));
        }

        [Test]
        public void IndexOf ()
        {
            var choices = new AddressChoices ();
            Assert.AreEqual (0, choices.IndexOf ("127.0.0.1"));
            Assert.AreEqual (1, choices.IndexOf ("0.0.0.0"));
            Assert.AreEqual (choices.Manual, choices.IndexOf ("192.0.2.1"));
            Assert.AreEqual (choices.Manual, choices.IndexOf ("not an address"));
            Assert.AreEqual (choices.Manual, choices.IndexOf (null));
        }
    }
}
