using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using KRPC.Server;
using KRPC.Utils;

namespace KRPC
{
    /// <summary>
    /// kRPC configuration options
    /// </summary>
    public sealed class Configuration
    {
        /// <summary>
        /// The default settings.
        /// </summary>
        public Configuration ()
        {
            MainWindowVisible = true;
            MainWindowPosition = new Tuple<float,float,float,float> (0, 0, 0, 0);
            InfoWindowVisible = false;
            InfoWindowPosition = new Tuple<float,float,float,float> (0, 0, 0, 0);
            SettingsWindowVisible = false;
            SettingsWindowPosition = new Tuple<float,float,float,float> (0, 0, 0, 0);
            ExpandedServers = new HashSet<Guid> ();
            HiddenProblems = string.Empty;
            AutoStartServers = true;
            AutoAcceptConnections = true;
            ConfirmRemoveClient = true;
            PauseServerWithGame = false;
            VerboseErrors = true;
            AdaptiveRateControl = true;
            TargetFrameRate = 60;
            MaxTimePerFrame = 10000;
            MaxCallWait = 5000;
            TickHoldTimeout = 1000000;
        }

        static readonly List<ProtocolDescriptor> protocols = new List<ProtocolDescriptor> ();
        static readonly IList<ProtocolDescriptor> readOnlyProtocols = protocols.AsReadOnly ();
        static readonly List<string> protocolNames = new List<string> ();
        static readonly IList<string> readOnlyProtocolNames = protocolNames.AsReadOnly ();
        static bool protocolsComplete;

        /// <summary>
        /// Add a protocol the game's servers can use, or replace the protocol with its id.
        /// A protocol is registered before the settings load, as it gives the default settings
        /// of its servers. Throws an exception after <see cref="RegisterProtocols"/>.
        /// </summary>
        public static void RegisterProtocol (ProtocolDescriptor protocol)
        {
            if (protocolsComplete)
                throw new InvalidOperationException (
                    "The protocol " + protocol.Id + " was registered after the settings loaded. " +
                    "Mark the protocol with KRPCProtocol, so the game registers it in time");
            var index = protocols.FindIndex (x => x.Id == protocol.Id);
            if (index >= 0) {
                protocols [index] = protocol;
                protocolNames [index] = protocol.DisplayName;
            } else {
                protocols.Add (protocol);
                protocolNames.Add (protocol.DisplayName);
            }
        }

        static void RegisterBuiltInProtocols ()
        {
            RegisterProtocol (new KRPC.Server.TCP.Protocol ());
            RegisterProtocol (new KRPC.Server.WebSockets.Protocol ());
            RegisterProtocol (new KRPC.Server.SerialIO.Protocol ());
            RegisterProtocol (new KRPC.Server.LocalSocket.Protocol ());
            RegisterProtocol (new KRPC.Server.HTTP.Protocol ());
        }

        /// <summary>
        /// Register the protocols built into kRPC, then those that mods mark with
        /// <see cref="KRPCProtocolAttribute"/>, and end registration. <see cref="GameMod.Start"/>
        /// calls it just before it loads the settings. A protocol that cannot be created is left out, and
        /// the problem is logged. Does nothing once registration has ended.
        /// </summary>
        internal static void RegisterProtocols ()
        {
            if (protocolsComplete)
                return;
            RegisterBuiltInProtocols ();
            foreach (var type in Reflection.GetTypesWith<KRPCProtocolAttribute> ()) {
                if (!typeof (ProtocolDescriptor).IsAssignableFrom (type) || type.IsAbstract || type.GetConstructor (Type.EmptyTypes) == null) {
                    Logger.WriteLine ("The protocol " + type + " is not a ProtocolDescriptor with a public parameterless constructor", Logger.Severity.Error);
                    continue;
                }
                try {
                    var protocol = (ProtocolDescriptor)Activator.CreateInstance (type);
                    if (GetProtocol (protocol.Id) != null)
                        Logger.WriteLine ("The protocol " + type + " replaces the protocol " + protocol.Id, Logger.Severity.Warning);
                    RegisterProtocol (protocol);
                } catch (Exception e) {
                    var error = e is System.Reflection.TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                    Logger.WriteLine ("Failed to create the protocol " + type + ": " + error, Logger.Severity.Error);
                }
            }
            protocolsComplete = true;
        }

