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
            Assert.IsNull (file.Read ());
            Assert.IsFalse (file.Kept);
            CollectionAssert.IsEmpty (warnings);
        }

        [Test]
        public void ReadAFile ()
        {
            Write ("settings");
            Assert.AreEqual ("settings", file.Read ());
            Assert.IsFalse (file.Kept);
            CollectionAssert.IsEmpty (warnings);
        }

        [Test]
        public void AFileThatCannotBeReadIsKept ()
        {
            Write ("settings");
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                Assert.IsNull (file.Read ());
                Assert.IsTrue (file.Kept);
            }
            StringAssert.StartsWith (
                "Failed to read settings from " + path + ", using the defaults and keeping the file: ",
                warnings.Single ());
            SaveText ("defaults");
            Assert.AreEqual ("settings", File.ReadAllText (path));
            // A later read that succeeds ends the keep
            Assert.AreEqual ("settings", file.Read ());
            Assert.IsFalse (file.Kept);
            SaveText ("defaults");
            Assert.AreEqual ("defaults", File.ReadAllText (path));
        }

        [Test]
        public void BackUp ()
        {
            Write ("not settings");
            file.Read ();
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
            file.Read ();
            file.BackUp ();
            Assert.IsTrue (file.Kept);
            StringAssert.StartsWith (
                "Failed to parse settings from " + path + ", using the defaults and keeping the file, as it could not be copied: ",
                warnings.Single ());
            SaveText ("defaults");
            Assert.AreEqual ("not settings", File.ReadAllText (path));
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
    }
}
