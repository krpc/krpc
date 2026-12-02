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
        static bool protocolsRegistered;

        public static ConfigurationFile Instance {
            get {
                if (instance == null) {
                    // The protocols give the default settings, so they come before the file.
                    // Registration ends once, though the load may fail and run again
                    if (!protocolsRegistered) {
                        Configuration.RegisterBuiltInProtocols ();
                        Configuration.CompleteProtocolRegistration ();
                        protocolsRegistered = true;
                    }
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
            // such as http://localhost:8080 short, so it is written as %2F%2F
            static string Encode (string value)
            {
                return value.Replace ("//", "%2F%2F");
            }

            static string Decode (string value)
            {
                return value.Replace ("%2F", "/");
            }
        }

        public Configuration Configuration { get; private set; }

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

        readonly string path;
        // Whether the file could not be read when the settings loaded, so saving would replace
        // the player's settings with the defaults
        bool keepFile;

        ConfigurationFile ()
        {
            // The file is relative to the directory of this assembly
            var assembly = System.Reflection.Assembly.GetExecutingAssembly ().Location;
            path = Path.GetDirectoryName (assembly).Replace ('\\', '/') + "/PluginData/settings.cfg";
            Configuration = Configuration.Instance;
            // Start each setting at its default, so a setting missing from the file, or with a
            // value that does not parse, keeps it
            BeforeSave ();
            // Without settings, as in a new install, start with the default servers
            if (!Load ()) {
                foreach (var server in Configuration.DefaultServers ())
                    Configuration.Servers.Add (server);
            }
            Save ();
        }

        /// <summary>
        /// Load the settings again while the file is kept. Does nothing before the first load.
        /// </summary>
        public static void RetryKeptFile ()
        {
            if (instance != null && instance.keepFile)
                instance.Load ();
        }

        /// <summary>
        /// Load settings from the file. Returns whether the file held settings.
        /// A file that does not parse is copied to a .bak file, as the next save replaces it. A
        /// file that cannot be read, such as while another program holds it open, is kept, and
        /// the settings are not saved until a load reads it.
        /// </summary>
        bool Load ()
        {
            keepFile = false;
            if (!File.Exists (path))
                return false;
            string text;
            try {
                text = File.ReadAllText (path);
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                Logger.WriteLine ("Failed to read settings from " + path + ", using the defaults and keeping the file: " + e.Message, Logger.Severity.Warning);
                keepFile = true;
                return false;
            }
            ConfigNode node = ConfigNode.Parse (text);
            if (node == null || !node.HasNode (nodeName)) {
                if (text.Trim ().Length > 0) {
                    try {
                        File.Copy (path, path + ".bak", true);
                        Logger.WriteLine ("Failed to parse settings from " + path + ", copied it to " + path + ".bak and replacing it with the defaults", Logger.Severity.Warning);
                    } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                        Logger.WriteLine ("Failed to parse settings from " + path + ", using the defaults and keeping the file, as it could not be copied: " + e.Message, Logger.Severity.Warning);
                        keepFile = true;
                    }
                }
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
            if (keepFile)
                return;
            var clsNode = new ConfigNode (nodeName);
            clsNode.AddNode (ConfigNode.CreateConfigFromObject (this, new ConfigNode (nodeName)));
            try {
                Directory.CreateDirectory (Path.GetDirectoryName (path));
                clsNode.Save (path);
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                Logger.WriteLine ("Failed to save settings to " + path + ": " + e.Message, Logger.Severity.Warning);
            }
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
            hiddenServiceProblems = Configuration.HiddenServiceProblems;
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
            Configuration.ExpandedServers.Clear ();
            // Ignore an identifier that does not parse, or names no server
            foreach (var id in (expandedServers ?? string.Empty).Split (',')) {
                Guid guid;
                if (Guid.TryParse (id.Trim (), out guid) && Configuration.Servers.Any (x => x.Id == guid))
                    Configuration.ExpandedServers.Add (guid);
            }
            Configuration.HiddenServiceProblems = hiddenServiceProblems ?? string.Empty;
            Configuration.AutoStartServers = autoStartServers;
            Configuration.AutoAcceptConnections = autoAcceptConnections;
            Configuration.ConfirmRemoveClient = confirmRemoveClient;
            Configuration.PauseServerWithGame = pauseServerWithGame;
            try {
                Logger.Level = (Logger.Severity)Enum.Parse (typeof(Logger.Severity), logLevel);
            } catch (ArgumentException) {
                Console.WriteLine (
                    "[kRPC] Error parsing log level from configuration file. Got '" + logLevel + "'. " +
                    "Defaulting to " + Logger.Severity.Info);
                Logger.Level = Logger.Severity.Info;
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