        /// <summary>
        /// Return the registry to the built-in protocols, open for registration, for the tests.
        /// </summary>
        internal static void ResetProtocols ()
        {
            protocols.Clear ();
            protocolNames.Clear ();
            protocolsComplete = false;
            RegisterBuiltInProtocols ();
        }

        /// <summary>
        /// The registered protocols, in the order they were registered.
        /// </summary>
        public static IList<ProtocolDescriptor> Protocols {
            get { return readOnlyProtocols; }
        }

        /// <summary>
        /// The registered protocol with the given id, or null if there is none.
        /// </summary>
        public static ProtocolDescriptor GetProtocol (string id)
        {
            foreach (var protocol in protocols)
                if (protocol.Id == id)
                    return protocol;
            return null;
        }

        /// <summary>
        /// The display names of the registered protocols, in the order of
        /// <see cref="Protocols"/>.
        /// </summary>
        public static IList<string> ProtocolNames {
            get { return readOnlyProtocolNames; }
        }

        /// <summary>
        /// Per-server configuration options
        /// </summary>
        public sealed class Server
        {
            /// <summary>
            /// Identifier of the server
            /// </summary>
            public Guid Id { get; set; }

            /// <summary>
            /// Name of the server
            /// </summary>
            public string Name { get; set; }

            /// <summary>
            /// The id of the protocol the server uses
            /// </summary>
            public string Protocol { get; set; }

            /// <summary>
            /// Additional configuration settings, specific to the protocol.
            /// </summary>
            public IDictionary<string, string> Settings { get; set; }

            /// <summary>
            /// The keys of the settings the settings file holds as numbers, so a server whose
            /// protocol is not available is saved as it was read.
            /// </summary>
            internal ISet<string> NumberSettings { get; private set; }

            /// <summary>
            /// Construct a server with a new id and no protocol or settings
            /// </summary>
            public Server ()
            {
                Id = Guid.NewGuid ();
                Settings = new Dictionary<string, string> ();
                NumberSettings = new HashSet<string> ();
            }

            /// <summary>
            /// Construct a server of the protocol, with its default name and settings
            /// </summary>
            public Server (ProtocolDescriptor protocol) : this ()
            {
                Name = protocol.Name;
                Protocol = protocol.Id;
                Settings = protocol.Defaults ();
            }

            /// <summary>
            /// The server's protocol, or null if no game or mod registered it.
            /// </summary>
            public ProtocolDescriptor Descriptor {
                get { return GetProtocol (Protocol); }
            }

            /// <summary>
            /// The protocol's display name, or its id when the protocol is not available.
            /// </summary>
            public string ProtocolText {
                get {
                    var descriptor = Descriptor;
                    return descriptor == null ? Protocol : descriptor.DisplayName;
                }
            }

            /// <summary>
            /// The error a server window shows for a server with no running server: its
            /// protocol is not available, or creating it failed.
            /// </summary>
            public string UnavailableText {
                get { return Descriptor == null ? "Protocol not available" : "Failed to create the server, see the log"; }
            }

            /// <summary>
            /// Create a server instance from this configuration. Throws an exception if its
            /// protocol is not registered.
            /// </summary>
            public KRPC.Server.Server Create ()
            {
                var descriptor = Descriptor;
                if (descriptor == null)
                    throw new InvalidOperationException ("The protocol " + Protocol + " is not available");
                descriptor.LogInvalidAllowedOrigins (Name, Settings);
                return new KRPC.Server.Server (Id, Protocol, Name, descriptor.Create (Settings));
            }
        }

