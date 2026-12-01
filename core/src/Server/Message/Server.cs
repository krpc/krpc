using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using KRPC.Service.Messages;
using KRPC.Utils;

namespace KRPC.Server.Message
{
    /// <summary>
    /// Abstract server for the connections of a byte server. Each connection carries one
    /// client's session at a time.
    /// </summary>
    abstract class Server : IMessageServer, ISettingsText
    {
        /// <summary>
        /// Event handler for when the server starts.
        /// </summary>
        public event EventHandler OnStarted;

        /// <summary>
        /// Event handler for when the server stops.
        /// </summary>
        public event EventHandler OnStopped;

        /// <summary>
        /// Event handler for when a new client requests a connection.
        /// </summary>
        public event EventHandler<ClientRequestingConnectionEventArgs<IMessageStream>> OnClientRequestingConnection;

        /// <summary>
        /// Event handler for when a new client has connected.
        /// </summary>
        public event EventHandler<ClientConnectedEventArgs<IMessageStream>> OnClientConnected;

        /// <summary>
        /// Event handler when a client disconnects.
        /// </summary>
        public event EventHandler<ClientDisconnectedEventArgs<IMessageStream>> OnClientDisconnected;

        const double StopDrainTimeout = 1;

        internal IServer<IByteStream> InnerServer { get; private set; }

        readonly Dictionary<IClient<IByteStream>,Connection> connections = new Dictionary<IClient<IByteStream>,Connection> ();
        readonly List<Connection> updating = new List<Connection> ();
        readonly List<Client> endedSessions = new List<Client> ();

        /// <summary>
        /// Construct a server from a raw byte server.
        /// </summary>
        protected Server (IServer<IByteStream> innerServer)
        {
            InnerServer = innerServer;
            InnerServer.OnStarted += (s, e) => OnStarted?.Invoke (this, EventArgs.Empty);
            InnerServer.OnStopped += (s, e) => OnStopped?.Invoke (this, EventArgs.Empty);
            InnerServer.OnClientConnected += (s, e) => connections [e.Client] = CreateConnection (e.Client);
            InnerServer.OnClientDisconnected += HandleClientDisconnected;
        }

        /// <summary>
        /// Create the connection for a byte client.
        /// </summary>
        internal abstract Connection CreateConnection (IClient<IByteStream> client);

        /// <summary>
        /// Seconds a partial message may go without a new byte before its connection ends.
        /// </summary>
        internal double StallTimeout { get; set; } = 30;

        /// <summary>
        /// Start the server.
        /// </summary>
        public void Start ()
        {
            InnerServer.Start ();
        }

        /// <summary>
        /// Stop the server. Blocks for up to 1 second while the connections drain, so that
        /// each client reads its disconnect message.
        /// </summary>
        public void Stop ()
        {
            foreach (var connection in connections.Values)
                connection.Stop ();
            RaiseSessionsEnded ();
            var timer = Stopwatch.StartNew ();
            while (timer.ElapsedSeconds () < StopDrainTimeout) {
                var draining = false;
                foreach (var connection in connections.Values) {
                    if (connection.Draining) {
                        connection.Update ();
                        draining |= connection.Draining;
                    }
                }
                if (!draining)
                    break;
                Thread.Sleep (1);
            }
            foreach (var connection in connections.Values)
                connection.EndDrain ();
            InnerServer.Stop ();
        }

        /// <summary>
        /// Update the server.
        /// </summary>
        public void Update ()
        {
            InnerServer.Update ();
            RaiseSessionsEnded ();
            updating.Clear ();
            updating.AddRange (connections.Values);
            foreach (var connection in updating)
                connection.Update ();
            RaiseSessionsEnded ();
        }

        /// <summary>
        /// Send the responses held back while their clients had more requests queued.
        /// </summary>
        public void Flush ()
        {
            foreach (var connection in connections.Values)
                connection.Flush ();
        }

        /// <summary>
        /// Address the server is listening on. Format depends on the server protocol.
        /// </summary>
        public virtual string Address {
            get { return InnerServer.Address; }
        }

        /// <summary>
        /// Append the settings of the byte server, if it has any to log.
        /// </summary>
        public virtual void AppendSettings (StringBuilder text)
        {
            var settings = InnerServer as ISettingsText;
            if (settings != null)
                settings.AppendSettings (text);
        }

        /// <summary>
        /// Information about the server. Depends on the server protocol.
        /// </summary>
        public string Info {
            get { return InnerServer.Info; }
        }

        /// <summary>
        /// Whether the server is running.
        /// </summary>
        public bool Running {
            get { return InnerServer.Running; }
        }

        /// <summary>
        /// Clients connected to the server.
        /// </summary>
        public IEnumerable<IClient<IMessageStream>> Clients {
            get {
                foreach (var connection in connections.Values) {
                    var session = connection.Session;
                    if (session != null)
                        yield return session;
                }
            }
        }

        /// <summary>
        /// Number of bytes received from clients.
        /// </summary>
        public ulong BytesRead {
            get { return InnerServer.BytesRead; }
        }

        /// <summary>
        /// Number of bytes sent to clients.
        /// </summary>
        public ulong BytesWritten {
            get { return InnerServer.BytesWritten; }
        }

        /// <summary>
        /// Clear statistics.
        /// </summary>
        public void ClearStats ()
        {
            InnerServer.ClearStats ();
        }

        /// <summary>
        /// Ask the handlers whether to allow a connection. Allowed if there are none.
        /// </summary>
        internal void RequestingConnection (ClientRequestingConnectionEventArgs<IMessageStream> args)
        {
            var handler = OnClientRequestingConnection;
            if (handler == null)
                args.Request.Allow ();
            else
                handler (this, args);
        }

        internal void SessionStarted (Client client)
        {
            OnClientConnected?.Invoke (this, new ClientConnectedEventArgs<IMessageStream> (client));
        }

        /// <summary>
        /// Queue the event for a session that has ended. A session can end while the core is
        /// polling its clients for requests, so the event is raised on the next update.
        /// </summary>
        internal void SessionEnded (Client client)
        {
            endedSessions.Add (client);
        }

        void RaiseSessionsEnded ()
        {
            if (endedSessions.Count == 0)
                return;
            var ended = endedSessions.ToArray ();
            endedSessions.Clear ();
            foreach (var client in ended)
                OnClientDisconnected?.Invoke (this, new ClientDisconnectedEventArgs<IMessageStream> (client));
        }

        void HandleClientDisconnected (object sender, ClientEventArgs<IByteStream> args)
        {
            Connection connection;
            if (!connections.TryGetValue (args.Client, out connection))
                return;
            connection.Disconnected ();
            connections.Remove (args.Client);
            RaiseSessionsEnded ();
        }
    }
}
