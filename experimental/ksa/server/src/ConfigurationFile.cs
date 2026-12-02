using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using KRPC.Server;
using KRPC.Utils;
using Tomlet;
using Tomlet.Exceptions;
using Tomlet.Models;
using Logger = KRPC.Utils.Logger;

namespace KRPC.KSA
{
    /// <summary>
    /// Server settings, stored in kRPC/settings.toml in the game's user folder, beside the game's
    /// own settings, so they apply to every save and survive updates of the mod. Loads them into
    /// <see cref="Configuration.Instance"/>, and saves them from it.
    /// </summary>
    sealed class ConfigurationFile
    {
        readonly SettingsFile file;

        public ConfigurationFile ()
        {
            file = new SettingsFile (Path.Combine (global::KSA.Constants.DocumentsFolderPath, "kRPC", "settings.toml"));
            // The window starts hidden, and opens from StarMap's Mods menu
            Configuration.MainWindowVisible = false;
        }

        public Configuration Configuration {
            get { return Configuration.Instance; }
        }

        /// <summary>
        /// The settings file, which holds the errors the server window shows.
        /// </summary>
        public SettingsFile SettingsFile {
            get { return file; }
        }

        /// <summary>
        /// The game version the player chose not to be warned about, or null for none.
        /// </summary>
        public string IgnoredGameVersion { get; set; }

        /// <summary>
        /// Load the settings, then save them. A missing or blank file, or one that does not
        /// parse, gives the defaults and the default servers. A setting or server that does not
        /// parse takes its default, or is left out. A file that cannot be read is tried
        /// again, one second apart, then gives no servers, until the player answers in the
        /// server window.
        /// </summary>
        public void Load ()
        {
            Load (Parse (file.Read (SettingsFile.StartupAttempts)));
        }

        /// <summary>
        /// Read the file again, in one attempt, after a read that kept it. A file that is read
        /// has its settings loaded as at startup.
        /// </summary>
        public void Retry ()
        {
            Load (Parse (file.Retry ()));
        }

        /// <summary>
        /// Copy a file that cannot be read to a .bak file, when it can, then save the defaults
        /// and the default servers.
        /// </summary>
        public void UseDefaults ()
        {
            file.UseDefaults ();
            Load (null);
        }

        void Load (TomlDocument document)
        {
            var config = Configuration;
            config.Servers.Clear ();
            config.ExpandedServers.Clear ();
            if (document != null) {
                LoadSettings (document);
                LoadExpandedServers (document);
            } else if (file.ReadError == null) {
                foreach (var server in Configuration.DefaultServers ())
                    config.Servers.Add (server);
            }
            Save ();
        }

        // The settings document of the file's text, or null for the defaults
        TomlDocument Parse (string text)
        {
            if (text == null) {
                if (!file.Kept)
                    Logger.WriteLine ("No settings file at " + file.Path + ", creating one with the defaults");
                return null;
            }
            if (text.Trim ().Length == 0)
                return null;
            try {
                return new TomlParser ().Parse (text);
            } catch (TomlException) {
                file.BackUp ();
                return null;
            }
        }

        void LoadSettings (TomlDocument document)
        {
            var config = Configuration;
            config.AutoStartServers = GetBoolean (document, "auto_start", config.AutoStartServers);
            config.AutoAcceptConnections = GetBoolean (document, "auto_accept_connections", config.AutoAcceptConnections);
            config.ConfirmRemoveClient = GetBoolean (document, "confirm_remove_client", config.ConfirmRemoveClient);
            config.PauseServerWithGame = GetBoolean (document, "pause_server_with_game", config.PauseServerWithGame);
            IgnoredGameVersion = Get (document, "ignored_ksa_version", null, x => ((TomlString)x).Value);
            config.AdaptiveRateControl = GetBoolean (document, "adaptive_rate_control", config.AdaptiveRateControl);
            config.TargetFrameRate = Math.Clamp (GetUInt (document, "target_frame_rate", config.TargetFrameRate),
                Configuration.TargetFrameRateMin, Configuration.TargetFrameRateMax);
            config.MaxTimePerFrame = Math.Clamp (GetUInt (document, "max_time_per_frame", config.MaxTimePerFrame),
                Configuration.MaxTimePerFrameMin, Configuration.MaxTimePerFrameMax);
            config.MaxCallWait = GetUInt (document, "max_call_wait", config.MaxCallWait);
            config.TickHoldTimeout = GetUInt (document, "tick_hold_timeout", config.TickHoldTimeout);
            config.VerboseErrors = GetBoolean (document, "verbose_errors", config.VerboseErrors);
            config.DebugLogging = GetBoolean (document, "debug_logging", config.DebugLogging);
            config.MainWindowVisible = GetBoolean (document, "main_window_visible", config.MainWindowVisible);
            config.InfoWindowVisible = GetBoolean (document, "info_window_visible", config.InfoWindowVisible);
            config.MainWindowPosition = GetRect (document, "main_window_rect", config.MainWindowPosition);
            config.InfoWindowPosition = GetRect (document, "info_window_rect", config.InfoWindowPosition);
            var servers = Get<IEnumerable<TomlValue>> (document, "servers", Array.Empty<TomlValue> (), x => (TomlArray)x);
            foreach (var value in servers) {
                var server = value is TomlTable table ? ParseServer (table) : null;
                if (server != null)
                    config.Servers.Add (server);
                else
                    Logger.WriteLine ("Ignoring a server in the settings file that is not valid", Logger.Severity.Warning);
            }
            // After the named servers, so a new name is clear of every one of them
            foreach (var server in config.Servers.Where (x => x.Name == null))
                server.Name = config.NewServerName ();
        }

