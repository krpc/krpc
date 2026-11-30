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
        public void CompleteIsValidTruncated ()
        {
            int length = 0;
            Assert.IsTrue (Text.IsValidTruncatedUTF8 (euro, 0, euro.Length, ref length));
            Assert.AreEqual (0, length);
        }

        [Test]
        public void EmptyIsValidTruncated ()
        {
            int length = 0;
            Assert.IsTrue (Text.IsValidTruncatedUTF8 (euro, 0, 0, ref length));
            Assert.AreEqual (0, length);
        }

        [Test]
        public void TruncatedCharacter ()
        {
            for (var cut = 1; cut <= 2; cut++) {
                int length = 0;
                Assert.IsTrue (Text.IsValidTruncatedUTF8 (euro, 0, euro.Length - cut, ref length));
                Assert.AreEqual (3 - cut, length);
            }
        }

        [Test]
        public void InvalidBeforeTruncatedCharacter ()
        {
            var data = new byte [] { 0xff, 0xe2, 0x82 };
            int length = 0;
            Assert.IsFalse (Text.IsValidTruncatedUTF8 (data, 0, data.Length, ref length));
        }

        [Test]
        public void TooManyContinuationBytes ()
        {
            var data = new byte [] { 0x61, 0xc3, 0xa9, 0xa9 };
            int length = 0;
            Assert.IsFalse (Text.IsValidTruncatedUTF8 (data, 0, data.Length, ref length));
        }

        [Test]
        public void OnlyContinuationBytes ()
        {
            var data = new byte [] { 0x82, 0xac };
            int length = 0;
            Assert.IsFalse (Text.IsValidTruncatedUTF8 (data, 0, data.Length, ref length));
        }

        [Test]
        public void AboveMaximumCodePoint ()
        {
            var data = new byte [] { 0x61, 0xf4, 0x90 };
            int length = 0;
            Assert.IsFalse (Text.IsValidTruncatedUTF8 (data, 0, data.Length, ref length));
        }
    }
}
