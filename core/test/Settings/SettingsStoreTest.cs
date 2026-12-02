using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KRPC.Settings;
using KRPC.Utils;
using NUnit.Framework;

namespace KRPC.Test.Settings
{
    [TestFixture]
    public class SettingsStoreTest
    {
        string directory;
        string path;
        TestFormat format;
        Configuration config;
        SettingsStore store;
        Action<string, Logger.Severity> writer;
        Logger.Severity level;
        List<string> messages;

        [OneTimeSetUp]
        public void RegisterProtocols ()
        {
            Configuration.ResetProtocols ();
        }

        [SetUp]
        public void SetUp ()
        {
            directory = Path.Combine (Path.GetTempPath (), Path.GetRandomFileName ());
            Directory.CreateDirectory (directory);
            path = Path.Combine (directory, "settings.cfg");
            format = new TestFormat ();
            config = new Configuration ();
            store = new SettingsStore (path, format, config);
            writer = Logger.Writer;
            level = Logger.Level;
            messages = new List<string> ();
            // Without the "[kRPC] Info - " prefix
            Logger.Writer = (message, severity) => messages.Add (message.Substring (message.IndexOf (" - ", StringComparison.Ordinal) + 3));
        }

        [TearDown]
        public void TearDown ()
        {
            Logger.Writer = writer;
            Logger.Level = level;
            Directory.Delete (directory, true);
        }

        // A file holding the settings
        void File (TestTable settings)
        {
            System.IO.File.WriteAllText (path, "settings");
            format.Next = settings;
        }

        static TestTable Server (params object [] entries)
        {
            var table = new TestTable ();
            for (var i = 0; i < entries.Length; i += 2)
                table.Values [(string)entries [i]] = entries [i + 1];
            return table;
        }

        [Test]
        public void NoFile ()
        {
            store.Load ();
            CollectionAssert.Contains (messages, "No settings file at " + path + ", creating one with the defaults");
            Assert.IsTrue (config.MainWindowVisible);
            Assert.AreEqual (new [] { "TCP/IP Server", "WebSockets Server" }, config.Servers.Select (x => x.Name).ToArray ());
            Assert.IsTrue (System.IO.File.Exists (path));
            Assert.AreEqual (2, format.Saved.Tables ["servers"].Count);
        }

        [Test]
        public void BlankFile ()
        {
            System.IO.File.WriteAllText (path, "  \n");
            store.Load ();
            Assert.AreEqual (2, config.Servers.Count);
            Assert.IsFalse (System.IO.File.Exists (path + ".bak"));
        }

        [Test]
        public void FileThatDoesNotParse ()
        {
            System.IO.File.WriteAllText (path, "settings");
            format.Next = null;
            store.Load ();
            Assert.AreEqual (2, config.Servers.Count);
            Assert.AreEqual ("settings", System.IO.File.ReadAllText (path + ".bak"));
        }

        [Test]
        public void Settings ()
        {
            var settings = new TestTable ();
            settings.Values ["auto_start"] = false;
            settings.Values ["max_call_wait"] = 42L;
            settings.Values ["debug_logging"] = true;
            settings.Values ["hidden_problems"] = "ABC";
            settings.Values ["main_window_rect"] = Tuple.Create (1f, 2f, 3f, 4f);
            File (settings);
            store.Load ();
            Assert.IsFalse (config.AutoStartServers);
            Assert.AreEqual (42, config.MaxCallWait);
            Assert.IsTrue (config.DebugLogging);
            Assert.AreEqual ("ABC", config.HiddenProblems);
            Assert.AreEqual (Tuple.Create (1f, 2f, 3f, 4f), config.MainWindowPosition);
            // A file with no servers has none
            CollectionAssert.IsEmpty (config.Servers);
        }

        [Test]
        public void SettingNotValid ()
        {
            var settings = new TestTable ();
            settings.Values ["auto_start"] = "yes";
            settings.Values ["max_call_wait"] = -1L;
            File (settings);
            store.Load ();
            Assert.IsTrue (config.AutoStartServers);
            Assert.AreEqual (5000, config.MaxCallWait);
            CollectionAssert.Contains (messages, "The setting auto_start in the settings file is not valid, using the default");
            CollectionAssert.Contains (messages, "The setting max_call_wait in the settings file is not valid, using the default");
        }