        // After the servers, as an id that names no server is left out
        void LoadExpandedServers (TomlDocument document)
        {
            var ids = Get<IEnumerable<TomlValue>> (document, "expanded_servers", Array.Empty<TomlValue> (), x => (TomlArray)x);
            Configuration.SetExpandedServers (ids.OfType<TomlString> ().Select (x => x.Value));
        }

        // The value of a setting, or the default when it is missing or does not convert
        static T Get<T> (TomlTable table, string key, T defaultValue, Func<TomlValue, T> convert)
        {
            if (!table.ContainsKey (key))
                return defaultValue;
            try {
                return convert (table.GetValue (key));
            } catch (Exception e) when (e is InvalidCastException || e is FormatException || e is OverflowException) {
                Logger.WriteLine ("The setting " + key + " in the settings file is not valid, using the default", Logger.Severity.Warning);
                return defaultValue;
            }
        }

        static bool GetBoolean (TomlTable table, string key, bool defaultValue)
        {
            return Get (table, key, defaultValue, x => ((TomlBoolean)x).Value);
        }

        static uint GetUInt (TomlTable table, string key, uint defaultValue)
        {
            return Get (table, key, defaultValue, x => checked ((uint)((TomlLong)x).Value));
        }

        // A window's (x, y, width, height) in pixels
        static Tuple<float, float, float, float> GetRect (TomlTable table, string key, Tuple<float, float, float, float> defaultValue)
        {
            return Get (table, key, defaultValue, x => {
                var values = ((TomlArray)x).Select (y => float.Parse (y.StringValue, CultureInfo.InvariantCulture)).ToArray ();
                if (values.Length != 4)
                    throw new FormatException ();
                return Tuple.Create (values [0], values [1], values [2], values [3]);
            });
        }

        // A server, or null when its protocol is missing. A protocol no game or mod registered
        // keeps its entry, which the server window shows as unavailable. A missing or invalid id
        // takes a new one, and a missing or invalid name is null.
        static Configuration.Server ParseServer (TomlTable table)
        {
            var protocol = Get<string> (table, "protocol", null, x => ((TomlString)x).Value);
            if (protocol == null)
                return null;
            var server = new Configuration.Server ();
            server.Protocol = protocol;
            server.Id = Get (table, "id", server.Id, x => new Guid (((TomlString)x).Value));
            server.Name = Get<string> (table, "name", null, x => ((TomlString)x).Value);
            foreach (var entry in table) {
                if (entry.Key == "id" || entry.Key == "name" || entry.Key == "protocol")
                    continue;
                // Protocol settings, keyed as Configuration.Server.Create expects
                if (entry.Value is TomlString || entry.Value is TomlLong || entry.Value is TomlBoolean)
                    server.Settings [entry.Key] = entry.Value.StringValue;
                else
                    Logger.WriteLine ("The setting " + entry.Key + " of server " + (server.Name ?? server.Id.ToString ()) + " in the settings file is not valid, leaving it out", Logger.Severity.Warning);
            }
            return server;
        }

        public void Save ()
        {
            file.Save (path => File.WriteAllText (path, SettingsText ()));
        }

