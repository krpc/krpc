using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using KRPC.Scheduling;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Utils;

namespace KRPC
{
    /// <summary>
    /// The kRPC core, which executes the calls the servers receive and updates the streams.
    /// A singleton, obtained from <see cref="Instance"/>.
    /// </summary>
    public sealed partial class Core
    {
        /// <summary>
        /// The servers.
        /// </summary>
        public IReadOnlyList<Server.Server> Servers {
            get { return servers; }
        }

        readonly List<Server.Server> servers = new List<Server.Server> ();

        // A connected client: its wait policy, its streams by id, and its stream update
        // message, reused on every update
        sealed class ClientState
        {
            public readonly IClient<IMessageStream> Client;
            public readonly CallWait CallWait = new CallWait ();
            public readonly Dictionary<ulong, Service.Stream> Streams = new Dictionary<ulong, Service.Stream> ();
            public readonly StreamUpdate StreamUpdate = new StreamUpdate ();
            // The Stopwatch timestamp of the last request, or zero
            public long LastActivity;

            public ClientState (IClient<IMessageStream> client)
            {
                Client = client;
            }
        }

        Dictionary<Guid, ClientState> clients = new Dictionary<Guid, ClientState> ();
        // The connected clients, polled for requests in the order they connected
        List<ClientState> clientOrder = new List<ClientState> ();

        static Core instance;

        /// <summary>
        /// The server version string, set by the server plugin on startup.
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// Get the core instance
        /// </summary>
        public static Core Instance {
            get {
                if (instance == null)
                    instance = new Core ();
                return instance;
            }
        }

        Core ()
        {
            Service.Services.Init();
        }

        /// <summary>
        /// Event triggered when a server starts
        /// </summary>
        public event EventHandler<ServerStartedEventArgs> OnServerStarted;

        /// <summary>
        /// Event triggered when a server stops
        /// </summary>
        public event EventHandler<ServerStoppedEventArgs> OnServerStopped;

        /// <summary>
        /// Event triggered when a client is requesting a connection
        /// </summary>
        public event EventHandler<ClientRequestingConnectionEventArgs> OnClientRequestingConnection;

        /// <summary>
        /// Event triggered when a client has disconnected
        /// </summary>
        public event EventHandler<ClientDisconnectedEventArgs> OnClientDisconnected;

        /// <summary>
        /// Event triggered at the start of an update, before it executes any calls.
        /// </summary>
        public event EventHandler OnBeforeCalls;

        /// <summary>
        /// Event triggered once an update has executed the calls it received, before it
        /// produces stream updates.
        /// </summary>
        public event EventHandler OnAfterCalls;

        internal void ClientConnected (IClient<IMessageStream> client)
        {
            var state = new ClientState (client);
            clients [client.Guid] = state;
            clientOrder.Add (state);
            connectedClients.Add (client);
        }

        internal void ClientDisconnected (IClient<IMessageStream> client)
        {
            ClientState state;
            if (clients.TryGetValue (client.Guid, out state)) {
                foreach (var id in state.Streams.Keys.ToArray ())
                    RemoveStreamInternal (state, id);
                clients.Remove (client.Guid);
                clientOrder.Remove (state);
                connectedClients.Remove (state.Client);
            }
            if (HoldsTick (client))
                ReleaseTickHold ();
            OnClientDisconnected?.Invoke (this, new ClientDisconnectedEventArgs (client));
        }

        /// <summary>
        /// Get a list of all clients connected to the server.
        /// </summary>
        public IEnumerable<IClient> Clients {
            get { return connectedClients; }
        }

        // The connected clients, in the order they connected, as Clients lists them
        readonly List<IClient<IMessageStream>> connectedClients = new List<IClient<IMessageStream>> ();

        // How long a client counts as active after a request, in Stopwatch ticks
        static readonly long activeTicks = StopwatchExtensions.MicrosecondsToTicks (100000);

        /// <summary>
        /// Whether the client sent a request in the last 100 milliseconds.
        /// </summary>
        public bool IsClientActive (IClient client)
        {
            return IsClientActive (client, Stopwatch.GetTimestamp ());
        }

        // Whether the client is active at the given Stopwatch timestamp
        internal bool IsClientActive (IClient client, long now)
        {
            ClientState state;
            return clients.TryGetValue (client.Guid, out state) && state.LastActivity != 0 &&
                now - state.LastActivity < activeTicks;
        }

        /// <summary>
        /// Add a server to the core.
        /// </summary>
        public void Add (Server.Server server)
        {
            servers.Add (server);
            Configure (server);
            Logger.WriteLine ("Added server '" + server.Name + "'");
        }

        /// <summary>
        /// Remove a server from the core.
        /// </summary>
        public void Remove (Guid id)
        {
            for (var i = 0; i < Servers.Count; i++) {
                var server = Servers [i];
                if (server.Id == id) {
                    if (server.Running)
                        server.Stop ();
                    servers.RemoveAt (i);
                    Logger.WriteLine ("Removed server '" + server.Name + "'");
                    return;
                }
            }
            throw new KeyNotFoundException (id.ToString ());
        }