        [Test]
        public void Clamped ()
        {
            var settings = new TestTable ();
            settings.Values ["target_frame_rate"] = 100000L;
            settings.Values ["max_time_per_frame"] = 0L;
            File (settings);
            store.Load ();
            Assert.AreEqual (Configuration.TargetFrameRateMax, config.TargetFrameRate);
            Assert.AreEqual (Configuration.MaxTimePerFrameMin, config.MaxTimePerFrame);
        }

        [Test]
        public void ServerEntries ()
        {
            var id = Guid.NewGuid ();
            var settings = new TestTable ();
            var named = Server ("id", id.ToString (), "name", "Server", "protocol", "ProtocolBuffersOverTCP");
            named.Protocol.Add (new KeyValuePair<string, string> ("tcpip_port", "1"));
            named.Protocol.Add (new KeyValuePair<string, string> ("tcpip_port", "2"));
            named.Protocol.Add (new KeyValuePair<string, string> ("tcpip_address", null));
            settings.Tables ["servers"] = new List<TestTable> {
                named,
                Server ("id", "not an id", "name", "", "protocol", "ProtocolBuffersOverWebsockets"),
                Server ("id", Guid.NewGuid ().ToString (), "name", "No protocol"),
                null
            };
            settings.Values ["expanded_servers"] = new List<string> { id.ToString (), Guid.NewGuid ().ToString () };
            File (settings);
            store.Load ();
            Assert.AreEqual (2, config.Servers.Count);
            var server = config.Servers [0];
            Assert.AreEqual (id, server.Id);
            Assert.AreEqual (new Dictionary<string, string> { { "tcpip_port", "2" } }, server.Settings);
            Assert.AreNotEqual (Guid.Empty, config.Servers [1].Id);
            Assert.AreEqual ("Server 2", config.Servers [1].Name);
            Assert.AreEqual (new [] { id }, config.ExpandedServers.ToArray ());
            CollectionAssert.Contains (messages, "The setting tcpip_address of server Server in the settings file is not valid, leaving it out");
            CollectionAssert.Contains (messages, "The setting id in the settings file is not valid, using the default");
            Assert.AreEqual (2, messages.Count (x => x == "Ignoring a server in the settings file that is not valid"));
        }

        [Test]
        public void SaveAndLoad ()
        {
            store.Load ();
            config.AutoAcceptConnections = false;
            config.TickHoldTimeout = 7;
            config.ExpandedServers.Add (config.Servers [1].Id);
            store.Save ();
            var ids = config.Servers.Select (x => x.Id).ToArray ();
            var other = new Configuration ();
            format.Next = format.Saved;
            new SettingsStore (path, format, other).Load ();
            Assert.IsFalse (other.AutoAcceptConnections);
            Assert.AreEqual (7, other.TickHoldTimeout);
            Assert.AreEqual (ids, other.Servers.Select (x => x.Id).ToArray ());
            Assert.AreEqual (config.Servers [1].Settings, other.Servers [1].Settings);
            Assert.AreEqual (new [] { ids [1] }, other.ExpandedServers.ToArray ());
        }

        [Test]
        public void ProtocolSettingsByKind ()
        {
            store.Load ();
            var server = new Configuration.Server { Protocol = "ProtocolBuffersOverTCP" };
            server.Settings ["tcpip_port"] = "50000";
            server.Settings ["tcpip_address"] = "127.0.0.1";
            config.Servers.Clear ();
            config.Servers.Add (server);
            store.Save ();
            var servers = format.Saved.Tables ["servers"];
            Assert.AreEqual (new [] { "tcpip_port: number", "tcpip_address: text" }, servers [0].ProtocolKinds.ToArray ());
        }

        [Test]
        public void ProtocolNotAvailableSavedAsRead ()
        {
            var settings = new TestTable ();
            var server = Server ("name", "Server", "protocol", "NotAProtocol");
            server.Protocol.Add (new KeyValuePair<string, string> ("port", "50000"));
            server.Protocol.Add (new KeyValuePair<string, string> ("code", "007"));
            server.Numbers.Add ("port");
            settings.Tables ["servers"] = new List<TestTable> { server };
            File (settings);
            store.Load ();
            var saved = format.Saved.Tables ["servers"] [0];
            Assert.AreEqual (new [] { "port: number", "code: text" }, saved.ProtocolKinds.ToArray ());
            Assert.AreEqual (new [] { "50000", "007" }, saved.Protocol.Select (x => x.Value).ToArray ());
        }