        string SettingsText ()
        {
            var config = Configuration;
            var toml = new StringBuilder ();
            toml.Append ("# kRPC for KSA server settings, also set from the kRPC window in game.\n\n");
            AppendValue (toml, "auto_start", config.AutoStartServers);
            AppendValue (toml, "auto_accept_connections", config.AutoAcceptConnections);
            AppendValue (toml, "confirm_remove_client", config.ConfirmRemoveClient);
            AppendValue (toml, "pause_server_with_game", config.PauseServerWithGame);
            if (IgnoredGameVersion != null) {
                toml.Append ("# The KSA version with no warning that kRPC was built for another version\n");
                AppendValue (toml, "ignored_ksa_version", IgnoredGameVersion);
            }
            toml.Append ('\n');
            toml.Append ("# Rate control. Times are in microseconds, and the frame rate in frames per second\n");
            AppendValue (toml, "adaptive_rate_control", config.AdaptiveRateControl);
            AppendValue (toml, "target_frame_rate", config.TargetFrameRate);
            AppendValue (toml, "max_time_per_frame", config.MaxTimePerFrame);
            AppendValue (toml, "max_call_wait", config.MaxCallWait);
            AppendValue (toml, "tick_hold_timeout", config.TickHoldTimeout);
            toml.Append ('\n');
            AppendValue (toml, "verbose_errors", config.VerboseErrors);
            AppendValue (toml, "debug_logging", config.DebugLogging);
            AppendValue (toml, "main_window_visible", config.MainWindowVisible);
            AppendValue (toml, "info_window_visible", config.InfoWindowVisible);
            toml.Append ("# Window (x, y, width, height) in pixels, with a zero width for the default\n");
            AppendValue (toml, "main_window_rect", config.MainWindowPosition);
            AppendValue (toml, "info_window_rect", config.InfoWindowPosition);
            toml.Append ("# The ids of the servers expanded in the server window\n");
            AppendValue (toml, "expanded_servers", config.ExpandedServers.Select (x => x.ToString ()));
            foreach (var server in config.Servers) {
                toml.Append ("\n[[servers]]\n");
                AppendValue (toml, "id", server.Id.ToString ());
                AppendValue (toml, "name", server.Name);
                toml.Append ("# " + string.Join (", ", Configuration.Protocols.Select (x => x.Id)) + "\n");
                AppendValue (toml, "protocol", server.Protocol);
                foreach (var setting in server.Settings) {
                    // Ports and the like are numbers, as in the shipped file
                    if (long.TryParse (setting.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
                        AppendValue (toml, setting.Key, number);
                    else
                        AppendValue (toml, setting.Key, setting.Value);
                }
            }
            return toml.ToString ();
        }

        static void AppendValue (StringBuilder toml, string key, bool value)
        {
            toml.Append (key).Append (" = ").Append (value ? "true" : "false").Append ('\n');
        }

        static void AppendValue (StringBuilder toml, string key, Tuple<float, float, float, float> value)
        {
            var values = new [] { value.Item1, value.Item2, value.Item3, value.Item4 };
            toml.Append (key).Append (" = [")
                .Append (string.Join (", ", values.Select (x => ((long)x).ToString (CultureInfo.InvariantCulture))))
                .Append ("]\n");
        }

        static void AppendValue (StringBuilder toml, string key, long value)
        {
            toml.Append (key).Append (" = ").Append (value.ToString (CultureInfo.InvariantCulture)).Append ('\n');
        }

        static void AppendValue (StringBuilder toml, string key, IEnumerable<string> values)
        {
            toml.Append (key).Append (" = [");
            var first = true;
            foreach (var value in values) {
                if (!first)
                    toml.Append (", ");
                AppendString (toml, value);
                first = false;
            }
            toml.Append ("]\n");
        }

        static void AppendValue (StringBuilder toml, string key, string value)
        {
            toml.Append (key).Append (" = ");
            AppendString (toml, value);
            toml.Append ('\n');
        }

        static void AppendString (StringBuilder toml, string value)
        {
            toml.Append ('"');
            foreach (var c in value) {
                if (c == '"' || c == '\\')
                    toml.Append ('\\').Append (c);
                else if (c < ' ')
                    toml.Append ("\\u").Append (((int)c).ToString ("X4", CultureInfo.InvariantCulture));
                else
                    toml.Append (c);
            }
            toml.Append ('"');
        }
    }
}
