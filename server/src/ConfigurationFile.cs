using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KRPC.Server;
using KRPC.Utils;
using Logger = KRPC.Utils.Logger;

namespace KRPC
{
    sealed class ConfigurationFile : IPersistenceLoad, IPersistenceSave
    {
        const string nodeName = "KRPCConfiguration";
        static ConfigurationFile instance;

        public static ConfigurationFile Instance {
            get {
                if (instance == null) {
                    // The protocols give the default settings, so they come before the file
                    Configuration.RegisterProtocols ();
                    instance = new ConfigurationFile ();
                }
                return instance;
            }
        }

        public sealed class KeyValuePair
        {
            [Persistent] public string key = string.Empty;
            [Persistent] public string value = string.Empty;
        }

        public sealed class Server
        {
            [Persistent] string id;
            [Persistent] string name;
            [Persistent] string protocol;
            [Persistent] List<KeyValuePair> settings;

            // A field missing from the file keeps the default TCP/IP server's value. The
            // settings start empty, as loading an empty settings node keeps the list as it is.
            // A missing setting takes its default when the server is created.
            public Server ()
            {
                BeforeSave (new Configuration.Server (new KRPC.Server.TCP.Protocol ()));
                settings = new List<KeyValuePair> ();
            }

            public void BeforeSave (Configuration.Server server)
            {
                id = server.Id.ToString ();
                name = server.Name;
                protocol = server.Protocol;
                settings = server.Settings.Select(x => new KeyValuePair { key = x.Key, value = Encode (x.Value)}).ToList();
            }

            public void AfterLoad (Configuration.Server server)
            {
                server.Id = new Guid (id);
                server.Name = name;
                // A protocol no game or mod registered keeps its entry, which the server
                // window shows as unavailable
                server.Protocol = protocol;
                server.Settings = settings.ToDictionary(x => x.key, x => Decode (x.value));
            }

            // The settings file reads "//" as the start of a comment, which would cut an origin
            // such as http://localhost:8080 short, so it is written as %2F%2F. A % is written as
            // %25, so that a value holding %2F%2F reads back as written
            static string Encode (string value)
            {
                return value.Replace ("%", "%25").Replace ("//", "%2F%2F");
            }

            static string Decode (string value)
            {
                return value.Replace ("%2F%2F", "//").Replace ("%25", "%");
            }
        }

        public Configuration Configuration { get; private set; }

        /// <summary>
        /// The digest of the service problems the player chose not to be shown again, or an
        /// empty string.
        /// </summary>
        public string HiddenServiceProblems {
            get { return hiddenServiceProblems ?? string.Empty; }
            set { hiddenServiceProblems = value; }
        }

        [Persistent] readonly List<Server> servers = new List<Server> ();
        [Persistent] bool mainWindowVisible;
        [Persistent] RectStorage mainWindowPosition = new RectStorage ();
        [Persistent] bool infoWindowVisible;
        [Persistent] RectStorage infoWindowPosition = new RectStorage ();
        [Persistent] string expandedServers = string.Empty;
        [Persistent] string hiddenServiceProblems = string.Empty;
        [Persistent] bool autoStartServers;
        [Persistent] bool autoAcceptConnections;
        [Persistent] bool confirmRemoveClient;
        [Persistent] bool pauseServerWithGame;
        [Persistent] string logLevel = Logger.Severity.Info.ToString ();
        [Persistent] bool verboseErrors;
        [Persistent] bool adaptiveRateControl;
        [Persistent] uint targetFrameRate;
        [Persistent] uint maxTimePerFrame;
        [Persistent] uint maxCallWait;
        [Persistent] uint tickHoldTimeout;

        readonly SettingsFile file;

        ConfigurationFile ()
        {
            // The file is relative to the directory of this assembly
            var assembly = System.Reflection.Assembly.GetExecutingAssembly ().Location;
            file = new SettingsFile (Path.GetDirectoryName (assembly).Replace ('\\', '/') + "/PluginData/settings.cfg");
            Configuration = Configuration.Instance;
            LoadAndSave (file.Read (SettingsFile.StartupAttempts));
        }

        /// <summary>
        /// The settings file, which holds the errors the server window shows.
        /// </summary>
        public SettingsFile SettingsFile {
            get { return file; }
        }

        /// <summary>
        /// Read the file again, in one attempt, after a read that kept it. A file that is read
        /// has its settings loaded as at startup.
        /// </summary>
        public void Retry ()
        {
            LoadAndSave (file.Retry ());
        }

        /// <summary>
        /// Copy a file that cannot be read to a .bak file, when it can, then save the defaults
        /// and the default servers.
        /// </summary>
        public void UseDefaults ()
        {
            file.UseDefaults ();
            AddDefaultServers ();
            Save ();
        }

        // Load the settings, then save them. Without settings, as in a new install, start with
        // the default servers. A file that cannot be read gives no servers, until the player
        // answers in the server window
        void LoadAndSave (string text)
        {
            // Start each setting at its default, so a setting missing from the file, or with a
            // value that does not parse, keeps it
            BeforeSave ();
            if (!Load (text) && file.ReadError == null)
                AddDefaultServers ();
            Save ();
        }

