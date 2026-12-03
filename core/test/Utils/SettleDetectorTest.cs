using KRPC.Utils;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    [TestFixture]
    public class SettleDetectorTest
    {
        double time;
        SettleDetector settle;

        [SetUp]
        public void SetUp ()
        {
            time = 0;
            settle = new SettleDetector (() => time);
        }

        [Test]
        public void ACountSettlesWhenItHolds ()
        {
            Assert.IsFalse (settle.Update (1));
            Assert.IsFalse (settle.Update (2));
            Assert.IsTrue (settle.Update (2));
        }

        [Test]
        public void ResetStartsCountingAgain ()
        {
            settle.Update (2);
            settle.Reset ();
            Assert.IsFalse (settle.Update (2));
            Assert.IsTrue (settle.Update (2));
        }

        [Test]
        public void NothingToCountNeverSettles ()
        {
            settle.Update (2);
            Assert.IsFalse (settle.Update (-1));
            Assert.IsFalse (settle.Update (2));
        }

        [Test]
        public void ZeroSettlesAfterASecondAndTenUpdates ()
        {
            // Ten updates within the second
            for (var i = 0; i < 10; i++)
                Assert.IsFalse (settle.Update (0));
            time = 1;
            Assert.IsTrue (settle.Update (0));
        }

        [Test]
        public void ZeroNeedsTenUpdatesAfterLongFrames ()
        {
            settle.Update (0);
            time = 5;
            Assert.IsFalse (settle.Update (0));
        }
    }
}