        /// <summary>
        /// The servers of a new configuration: a TCP/IP server, a WebSockets server and an HTTP
        /// server, each on the loopback address and its protocol's default port. A protocol that
        /// is not registered is left out.
        /// </summary>
        public static IList<Server> DefaultServers ()
        {
            return new [] {
                KRPC.Server.TCP.Protocol.ProtocolId, KRPC.Server.WebSockets.Protocol.ProtocolId,
                KRPC.Server.HTTP.Protocol.ProtocolId
            }
                .Select (GetProtocol).Where (x => x != null).Select (x => new Server (x)).ToList ();
        }

        private readonly List<Server> servers = new List<Server> ();

        /// <summary>
        /// Create the servers whose protocols are registered. A server whose protocol is not
        /// registered, or that fails to create, is logged and left out.
        /// </summary>
        public IList<KRPC.Server.Server> CreateServers ()
        {
            var result = new List<KRPC.Server.Server> ();
            foreach (var server in servers) {
                if (server.Descriptor == null) {
                    Logger.WriteLine ("Server '" + server.Name + "' uses the protocol " + server.Protocol + ", which is not available", Logger.Severity.Warning);
                    continue;
                }
                try {
                    result.Add (server.Create ());
                } catch (Exception e) {
                    Logger.WriteLine ("Failed to create server '" + server.Name + "': " + e, Logger.Severity.Error);
                }
            }
            return result;
        }

        /// <summary>
        /// Configuration for all of the servers
        /// </summary>
        public IList<Server> Servers {
            get { return servers; }
        }

        /// <summary>
        /// Default settings for a new server of the protocol, named by <see cref="NewServerName"/>
        /// </summary>
        public Server NewServer (ProtocolDescriptor protocol)
        {
            return new Server (protocol) { Name = NewServerName () };
        }

        /// <summary>
        /// The name of a new server, "Server", numbered when a server already has that name
        /// </summary>
        public string NewServerName ()
        {
            var name = "Server";
            for (var i = 2; servers.Exists (x => x.Name == name); i++)
                name = "Server " + i.ToString (CultureInfo.InvariantCulture);
            return name;
        }

        /// <summary>
        /// Get the server configuration with the given identifier
        /// </summary>
        public Server GetServer (Guid id)
        {
            return servers [IndexOf (id)];
        }

        /// <summary>
        /// Replace the server configuration with the given identifier
        /// </summary>
        public void ReplaceServer (Server newServer)
        {
            servers [IndexOf (newServer.Id)] = newServer;
        }

        /// <summary>
        /// Remove the server configuration with the given identifier
        /// </summary>
        public void RemoveServer (Guid id)
        {
            servers.RemoveAt (IndexOf (id));
            ExpandedServers.Remove (id);
        }

        int IndexOf (Guid id)
        {
            for (var i = 0; i < servers.Count; i++)
                if (servers [i].Id == id)
                    return i;
            throw new KeyNotFoundException ();
        }

        /// <summary>
        /// Whether the main server window should be shown
        /// </summary>
        public bool MainWindowVisible { get; set; }

        /// <summary>
        /// Screen position of the main server window
        /// </summary>
        public Tuple<float,float,float,float> MainWindowPosition { get; set; }

        /// <summary>
        /// Whether the info window should be shown
        /// </summary>
        public bool InfoWindowVisible { get; set; }

        /// <summary>
        /// Screen position of the info window
        /// </summary>
        public Tuple<float,float,float,float> InfoWindowPosition { get; set; }

        /// <summary>
        /// Whether the settings window should be shown
        /// </summary>
        public bool SettingsWindowVisible { get; set; }

        /// <summary>
        /// Screen position of the settings window
        /// </summary>
        public Tuple<float,float,float,float> SettingsWindowPosition { get; set; }

