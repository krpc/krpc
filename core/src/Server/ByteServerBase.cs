using System;
using System.Collections.Generic;
using KRPC.Utils;

namespace KRPC.Server
{
    /// <summary>
    /// A server of byte clients: its events, its clients, and the bytes they have read and
    /// written, including those of the clients that have disconnected.
    /// </summary>
    abstract class ByteServerBase : IServer<IByteStream>
    {
        /// <summary>
        /// Raised when the server starts.
        /// </summary>
        public event EventHandler OnStarted;

        /// <summary>
        /// Raised when the server stops.
        /// </summary>
        public event EventHandler OnStopped;

        /// <summary>
        /// Raised when a client has connected.
        /// </summary>
        public event EventHandler<ClientConnectedEventArgs<IByteStream>> OnClientConnected;

        /// <summary>
        /// Raised when a client has disconnected.
        /// </summary>
        public event EventHandler<ClientDisconnectedEventArgs<IByteStream>> OnClientDisconnected;

        /// <summary>
        /// The name that starts the server's log lines.
        /// </summary>
        protected readonly string LogName;

        /// <summary>
        /// The connected clients.
        /// </summary>
        protected readonly List<IClient<IByteStream>> ConnectedClients = new List<IClient<IByteStream>> ();

        ulong closedClientsBytesRead;
        ulong closedClientsBytesWritten;

        protected ByteServerBase (string logName)
        {
            LogName = logName;
        }

        public abstract void Start ();

        public abstract void Stop ();

        public abstract void Update ();

        public abstract string Address { get; }

        public abstract string Info { get; }

        public abstract bool Running { get; }

        protected void RaiseStarted ()
        {
            OnStarted?.Invoke (this, EventArgs.Empty);
        }

        protected void RaiseStopped ()
        {
            OnStopped?.Invoke (this, EventArgs.Empty);
        }

        /// <summary>
        /// Add a client that has connected.
        /// </summary>
        protected void Connected (IClient<IByteStream> client)
        {
            ConnectedClients.Add (client);
            OnClientConnected?.Invoke (this, new ClientConnectedEventArgs<IByteStream> (client));
        }

        /// <summary>
        /// Close a client, and keep the bytes it read and wrote. With <paramref name="raise"/>,
        /// raise the client's disconnected event. The caller removes it from the clients.
        /// </summary>
        protected void Disconnect (IClient<IByteStream> client, bool raise = true)
        {
            var label = client.Label ();
            closedClientsBytesRead += client.Stream.BytesRead;
            closedClientsBytesWritten += client.Stream.BytesWritten;
            client.Close ();
            if (raise)
                OnClientDisconnected?.Invoke (this, new ClientDisconnectedEventArgs<IByteStream> (client));
            Logger.WriteLine (LogName + ": connection from " + label + " closed", Logger.Severity.Debug);
        }

        /// <summary>
        /// Clients connected to the server.
        /// </summary>
        public IEnumerable<IClient<IByteStream>> Clients {
            get {
                foreach (var client in ConnectedClients)
                    yield return client;
            }
        }

        /// <summary>
        /// Number of bytes received from clients.
        /// </summary>
        public ulong BytesRead {
            get {
                ulong read = closedClientsBytesRead;
                for (int i = 0; i < ConnectedClients.Count; i++)
                    read += ConnectedClients [i].Stream.BytesRead;
                return read;
            }
        }

        /// <summary>
        /// Number of bytes sent to clients.
        /// </summary>
        public ulong BytesWritten {
            get {
                ulong written = closedClientsBytesWritten;
                for (int i = 0; i < ConnectedClients.Count; i++)
                    written += ConnectedClients [i].Stream.BytesWritten;
                return written;
            }
        }

        /// <summary>
        /// Clear statistics.
        /// </summary>
        public void ClearStats ()
        {
            closedClientsBytesRead = 0;
            closedClientsBytesWritten = 0;
            foreach (var client in ConnectedClients)
                client.Stream.ClearStats ();
        }
    }
}
