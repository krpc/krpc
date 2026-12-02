using System;
using System.IO;
using KRPC.Settings;
using KRPC.Test.Settings;
using NUnit.Framework;

namespace KRPC.Test
{
    // The start of the core in a game mod, with its settings file
    [TestFixture]
    public class CoreGameTest
    {
        string directory;
        string path;
        TestSettingsFormat format;

        [SetUp]
        public void SetUp ()
        {
            Configuration.ResetProtocols ();
            Configuration.RegisterProtocols ();
            directory = Path.Combine (Path.GetTempPath (), Path.GetRandomFileName ());
            Directory.CreateDirectory (directory);
            path = Path.Combine (directory, "settings.cfg");
            format = new TestSettingsFormat ();
        }

        [TearDown]
        public void TearDown ()
        {
            Directory.Delete (directory, true);
        }

        Core NewCore ()
        {
            return new Core (new SettingsStore (path, format));
        }

        [Test]
        public void LoadsTheServersOfTheSettings ()
        {
            var core = NewCore ();
            Assert.AreSame (core, Core.Instance);
            Assert.AreEqual (2, core.Servers.Count);
            Assert.IsFalse (core.InGame);
            Assert.IsFalse (core.AnyRunning);
        }

        [Test]
        public void AFileThatCannotBeReadGivesNoServersUntilARetry ()
        {
            File.WriteAllText (path, "settings");
            format.Next = new TestSettingsTable ();
            Core core;
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                var settings = new SettingsStore (path, format);
                settings.SettingsFile.Wait = _ => { };
                core = new Core (settings);
                Assert.IsNotNull (core.Settings.ReadError);
                Assert.AreEqual (0, core.Servers.Count);
            }
            format.Next = null;
            core.RetrySettings ();
            Assert.IsNull (core.Settings.ReadError);
            Assert.AreEqual (2, core.Servers.Count);
        }

        [Test]
        public void UseDefaultsLoadsTheDefaultServers ()
        {
            File.WriteAllText (path, "settings");
            Core core;
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                var settings = new SettingsStore (path, format);
                settings.SettingsFile.Wait = _ => { };
                core = new Core (settings);
                core.UseDefaultSettings ();
            }
            Assert.AreEqual (2, core.Servers.Count);
        }
    }
}
