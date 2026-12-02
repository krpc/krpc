using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KRPC.Settings;

namespace KRPC
{
    /// <summary>
    /// The server settings, in GameData/kRPC/PluginData/settings.cfg.
    /// </summary>
    static class ConfigurationFile
    {
        static SettingsStore instance;

        /// <summary>
        /// The settings, loaded on first use.
        /// </summary>
        public static SettingsStore Instance {
            get {
                if (instance == null) {
                    // The protocols give the default settings, so they come before the file
                    Configuration.RegisterProtocols ();
                    // The file is relative to the directory of this assembly
                    var assembly = System.Reflection.Assembly.GetExecutingAssembly ().Location;
                    var path = Path.GetDirectoryName (assembly).Replace ('\\', '/') + "/PluginData/settings.cfg";
                    instance = new SettingsStore (path, new ConfigNodeSettings (), Configuration.Instance);
                    instance.Load ();
                }
                return instance;
            }
        }
    }

    /// <summary>
    /// The config node format of the server settings, with KSP's names for the settings.
    /// </summary>
    sealed class ConfigNodeSettings : ISettingsFormat
    {
        const string nodeName = "KRPCConfiguration";
        const string itemName = "Item";

        // The name in the file of each setting
        static readonly Dictionary<string, string> keys = new Dictionary<string, string> {
            { "auto_start", "autoStartServers" },
            { "auto_accept_connections", "autoAcceptConnections" },
            { "confirm_remove_client", "confirmRemoveClient" },
            { "pause_server_with_game", "pauseServerWithGame" },
            { "adaptive_rate_control", "adaptiveRateControl" },
            { "target_frame_rate", "targetFrameRate" },
            { "max_time_per_frame", "maxTimePerFrame" },
            { "max_call_wait", "maxCallWait" },
            { "tick_hold_timeout", "tickHoldTimeout" },
            { "verbose_errors", "verboseErrors" },
            { "debug_logging", "debugLogging" },
            { "hidden_problems", "hiddenServiceProblems" },
            { "main_window_visible", "mainWindowVisible" },
            { "info_window_visible", "infoWindowVisible" },
            { "main_window_rect", "mainWindowPosition" },
            { "info_window_rect", "infoWindowPosition" },
            { "expanded_servers", "expandedServers" },
        };

        static string Key (string key)
        {
            string name;
            return keys.TryGetValue (key, out name) ? name : key;
        }

        public ISettingsReader Parse (string text)
        {
            var node = ConfigNode.Parse (text);
            if (node == null || !node.HasNode (nodeName))
                throw new FormatException ();
            return new NodeReader (node.GetNode (nodeName));
        }

        public void Save (string path, Action<ISettingsWriter> write)
        {
            var root = new ConfigNode ();
            write (new NodeWriter (root.AddNode (nodeName)));
            root.Save (path);
        }

        // The settings file reads "//" as the start of a comment. A value such as
        // http://localhost:8080 is written with %2F%2F in its place. A % is written as %25, so
        // a value holding %2F%2F reads back as written
        static string Encode (string value)
        {
            return value.Replace ("%", "%25").Replace ("//", "%2F%2F");
        }

        static string Decode (string value)
        {
            return value.Replace ("%2F%2F", "//").Replace ("%25", "%");
        }

        sealed class NodeReader : ISettingsReader
        {
            readonly ConfigNode node;

            public NodeReader (ConfigNode node)
            {
                this.node = node;
            }

            public bool Contains (string key)
            {
                key = Key (key);
                return node.HasValue (key) || node.HasNode (key);
            }

            public bool GetBoolean (string key)
            {
                bool value;
                if (!bool.TryParse (Value (key), out value))
                    throw new FormatException ();
                return value;
            }

            public uint GetUInt (string key)
            {
                return uint.Parse (Value (key), NumberStyles.None, CultureInfo.InvariantCulture);
            }

            public string GetString (string key)
            {
                return Decode (Value (key));
            }

            // A comma-separated list
            public IList<string> GetStrings (string key)
            {
                var value = GetString (key);
                return value.Length == 0 ? new List<string> () : value.Split (',').ToList ();
            }

            public Tuple<float, float, float, float> GetRect (string key)
            {
                var rect = Node (key);
                return Tuple.Create (Float (rect, "x"), Float (rect, "y"), Float (rect, "width"), Float (rect, "height"));
            }

            public IList<ISettingsReader> GetTables (string key)
            {
                return Node (key).GetNodes (itemName).Select (x => (ISettingsReader)new NodeReader (x)).ToList ();
            }

            // Every value is text
            public bool IsNumber (string key)
            {
                return false;
            }

            // In their own node, apart from the server's other settings
            public IEnumerable<KeyValuePair<string, string>> ProtocolSettings (ICollection<string> serverKeys)
            {
                if (!node.HasNode ("settings"))
                    yield break;
                foreach (var item in node.GetNode ("settings").GetNodes (itemName)) {
                    var key = item.GetValue ("key");
                    var value = item.GetValue ("value");
                    if (key != null)
                        yield return new KeyValuePair<string, string> (key, value == null ? null : Decode (value));
                }
            }

            string Value (string key)
            {
                var value = node.GetValue (Key (key));
                if (value == null)
                    throw new FormatException ();
                return value;
            }

            ConfigNode Node (string key)
            {
                var child = node.GetNode (Key (key));
                if (child == null)
                    throw new FormatException ();
                return child;
            }

            static float Float (ConfigNode rect, string key)
            {
                var value = rect.GetValue (key);
                if (value == null)
                    throw new FormatException ();
                return float.Parse (value, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }

        sealed class NodeWriter : ISettingsWriter
        {
            readonly ConfigNode node;

            public NodeWriter (ConfigNode node)
            {
                this.node = node;
            }

            public void Comment (string text)
            {
            }

            public void BlankLine ()
            {
            }

            public void Write (string key, bool value)
            {
                node.AddValue (Key (key), value.ToString ());
            }

            public void Write (string key, uint value)
            {
                node.AddValue (Key (key), value.ToString (CultureInfo.InvariantCulture));
            }

            public void Write (string key, string value)
            {
                node.AddValue (Key (key), Encode (value));
            }

            public void Write (string key, IList<string> values)
            {
                Write (key, string.Join (",", values.ToArray ()));
            }

            public void Write (string key, Tuple<float, float, float, float> value)
            {
                var rect = node.AddNode (Key (key));
                rect.AddValue ("x", value.Item1.ToString (CultureInfo.InvariantCulture));
                rect.AddValue ("y", value.Item2.ToString (CultureInfo.InvariantCulture));
                rect.AddValue ("width", value.Item3.ToString (CultureInfo.InvariantCulture));
                rect.AddValue ("height", value.Item4.ToString (CultureInfo.InvariantCulture));
            }

            public ISettingsWriter AddTable (string key)
            {
                var list = node.GetNode (Key (key)) ?? node.AddNode (Key (key));
                return new NodeWriter (list.AddNode (itemName));
            }

            public void WriteProtocolSetting (string key, uint value)
            {
                WriteProtocolSetting (key, value.ToString (CultureInfo.InvariantCulture));
            }

            public void WriteProtocolSetting (string key, string value)
            {
                var item = (node.GetNode ("settings") ?? node.AddNode ("settings")).AddNode (itemName);
                item.AddValue ("key", key);
                item.AddValue ("value", Encode (value));
            }
        }
    }
}
