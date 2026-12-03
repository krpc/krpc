using NUnit.Framework;

namespace KRPC.Test
{
    [TestFixture]
    [SetCulture ("en-US")]
    public class StatisticsTextTest
    {
        [Test]
        public void FrameRate ()
        {
            var config = new Configuration ();
            config.TargetFrameRate = 30;
            config.AdaptiveRateControl = true;
            Assert.AreEqual ("1,000 fps (target 30)", StatisticsText.FrameRate (999.6f, config));
            config.AdaptiveRateControl = false;
            Assert.AreEqual ("60 fps", StatisticsText.FrameRate (59.6f, config));
        }

        [TestCase (0f, "0.00 ms")]
        [TestCase (0.0123f, "12.30 ms")]
        [TestCase (1.5f, "1500.00 ms")]
        public void Milliseconds (float seconds, string text)
        {
            Assert.AreEqual (text, StatisticsText.Milliseconds (seconds));
        }

        [TestCase (0, "0")]
        [TestCase (2.5, "2")]
        [TestCase (3.5, "4")]
        [TestCase (1234567.8, "1,234,568")]
        public void Count (double value, string text)
        {
            Assert.AreEqual (text, StatisticsText.Count (value));
        }

        [TestCase (0ul, "0 B")]
        [TestCase (1023ul, "1023 B")]
        [TestCase (1536ul, "1.5 KB")]
        [TestCase (1048575ul, "1 MB")]
        [TestCase (3145728ul, "3 MB")]
        [TestCase (5500000000ul, "5.1 GB")]
        public void BytesToString (ulong bytes, string text)
        {
            Assert.AreEqual (text, StatisticsText.BytesToString (bytes));
        }

        [Test]
        public void Rates ()
        {
            Assert.AreEqual ("3/s (1,234)", StatisticsText.CountRate (2.6, 1234));
            Assert.AreEqual ("1.5 KB/s (3 MB)", StatisticsText.BytesRate (1536.7, 3145728));
        }
    }
}
