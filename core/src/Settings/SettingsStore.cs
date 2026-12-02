using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KRPC.Server;
using KRPC.Utils;

namespace KRPC.Settings
{
    /// <summary>
    /// The server settings, kept in a settings file in the game's format. Loads them into a
    /// <see cref="Configuration"/>, and saves them from it.
    /// </summary>
    /// <remarks>
    /// A missing or blank file, or one that does not parse, gives the defaults and the default
    /// servers. A setting that is not valid takes its default, and a server entry with no
    /// protocol is left out, each with a warning. A file that cannot be read is tried again,
    /// one second apart, then gives no servers until the player retries or uses the defaults.
    /// </remarks>
    public sealed class SettingsStore
    {
        readonly ISettingsFormat format;

        /// <summary>
        /// A store of the settings in the file at the path, in the given format.
        /// </summary>
        public SettingsStore (string path, ISettingsFormat format)
        {
            SettingsFile = new SettingsFile (path);
            this.format = format;
            Configuration = new Configuration ();
        }

        /// <summary>
        /// A store of settings with no file, such as for a server outside a game. Loading and
        /// saving do nothing.
        /// </summary>
        public SettingsStore (Configuration configuration)
        {
            Configuration = configuration;
        }

        /// <summary>
        /// The settings file, which holds the errors the server window shows, or null for a
        /// store with no file.
        /// </summary>
        public SettingsFile SettingsFile { get; private set; }

        /// <summary>
        /// Why the file could not be read, or null.
        /// </summary>
        public string ReadError {
            get { return SettingsFile == null ? null : SettingsFile.ReadError; }
        }

        /// <summary>
        /// The settings.
        /// </summary>
        public Configuration Configuration { get; private set; }

        /// <summary>
        /// Load the settings as the game starts, then save them.
        /// </summary>
        public void Load ()
        {
            if (SettingsFile == null)
                return;
            Load (Parse (SettingsFile.Read (SettingsFile.StartupAttempts)));
        }

        /// <summary>
        /// Read the file again, in one attempt, after a read that kept it. A file that is read
        /// has its settings loaded as at startup.
        /// </summary>
        public void Retry ()
        {
            if (SettingsFile == null)
                return;
            Load (Parse (SettingsFile.Retry ()));
        }

        /// <summary>
        /// Copy a file that cannot be read to a .bak file, when it can, then save the defaults
        /// and the default servers.
        /// </summary>
        public void UseDefaults ()
        {
            if (SettingsFile == null)
                return;
            SettingsFile.UseDefaults ();
            Load (null);
        }

        /// <summary>
        /// Save the settings to the file, unless the load kept it.
        /// </summary>
        public void Save ()
        {
            if (SettingsFile != null)
                SettingsFile.Save (path => format.Save (path, Write));
        }

        void Load (ISettingsReader settings)
        {
            var config = Configuration;
            config.Servers.Clear ();
            config.ExpandedServers.Clear ();
            if (settings != null) {
                LoadSettings (settings);
                // After the servers, as an id that names no server is left out
                config.SetExpandedServers (Get (settings, "expanded_servers", new string [0], settings.GetStrings));
            } else if (SettingsFile.ReadError == null) {
                foreach (var server in Configuration.DefaultServers ())
                    config.Servers.Add (server);
            }
            Save ();
        }

        // The settings in the file's text, or null for the defaults
        ISettingsReader Parse (string text)
        {
            if (text == null) {
                if (!SettingsFile.Kept)
                    Logger.WriteLine ("No settings file at " + SettingsFile.Path + ", creating one with the defaults");
                return null;
            }
            if (text.Trim ().Length == 0)
                return null;
            try {
                return format.Parse (text);
            } catch (FormatException) {
                SettingsFile.BackUp ();
                return null;
            }
        }