        void AddDefaultServers ()
        {
            foreach (var server in Configuration.DefaultServers ())
                Configuration.Servers.Add (server);
        }

        /// <summary>
        /// Load settings from the text of the file, or null for none. Returns whether the file
        /// held settings. A blank file gives the defaults, and is not backed up.
        /// </summary>
        bool Load (string text)
        {
            if (text == null)
                return false;
            ConfigNode node = ConfigNode.Parse (text);
            if (node == null || !node.HasNode (nodeName)) {
                if (text.Trim ().Length > 0)
                    file.BackUp ();
                return false;
            }
            ConfigNode.LoadObjectFromConfig (this, node.GetNode (nodeName));
            return true;
        }

        /// <summary>
        /// Save the settings to the file, unless the load kept it.
        /// </summary>
        public void Save ()
        {
            file.Save (path => {
                var clsNode = new ConfigNode (nodeName);
                clsNode.AddNode (ConfigNode.CreateConfigFromObject (this, new ConfigNode (nodeName)));
                clsNode.Save (path);
            });
        }

        void IPersistenceSave.PersistenceSave ()
        {
            BeforeSave ();
        }

        void IPersistenceLoad.PersistenceLoad ()
        {
            AfterLoad ();
        }

        // Copy the settings into the persistent fields
        void BeforeSave ()
        {
            Logger.WriteLine ("Saving configuration", Logger.Severity.Debug);
            servers.Clear ();
            foreach (var server in Configuration.Servers) {
                var newServer = new Server ();
                newServer.BeforeSave (server);
                servers.Add (newServer);
            }
            mainWindowVisible = Configuration.MainWindowVisible;
            mainWindowPosition = RectStorage.FromTuple (Configuration.MainWindowPosition);
            infoWindowVisible = Configuration.InfoWindowVisible;
            infoWindowPosition = RectStorage.FromTuple (Configuration.InfoWindowPosition);
            expandedServers = string.Join (",", Configuration.ExpandedServers.Select (x => x.ToString ()).ToArray ());
            autoStartServers = Configuration.AutoStartServers;
            autoAcceptConnections = Configuration.AutoAcceptConnections;
            confirmRemoveClient = Configuration.ConfirmRemoveClient;
            pauseServerWithGame = Configuration.PauseServerWithGame;
            logLevel = Logger.Level.ToString ();
            verboseErrors = Configuration.VerboseErrors;
            adaptiveRateControl = Configuration.AdaptiveRateControl;
            targetFrameRate = Configuration.TargetFrameRate;
            maxTimePerFrame = Configuration.MaxTimePerFrame;
            maxCallWait = Configuration.MaxCallWait;
            tickHoldTimeout = Configuration.TickHoldTimeout;
        }

        // Copy the persistent fields into the settings
        void AfterLoad ()
        {
            Configuration.Servers.Clear ();
            foreach (var server in servers) {
                var newServer = new Configuration.Server ();
                server.AfterLoad (newServer);
                Configuration.Servers.Add (newServer);
            }
            Configuration.MainWindowVisible = mainWindowVisible;
            Configuration.MainWindowPosition = mainWindowPosition.AsTuple ();
            Configuration.InfoWindowVisible = infoWindowVisible;
            Configuration.InfoWindowPosition = infoWindowPosition.AsTuple ();
            Configuration.SetExpandedServers ((expandedServers ?? string.Empty).Split (','));
            Configuration.AutoStartServers = autoStartServers;
            Configuration.AutoAcceptConnections = autoAcceptConnections;
            Configuration.ConfirmRemoveClient = confirmRemoveClient;
            Configuration.PauseServerWithGame = pauseServerWithGame;
            // Enum.Parse also takes a number, so look the name up
            if (Array.IndexOf (Enum.GetNames (typeof (Logger.Severity)), logLevel) >= 0) {
                Logger.Level = (Logger.Severity)Enum.Parse (typeof (Logger.Severity), logLevel);
            } else {
                Logger.Level = Logger.Severity.Info;
                Logger.WriteLine (
                    "Error parsing log level from configuration file. Got '" + logLevel + "'. " +
                    "Defaulting to " + Logger.Severity.Info, Logger.Severity.Warning);
            }
            Configuration.VerboseErrors = verboseErrors;
            Configuration.AdaptiveRateControl = adaptiveRateControl;
            Configuration.TargetFrameRate = Math.Max (
                KRPC.Configuration.TargetFrameRateMin, Math.Min (KRPC.Configuration.TargetFrameRateMax, targetFrameRate));
            Configuration.MaxTimePerFrame = Math.Max (
                KRPC.Configuration.MaxTimePerFrameMin, Math.Min (KRPC.Configuration.MaxTimePerFrameMax, maxTimePerFrame));
            Configuration.MaxCallWait = maxCallWait;
            Configuration.TickHoldTimeout = tickHoldTimeout;
            Logger.WriteLine ("Loaded configuration", Logger.Severity.Debug);
        }
    }
}
