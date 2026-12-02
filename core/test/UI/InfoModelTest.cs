using System.Linq;
using KRPC.Settings;
using KRPC.UI;
using NUnit.Framework;

namespace KRPC.Test.UI
{
    [TestFixture]
    public class InfoModelTest
    {
        Core core;

        [SetUp]
        public void SetUp ()
        {
            core = new Core (new SettingsStore (new Configuration ()));
        }

        [TearDown]
        public void TearDown ()
        {
            core.Dispose ();
        }

        [Test]
        public void TheValuesRefreshFiveTimesASecond ()
        {
            var time = 0.0;
            var model = new InfoModel (core, () => time);
            var frameRate = model.Sections [0].Rows [0];
            StringAssert.EndsWith ("(target 60)", frameRate.Value);
            core.Configuration.TargetFrameRate = 30;
            time = 0.1;
            model.Update ();
            StringAssert.EndsWith ("(target 60)", frameRate.Value);
            time = 0.3;
            model.Update ();
            StringAssert.EndsWith ("(target 30)", frameRate.Value);
        }

        [Test]
        public void ClearRefreshesAtOnce ()
        {
            var model = new InfoModel (core, () => 0);
            core.Configuration.AdaptiveRateControl = false;
            model.Clear ();
            StringAssert.DoesNotContain ("target", model.Sections [0].Rows [0].Value);
        }

        [Test]
        public void TheSectionsAndRows ()
        {
            var model = new InfoModel (core, () => 0);
            Assert.AreEqual (new [] { "Frame", "Calls", "Streams", "Network" }, model.Sections.Select (x => x.Heading).ToArray ());
            Assert.AreEqual (new [] { "Executing", "Waiting", "Streams" },
                model.Sections [0].Rows.Where (x => x.Indented).Select (x => x.Label).ToArray ());
            Assert.AreEqual ("-", model.Sections [1].Rows.First (x => x.Label == "Limited by").Value);
        }
    }
}
