using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KRPC.Utils;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    [TestFixture]
    public class SettingsFileTest
    {
        string directory;
        string path;
        SettingsFile file;
        Action<string, Logger.Severity> writer;
        List<string> warnings;

        [SetUp]
        public void SetUp ()
        {
            directory = Path.Combine (Path.GetTempPath (), Path.GetRandomFileName ());
            Directory.CreateDirectory (directory);
            path = Path.Combine (directory, "settings.cfg");
            file = new SettingsFile (path);
            writer = Logger.Writer;
            warnings = new List<string> ();
            // Without the "[kRPC] Warning - " prefix
            Logger.Writer = (message, severity) => {
                if (severity == Logger.Severity.Warning)
                    warnings.Add (message.Substring (message.IndexOf (" - ", StringComparison.Ordinal) + 3));
            };
        }

        [TearDown]
        public void TearDown ()
        {
            Logger.Writer = writer;
            Directory.Delete (directory, true);
        }

        void Write (string text)
        {
            File.WriteAllText (path, text);
        }

        void SaveText (string text)
        {
            file.Save (x => File.WriteAllText (x, text));
        }

        [Test]
        public void ReadAMissingFile ()
        {
            Assert.IsNull (file.Read (1));
            Assert.IsFalse (file.Kept);
            CollectionAssert.IsEmpty (warnings);
        }

        [Test]
        public void ReadAFile ()
        {
            Write ("settings");
            Assert.AreEqual ("settings", file.Read (1));
            Assert.IsFalse (file.Kept);
            CollectionAssert.IsEmpty (warnings);
        }

        [Test]
        public void AFileThatCannotBeReadIsKept ()
        {
            Write ("settings");
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                Assert.IsNull (file.Read (1));
                Assert.IsTrue (file.Kept);
            }
            StringAssert.StartsWith (
                "Failed to read settings from " + path + ", keeping the file until the player retries or uses the defaults: ",
                warnings.Single ());
            SaveText ("defaults");
            Assert.AreEqual ("settings", File.ReadAllText (path));
            // A later read that succeeds ends the keep
            Assert.AreEqual ("settings", file.Read (1));
            Assert.IsFalse (file.Kept);
            SaveText ("defaults");
            Assert.AreEqual ("defaults", File.ReadAllText (path));
        }

        [Test]
        public void AFileThatCanBeReadAtALaterAttemptIsRead ()
        {
            Write ("settings");
            var waits = new List<TimeSpan> ();
            using (var stream = new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                // Released after the second attempt
                file.Wait = x => {
                    waits.Add (x);
                    if (waits.Count == 2)
                        stream.Dispose ();
                };
                Assert.AreEqual ("settings", file.Read (SettingsFile.StartupAttempts));
            }
            Assert.IsFalse (file.Kept);
            CollectionAssert.IsEmpty (warnings);
            Assert.AreEqual (new [] { TimeSpan.FromSeconds (1), TimeSpan.FromSeconds (1) }, waits);
        }

        [Test]
        public void AFileThatCannotBeReadAtAnyAttemptIsKept ()
        {
            Write ("settings");
            var waits = new List<TimeSpan> ();
            file.Wait = waits.Add;
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                Assert.IsNull (file.Read (SettingsFile.StartupAttempts));
                Assert.IsTrue (file.Kept);
            }
            Assert.AreEqual (2, waits.Count);
            StringAssert.StartsWith (
                "Failed to read settings from " + path + ", keeping the file until the player retries or uses the defaults: ",
                warnings.Single ());
        }

        [Test]
        public void ASingleAttemptDoesNotWait ()
        {
            Write ("settings");
            var waits = new List<TimeSpan> ();
            file.Wait = waits.Add;
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.IsNull (file.Read (1));
            Assert.IsTrue (file.Kept);
            CollectionAssert.IsEmpty (waits);
        }

        [Test]
        public void BackUp ()
        {
            Write ("not settings");
            file.Read (1);
            file.BackUp ();
            Assert.IsFalse (file.Kept);
            Assert.AreEqual ("not settings", File.ReadAllText (path + ".bak"));
            Assert.AreEqual (new [] {
                "Failed to parse settings from " + path + ", copied it to " + path + ".bak and replacing it with the defaults"
            }, warnings);
        }

        [Test]
        public void AFileThatCannotBeBackedUpIsKept ()
        {
            Write ("not settings");
            // A directory in the way of the copy
            Directory.CreateDirectory (path + ".bak");
            file.Read (1);
            file.BackUp ();
            Assert.IsTrue (file.Kept);
            StringAssert.StartsWith (
                "Failed to parse settings from " + path + ", using the defaults and keeping the file, as it could not be copied: ",
                warnings.Single ());
            SaveText ("defaults");
            Assert.AreEqual ("not settings", File.ReadAllText (path));
        }

        // A read that keeps the file, as another program holds it open
        void ReadWhileHeldOpen ()
        {
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                file.Read (1);
            warnings.Clear ();
        }

        [Test]
        public void AFileThatCannotBeReadHasAReadError ()
        {
            Write ("settings");
            ReadWhileHeldOpen ();
            Assert.IsTrue (file.Kept);
            StringAssert.StartsWith ("Failed to read the server settings from " + path + ": ", file.ReadError);
            // A later read that succeeds clears it
            file.Read (1);
            Assert.IsNull (file.ReadError);
        }

        [Test]
        public void ARetryIsRetrying ()
        {
            Write ("settings");
            ReadWhileHeldOpen ();
            Assert.IsFalse (file.Retrying);
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.IsNull (file.Retry ());
            Assert.IsTrue (file.Kept);
            Assert.IsTrue (file.Retrying);
            Assert.AreEqual ("settings", file.Retry ());
            Assert.IsFalse (file.Kept);
        }

        [Test]
        public void UseDefaults ()
        {
            Write ("settings");
            ReadWhileHeldOpen ();
            file.UseDefaults ();
            Assert.IsFalse (file.Kept);
            Assert.IsNull (file.ReadError);
            Assert.AreEqual ("settings", File.ReadAllText (path + ".bak"));
            Assert.AreEqual (new [] {
                "Copied settings that could not be read from " + path + " to " + path + ".bak, replacing it with the defaults"
            }, warnings);
            SaveText ("defaults");
            Assert.AreEqual ("defaults", File.ReadAllText (path));
        }

        [Test]
        public void UseDefaultsWithoutABackUp ()
        {
            Write ("settings");
            ReadWhileHeldOpen ();
            // A directory in the way of the copy
            Directory.CreateDirectory (path + ".bak");
            file.UseDefaults ();
            Assert.IsFalse (file.Kept);
            Assert.IsNull (file.ReadError);
            StringAssert.StartsWith (
                "Failed to copy settings that could not be read from " + path + " to " + path + ".bak, replacing it with the defaults without a backup: ",
                warnings.Single ());
            SaveText ("defaults");
            Assert.AreEqual ("defaults", File.ReadAllText (path));
        }

        [Test]
        public void SaveCreatesTheDirectory ()
        {
            path = Path.Combine (directory, "PluginData", "settings.cfg");
            file = new SettingsFile (path);
            SaveText ("settings");
            Assert.AreEqual ("settings", File.ReadAllText (path));
        }

        [Test]
        public void AFailedSaveIsLogged ()
        {
            // A file in the way of the directory
            File.WriteAllText (Path.Combine (directory, "PluginData"), string.Empty);
            path = Path.Combine (directory, "PluginData", "settings.cfg");
            file = new SettingsFile (path);
            SaveText ("settings");
            StringAssert.StartsWith ("Failed to save settings to " + path + ": ", warnings.Single ());
        }

        [Test]
        public void AFailedSaveHasASaveErrorUntilASaveSucceeds ()
        {
            // A file in the way of the directory
            var blocker = Path.Combine (directory, "PluginData");
            File.WriteAllText (blocker, string.Empty);
            path = Path.Combine (directory, "PluginData", "settings.cfg");
            file = new SettingsFile (path);
            SaveText ("settings");
            StringAssert.StartsWith ("Failed to save the server settings: ", file.SaveError);
            File.Delete (blocker);
            SaveText ("settings");
            Assert.IsNull (file.SaveError);
        }
    }
}