        /// <summary>
        /// Replace the servers with those of <see cref="Configuration.Instance" />, after
        /// its settings are loaded. Stops the running servers.
        /// </summary>
        public void LoadServers ()
        {
            foreach (var server in Servers.ToList ())
                Remove (server.Id);
            foreach (var server in Configuration.Instance.CreateServers ())
                Add (server);
        }

        /// <summary>
        /// Replace a server object. The object is matched using the id of the replacement.
        /// </summary>
        public void Replace (Server.Server newServer)
        {
            for (var i = 0; i < Servers.Count; i++) {
                var server = Servers [i];
                if (server.Id == newServer.Id) {
                    if (server.Running)
                        server.Stop ();
                    servers [i] = newServer;
                    Configure (newServer);
                    Logger.WriteLine ("Updated server '" + server.Name + "' to '" + newServer.Name + "'");
                    return;
                }
            }
            throw new KeyNotFoundException (newServer.Id.ToString ());
        }

        /// <summary>
        /// The settings a server runs with, its own and those every server shares, for a log
        /// line.
        /// </summary>
        internal static string SettingsText (Server.Server server)
        {
            var text = new StringBuilder ();
            text.Append ("protocol = ").Append (server.Protocol);
            text.Append (", address = ").Append (server.Address);
            var settings = server.InnerServer as ISettingsText;
            if (settings != null)
                settings.AppendSettings (text);
            Configuration.Instance.AppendSettings (text);
            return text.ToString ();
        }

        void Configure (Server.Server server)
        {
            var inner = server.InnerServer;
            inner.OnStarted += (s, e) => {
                Logger.WriteLine ("Server '" + server.Name + "' started on " + server.Address);
                Logger.WriteLine ("Server '" + server.Name + "' settings: " + SettingsText (server));
                AnyRunning = true;
                OnServerStarted?.Invoke (this, new ServerStartedEventArgs (server));
            };
            inner.OnStopped += (s, e) => {
                Logger.WriteLine ("Server '" + server.Name + "' stopped");
                AnyRunning = Servers.Any (x => x.Running);
                // The object store and the expression constants are shared by every
                // server, so they are only emptied once they have all stopped
                if (!AnyRunning) {
                    ObjectStore.Clear ();
                    Service.KRPC.Expression.ClearConstants ();
                }
                OnServerStopped?.Invoke (this, new ServerStoppedEventArgs (server));
            };
            inner.OnClientRequestingConnection += (s, e) => RequestingConnection (e.Client, e.Request);
            inner.OnClientConnected += (s, e) => ClientConnected (e.Client);
            inner.OnClientDisconnected += (s, e) => ClientDisconnected (e.Client);
        }

        /// <summary>
        /// Allow a client to connect if the configuration accepts connections automatically,
        /// otherwise raise <see cref="OnClientRequestingConnection"/>.
        /// </summary>
        void RequestingConnection (IClient client, ClientConnectionRequest request)
        {
            if (Configuration.Instance.AutoAcceptConnections) {
                if (Logger.ShouldLog (Logger.Severity.Debug))
                    Logger.WriteLine ("Auto-accepting the connection from client " + client.Label () + " ('" + client.Name + "')", Logger.Severity.Debug);
                request.Allow ();
                return;
            }
            OnClientRequestingConnection?.Invoke (this, new ClientRequestingConnectionEventArgs (client, request));
        }

        /// <summary>
        /// Start a server, logging a failure. Returns the exception the server failed with, or
        /// null if it started.
        /// </summary>
        public ServerException Start (Server.Server server)
        {
            try {
                server.Start ();
                return null;
            } catch (ServerException exn) {
                Logger.WriteLine ("Failed to start server '" + server.Name + "': " + exn.Message, Logger.Severity.Error);
                return exn;
            }
        }

        /// <summary>
        /// Start every server that is not running, logging each failure. A server that fails
        /// to start leaves the others to start. Returns each server that failed, with its
        /// exception.
        /// </summary>
        public IList<KeyValuePair<Server.Server, ServerException>> StartAll ()
        {
            var failures = new List<KeyValuePair<Server.Server, ServerException>> ();
            foreach (var server in Servers) {
                if (server.Running)
                    continue;
                var exn = Start (server);
                if (exn != null)
                    failures.Add (new KeyValuePair<Server.Server, ServerException> (server, exn));
            }
            return failures;
        }

        /// <summary>
        /// Stop all servers.
        /// </summary>
        public void StopAll ()
        {
            foreach (var server in Servers) {
                if (server.Running)
                    server.Stop ();
            }
        }

        /// <summary>
        /// Whether any server is running.
        /// </summary>
        public bool AnyRunning { get; private set; }

        /// <summary>
        /// The connected client with the caller's identifier. Throws an exception if there is none.
        /// </summary>
        ClientState ConnectedClient (IClient caller)
        {
            ClientState state;
            if (!clients.TryGetValue (caller.Guid, out state))
                throw new InvalidOperationException ("No client is connected with this identifier");
            return state;
        }
    }
}