        /// <summary>
        /// The digest of the problems the player chose not to be shown again, or an empty
        /// string
        /// </summary>
        public string HiddenProblems { get; set; }

        /// <summary>
        /// The identifiers of the servers expanded in the main server window
        /// </summary>
        public ISet<Guid> ExpandedServers { get; private set; }

        /// <summary>
        /// Set the expanded servers from their identifiers in a settings file. An identifier
        /// that does not parse, or names no server, is left out.
        /// </summary>
        public void SetExpandedServers (IEnumerable<string> ids)
        {
            ExpandedServers.Clear ();
            foreach (var id in ids) {
                Guid guid;
                if (Guid.TryParse (id.Trim (), out guid) && servers.Exists (x => x.Id == guid))
                    ExpandedServers.Add (guid);
            }
        }

        /// <summary>
        /// Whether servers should be started when the game loads
        /// </summary>
        public bool AutoStartServers { get; set; }

        /// <summary>
        /// Whether new client connections should be allowed without user confirmation
        /// </summary>
        public bool AutoAcceptConnections { get; set; }

        /// <summary>
        /// Whether to confirm with the user before removing client connections
        /// </summary>
        public bool ConfirmRemoveClient { get; set; }

        /// <summary>
        /// Whether the server update loop should be paused along with the game
        /// </summary>
        public bool PauseServerWithGame { get; set; }

        /// <summary>
        /// Whether to write verbose error messages to the log
        /// </summary>
        public bool VerboseErrors { get; set; }

        /// <summary>
        /// Whether the server adapts its time per frame to hold the frame rate at
        /// <see cref="TargetFrameRate"/>
        /// </summary>
        public bool AdaptiveRateControl { get; set; }

        /// <summary>
        /// The lowest frame rate, in frames per second, the server's work pushes the game to,
        /// with adaptive rate control. From <see cref="TargetFrameRateMin"/> to
        /// <see cref="TargetFrameRateMax"/>
        /// </summary>
        public uint TargetFrameRate { get; set; }

        /// <summary>
        /// The lowest <see cref="TargetFrameRate"/>
        /// </summary>
        public const uint TargetFrameRateMin = 1;

        /// <summary>
        /// The highest <see cref="TargetFrameRate"/>
        /// </summary>
        public const uint TargetFrameRateMax = 1000;

        /// <summary>
        /// A preset of the settings that trade calls a second against the frame rate:
        /// adaptive rate control, the target frame rate, the max time per frame and the max
        /// call wait
        /// </summary>
        public sealed class Preset
        {
            internal Preset (string name, bool adaptiveRateControl, uint targetFrameRate,
                             uint maxTimePerFrame, uint maxCallWait)
            {
                Name = name;
                AdaptiveRateControl = adaptiveRateControl;
                TargetFrameRate = targetFrameRate;
                MaxTimePerFrame = maxTimePerFrame;
                MaxCallWait = maxCallWait;
            }

            /// <summary>
            /// The name of the preset
            /// </summary>
            public string Name { get; private set; }

            /// <summary>
            /// Whether adaptive rate control is on
            /// </summary>
            public bool AdaptiveRateControl { get; private set; }

            /// <summary>
            /// The target frame rate, in frames per second, which applies only with adaptive
            /// rate control
            /// </summary>
            public uint TargetFrameRate { get; private set; }

            /// <summary>
            /// The max time per frame, in microseconds
            /// </summary>
            public uint MaxTimePerFrame { get; private set; }

            /// <summary>
            /// The max call wait, in microseconds
            /// </summary>
            public uint MaxCallWait { get; private set; }

            /// <summary>
            /// Set the configuration's settings to the preset's. Without adaptive rate
            /// control, the target frame rate is left as it is
            /// </summary>
            public void Apply (Configuration config)
            {
                config.AdaptiveRateControl = AdaptiveRateControl;
                if (AdaptiveRateControl)
                    config.TargetFrameRate = TargetFrameRate;
                config.MaxTimePerFrame = MaxTimePerFrame;
                config.MaxCallWait = MaxCallWait;
            }