        [Test]
        public void UseDefaultsAfterAFileThatCannotBeRead ()
        {
            System.IO.File.WriteAllText (path, "settings");
            store.SettingsFile.Wait = _ => { };
            using (new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                store.Load ();
                Assert.IsNotNull (store.SettingsFile.ReadError);
                CollectionAssert.IsEmpty (config.Servers);
                Assert.IsNull (format.Saved);
            }
            store.UseDefaults ();
            Assert.IsNull (store.SettingsFile.ReadError);
            Assert.AreEqual (2, config.Servers.Count);
            Assert.IsNotNull (format.Saved);
        }

        // Settings as values by key, and lists of tables by key
        sealed class TestTable : ISettingsReader, ISettingsWriter
        {
            public readonly Dictionary<string, object> Values = new Dictionary<string, object> ();
            public readonly Dictionary<string, List<TestTable>> Tables = new Dictionary<string, List<TestTable>> ();
            public readonly List<KeyValuePair<string, string>> Protocol = new List<KeyValuePair<string, string>> ();

            public bool Contains (string key)
            {
                return Values.ContainsKey (key) || Tables.ContainsKey (key);
            }

            public bool GetBoolean (string key)
            {
                return Get<bool> (key);
            }

            public uint GetUInt (string key)
            {
                return checked ((uint)Get<long> (key));
            }

            public string GetString (string key)
            {
                return Get<string> (key);
            }

            public IList<string> GetStrings (string key)
            {
                return Get<List<string>> (key);
            }

            public Tuple<float, float, float, float> GetRect (string key)
            {
                return Get<Tuple<float, float, float, float>> (key);
            }

            public IList<ISettingsReader> GetTables (string key)
            {
                return Tables [key].Cast<ISettingsReader> ().ToList ();
            }

            // The protocol settings that are numbers
            public readonly HashSet<string> Numbers = new HashSet<string> ();

            public bool IsNumber (string key)
            {
                return Numbers.Contains (key);
            }

            public IEnumerable<KeyValuePair<string, string>> ProtocolSettings (ICollection<string> serverKeys)
            {
                return Protocol;
            }

            T Get<T> (string key)
            {
                var value = Values [key];
                if (!(value is T))
                    throw new FormatException ();
                return (T)value;
            }

            public void Comment (string text)
            {
            }

            public void BlankLine ()
            {
            }

            public void Write (string key, bool value)
            {
                Values [key] = value;
            }

            public void Write (string key, uint value)
            {
                Values [key] = (long)value;
            }

            public void Write (string key, string value)
            {
                Values [key] = value;
            }

            public void Write (string key, IList<string> values)
            {
                Values [key] = values.ToList ();
            }

            public void Write (string key, Tuple<float, float, float, float> value)
            {
                Values [key] = value;
            }

            public ISettingsWriter AddTable (string key)
            {
                if (!Tables.ContainsKey (key))
                    Tables [key] = new List<TestTable> ();
                var table = new TestTable ();
                Tables [key].Add (table);
                return table;
            }

            // The kind of each protocol setting written, as the key and the value's type
            public readonly List<string> ProtocolKinds = new List<string> ();

            public void WriteProtocolSetting (string key, uint value)
            {
                Protocol.Add (new KeyValuePair<string, string> (key, value.ToString (System.Globalization.CultureInfo.InvariantCulture)));
                ProtocolKinds.Add (key + ": number");
            }

            public void WriteProtocolSetting (string key, string value)
            {
                Protocol.Add (new KeyValuePair<string, string> (key, value));
                ProtocolKinds.Add (key + ": text");
            }
        }

        // Parses any text as the next settings, or fails to parse with none
        sealed class TestFormat : ISettingsFormat
        {
            public TestTable Next { get; set; }

            public TestTable Saved { get; private set; }

            public ISettingsReader Parse (string text)
            {
                if (Next == null)
                    throw new FormatException ();
                return Next;
            }

            public void Save (string path, Action<ISettingsWriter> write)
            {
                var table = new TestTable ();
                write (table);
                System.IO.File.WriteAllText (path, "saved");
                Saved = table;
            }
        }
    }
}
