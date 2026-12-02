using System.Text;
using KRPC.Utils;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    [TestFixture]
    public class TextTest
    {
        static readonly byte[] euro = Encoding.UTF8.GetBytes ("a€");

        [Test]
        public void ValidUTF8 ()
        {
            Assert.IsTrue (Text.IsValidUTF8 (euro, 0, euro.Length));
            Assert.IsTrue (Text.IsValidUTF8 (new byte [0], 0, 0));
        }

        [Test]
        public void InvalidUTF8 ()
        {
            Assert.IsFalse (Text.IsValidUTF8 (euro, 0, euro.Length - 1));
            Assert.IsFalse (Text.IsValidUTF8 (new byte [] { 0x61, 0xff }, 0, 2));
        }

        [Test]
        public void ValidUTF8Range ()
        {
            Assert.IsTrue (Text.IsValidUTF8 (new byte [] { 0xff, 0x61, 0xff }, 1, 1));
        }

        [Test]
        public void Digits ()
        {
            const string digits = "0123";
            Assert.AreSame (digits, Text.Digits (digits));
            Assert.AreEqual ("123", Text.Digits ("a1.2-3"));
            Assert.AreEqual (string.Empty, Text.Digits ("abc"));
        }

        [Test]
        public void Truncate ()
        {
            Assert.AreEqual ("abc", Text.Truncate ("abcdef", 3));
            Assert.AreEqual ("ab", Text.Truncate ("ab", 3));
            Assert.IsNull (Text.Truncate (null, 3));
        }
    }
}
