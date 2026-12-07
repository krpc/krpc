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
    /// A game creates one each time it starts the mod, and disposes it when it unloads.
    /// </summary>
    public sealed partial class Core : IDisposable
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
        /// The current core, the one created last, or null if there is none.
        /// </summary>
        public static Core Instance {
            get { return instance; }
        }

        /// <summary>
        /// The prompts open for the player, which the game shows.
        /// </summary>
        public UI.Prompts Prompts { get; private set; }

        /// <summary>
        /// The settings.
        /// </summary>
        public Configuration Configuration { get; private set; }

        /// <summary>
        /// Stop the servers, close the prompts, and stop being the current core.
        /// </summary>
        public void Dispose ()
        {
            StopAll ();
            Prompts.CloseAll ();
            if (instance == this)
                instance = null;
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

        /// <summary>
        /// A count that changes whenever a client connects or disconnects.
        /// </summary>
        public int ClientsVersion { get; private set; }

        internal void ClientConnected (IClient<IMessageStream> client)
        {
            ClientsVersion++;
            var state = new ClientState (client);
            clients [client.Guid] = state;
            clientOrder.Add (state);
            connectedClients.Add (client);
        }

        internal void ClientDisconnected (IClient<IMessageStream> client)
        {
            ClientsVersion++;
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
            DisposeRequests (client);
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
            var i = IndexOf (id);
            if (i < 0)
                throw new KeyNotFoundException (id.ToString ());
            var server = servers [i];
            if (server.Running)
                server.Stop ();
            servers.RemoveAt (i);
            Errors.Clear (id);
            Logger.WriteLine ("Removed server '" + server.Name + "'");
        }

        /// <summary>
        /// The server with the given id, or null if there is none.
        /// </summary>
        internal Server.Server GetServer (Guid id)
        {
            var i = IndexOf (id);
            return i < 0 ? null : servers [i];
        }

        int IndexOf (Guid id)
        {
            for (var i = 0; i < servers.Count; i++) {
                if (servers [i].Id == id)
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Replace the servers with those of <see cref="Configuration" />, after its settings
        /// are loaded. Stops the running servers.
        /// </summary>
        public void LoadServers ()
        {
            foreach (var server in Servers.ToList ())
                Remove (server.Id);
            foreach (var server in Configuration.CreateServers ())
                Add (server);
        }

        /// <summary>
        /// Replace a server object. The object is matched using the id of the replacement.
        /// </summary>
        public void Replace (Server.Server newServer)
        {
            var i = IndexOf (newServer.Id);
            if (i < 0)
                throw new KeyNotFoundException (newServer.Id.ToString ());
            var server = servers [i];
            if (server.Running)
                server.Stop ();
            servers [i] = newServer;
            Configure (newServer);
            Logger.WriteLine ("Updated server '" + server.Name + "' to '" + newServer.Name + "'");
        }

        /// <summary>
        /// The settings a server runs with, its own and those every server shares, for a log
        /// line.
        /// </summary>
        internal string SettingsText (Server.Server server)
        {
            var text = new StringBuilder ();
            text.Append ("protocol = ").Append (server.Protocol);
            text.Append (", address = ").Append (server.Address);
            var settings = server.InnerServer as ISettingsText;
            if (settings != null)
                settings.AppendSettings (text);
            Configuration.AppendSettings (text);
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
            if (Configuration.AutoAcceptConnections) {
                if (Logger.ShouldLog (Logger.Severity.Debug))
                    Logger.WriteLine ("Auto-accepting the connection from client " + client.Label () + " ('" + client.Name + "')", Logger.Severity.Debug);
                request.Allow ();
                return;
            }
            OnClientRequestingConnection?.Invoke (this, new ClientRequestingConnectionEventArgs (client, request));
        }

        /// <summary>
        /// The errors of the last start or stop of each server, or of the last save of its
        /// settings, for the server window.
        /// </summary>
        public ServerErrors Errors { get; } = new ServerErrors ();

        /// <summary>
        /// Start a server, logging a failure, which replaces the server's errors. Returns
        /// whether it started.
        /// </summary>
        public bool Start (Server.Server server)
        {
            Errors.Clear (server.Id);
            try {
                server.Start ();
                return true;
            } catch (ServerException exn) {
                Logger.WriteLine ("Failed to start server '" + server.Name + "': " + exn.Message, Logger.Severity.Error);
                Errors.Set (server.Id, new [] { exn.Message });
                return false;
            }
        }

        /// <summary>
        /// Stop a server, which clears its errors.
        /// </summary>
        public void Stop (Server.Server server)
        {
            Errors.Clear (server.Id);
            server.Stop ();
        }

        /// <summary>
        /// Start every server that is not running, logging each failure. A server that fails
        /// to start leaves the others to start. Returns whether they all started.
        /// </summary>
        public bool StartAll ()
        {
            var started = true;
            foreach (var server in Servers) {
                if (!server.Running && !Start (server))
                    started = false;
            }
            return started;
        }

        /// <summary>
        /// Stop all servers.
        /// </summary>
        public void StopAll ()
        {
            foreach (var server in Servers) {
                if (server.Running)
                    Stop (server);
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