            /// <summary>
            /// Whether the configuration's settings are the preset's
            /// </summary>
            public bool Matches (Configuration config)
            {
                return config.AdaptiveRateControl == AdaptiveRateControl &&
                    (!AdaptiveRateControl || config.TargetFrameRate == TargetFrameRate) &&
                    config.MaxTimePerFrame == MaxTimePerFrame &&
                    config.MaxCallWait == MaxCallWait;
            }
        }

        /// <summary>
        /// The presets, from the one that favors the frame rate to the one that favors calls
        /// </summary>
        public static readonly IList<Preset> Presets = new System.Collections.ObjectModel.ReadOnlyCollection<Preset> (
            new [] {
                new Preset ("Balanced", true, 60, 10000, 5000),
                new Preset ("Calls first", false, 60, 20000, 20000),
                new Preset ("Game first", false, 60, 1000, 1000)
            });

        /// <summary>
        /// The preset the settings match, or null if they match none
        /// </summary>
        public Preset CurrentPreset {
            get {
                // Read each frame by the server window, so a loop by index
                for (var i = 0; i < Presets.Count; i++) {
                    if (Presets [i].Matches (this))
                        return Presets [i];
                }
                return null;
            }
        }

        /// <summary>
        /// The most time, in microseconds, the server spends per frame. The budget without
        /// adaptive rate control, and its ceiling with it. From <see cref="MaxTimePerFrameMin"/>
        /// to <see cref="MaxTimePerFrameMax"/>
        /// </summary>
        public uint MaxTimePerFrame { get; set; }

        /// <summary>
        /// The smallest <see cref="MaxTimePerFrame"/>, 100 microseconds
        /// </summary>
        public const uint MaxTimePerFrameMin = 100;

        /// <summary>
        /// The largest <see cref="MaxTimePerFrame"/>, one second
        /// </summary>
        public const uint MaxTimePerFrameMax = 1000000;

        /// <summary>
        /// The most frame time, in microseconds, the server spends waiting to gain a client's
        /// call this tick, and the longest it waits for one. Zero never waits
        /// </summary>
        public uint MaxCallWait { get; set; }

        /// <summary>
        /// How long a client may hold the game on one physics tick, in microseconds, before the
        /// server ends the hold
        /// </summary>
        public uint TickHoldTimeout { get; set; }

        /// <summary>
        /// Append the settings every server shares, each as <c>, key = value</c>, to a log line.
        /// The keys are those of KSP's settings file.
        /// </summary>
        internal void AppendSettings (StringBuilder text)
        {
            text.Append (", debugLogging = ").Append (DebugLogging);
            text.Append (", autoStartServers = ").Append (AutoStartServers);
            text.Append (", autoAcceptConnections = ").Append (AutoAcceptConnections);
            text.Append (", pauseServerWithGame = ").Append (PauseServerWithGame);
            text.Append (", verboseErrors = ").Append (VerboseErrors);
            text.Append (", adaptiveRateControl = ").Append (AdaptiveRateControl);
            text.Append (", targetFrameRate = ").Append (TargetFrameRate.ToString (CultureInfo.InvariantCulture));
            text.Append (", maxTimePerFrame = ").Append (MaxTimePerFrame.ToString (CultureInfo.InvariantCulture));
            text.Append (", maxCallWait = ").Append (MaxCallWait.ToString (CultureInfo.InvariantCulture));
            text.Append (", tickHoldTimeout = ").Append (TickHoldTimeout.ToString (CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Whether debug logging is enabled
        /// </summary>
        public bool DebugLogging {
            get { return Logger.Level == Logger.Severity.Debug; }
            set { Logger.Level = value ? Logger.Severity.Debug : Logger.Severity.Info; }
        }
    }
}