        void LoadSettings (ISettingsReader settings)
        {
            var config = Configuration;
            foreach (var setting in StoredSettings.All)
                setting.Read (settings, config);
            foreach (var table in Get (settings, "servers", new ISettingsReader [0], settings.GetTables)) {
                var server = table == null ? null : LoadServer (table);
                if (server != null)
                    config.Servers.Add (server);
                else
                    Logger.WriteLine ("Ignoring a server in the settings file that is not valid", Logger.Severity.Warning);
            }
            // After the named servers, so a new name is clear of every one of them
            foreach (var server in config.Servers.Where (x => string.IsNullOrEmpty (x.Name)))
                server.Name = config.NewServerName ();
        }

        // The keys of a server's table that are not protocol settings
        static readonly string [] serverKeys = { "id", "name", "protocol" };

        // A server, or null when its protocol is missing. A protocol no game or mod registered
        // keeps its entry, which the server window shows as unavailable. A missing or invalid id
        // takes a new one, and a missing or invalid name is null.
        static Configuration.Server LoadServer (ISettingsReader table)
        {
            var protocol = Get<string> (table, "protocol", null, table.GetString);
            if (protocol == null)
                return null;
            var server = new Configuration.Server ();
            server.Protocol = protocol;
            server.Id = Get (table, "id", server.Id, key => new Guid (table.GetString (key)));
            server.Name = Get<string> (table, "name", null, table.GetString);
            foreach (var setting in table.ProtocolSettings (serverKeys)) {
                // Keyed as Configuration.Server.Create expects
                if (setting.Value != null) {
                    server.Settings [setting.Key] = setting.Value;
                    if (table.IsNumber (setting.Key))
                        server.NumberSettings.Add (setting.Key);
                    else
                        server.NumberSettings.Remove (setting.Key);
                } else
                    Logger.WriteLine ("The setting " + setting.Key + " of server " + (server.Name ?? server.Id.ToString ()) + " in the settings file is not valid, leaving it out", Logger.Severity.Warning);
            }
            return server;
        }

        // The value of a setting, or the default when it is missing or does not convert
        internal static T Get<T> (ISettingsReader settings, string key, T defaultValue, Func<string, T> get)
        {
            if (!settings.Contains (key))
                return defaultValue;
            try {
                return get (key);
            } catch (Exception e) when (e is FormatException || e is OverflowException) {
                Logger.WriteLine ("The setting " + key + " in the settings file is not valid, using the default", Logger.Severity.Warning);
                return defaultValue;
            }
        }

        void Write (ISettingsWriter writer)
        {
            var config = Configuration;
            foreach (var setting in StoredSettings.All) {
                if (setting.StartsGroup)
                    writer.BlankLine ();
                if (setting.Comment != null)
                    writer.Comment (setting.Comment);
                setting.Write (writer, config);
            }
            writer.Comment ("The ids of the servers expanded in the server window");
            writer.Write ("expanded_servers", config.ExpandedServers.Select (x => x.ToString ()).ToList ());
            var protocols = string.Join (", ", Configuration.Protocols.Select (x => x.Id).ToArray ());
            foreach (var server in config.Servers) {
                var table = writer.AddTable ("servers");
                table.Write ("id", server.Id.ToString ());
                table.Write ("name", server.Name);
                table.Comment (protocols);
                table.Write ("protocol", server.Protocol);
                WriteProtocolSettings (table, server);
            }
        }

        // Each setting as its protocol gives its kind, and as the file held it when the protocol
        // is not available
        static void WriteProtocolSettings (ISettingsWriter table, Configuration.Server server)
        {
            var descriptor = server.Descriptor;
            foreach (var setting in server.Settings) {
                var isNumber = descriptor == null ? server.NumberSettings.Contains (setting.Key) :
                    descriptor.Settings.Any (x => x.Key == setting.Key && x.Kind == SettingKind.Integer);
                uint number;
                if (isNumber && uint.TryParse (setting.Value, NumberStyles.None, CultureInfo.InvariantCulture, out number))
                    table.WriteProtocolSetting (setting.Key, number);
                else
                    table.WriteProtocolSetting (setting.Key, setting.Value);
            }
        }
    }
}
