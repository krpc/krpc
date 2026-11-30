using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using KRPC.Utils;

namespace KRPC.Server
{
    /// <summary>
    /// A server that accepts clients on a listening socket. A thread accepts each connection,
    /// and the server's update adds it to the clients. Subclasses open the socket.
    /// </summary>
    abstract class SocketServer : ByteServerBase
    {
        Socket listener;
        Thread listenerThread;
        AutoResetEvent startedEvent;
        volatile bool running;
        volatile bool stopping;

        // Clients the listener thread has accepted, for the next update to add
        readonly object acceptedLock = new object ();
        List<SocketClient> accepted = new List<SocketClient> ();
        List<SocketClient> adding = new List<SocketClient> ();

        /// <summary>
        /// A server whose log lines start with the given name.
        /// </summary>
        protected SocketServer (string name) : base (name)
        {
        }

        /// <summary>
        /// Open the listening socket. Throws a <see cref="ServerException"/> if it cannot be
        /// opened.
        /// </summary>
        protected abstract Socket Listen ();

        /// <summary>
        /// The client for an accepted connection.
        /// </summary>
        internal abstract SocketClient Accepted (Socket socket);

        /// <summary>
        /// Called once the server has stopped and closed its clients.
        /// </summary>
        protected virtual void Stopped ()
        {
        }

        /// <summary>
        /// Start the server.
        /// </summary>
        public override void Start ()
        {
            if (running) {
                Logger.WriteLine (LogName + ": start requested, but server is already running", Logger.Severity.Warning);
                return;
            }
            Logger.WriteLine (LogName + ": starting", Logger.Severity.Debug);
            stopping = false;
            listener = Listen ();
            startedEvent = new AutoResetEvent (false);
            listenerThread = new Thread (ListenerThread);
            listenerThread.Start ();
            startedEvent.WaitOne (500);
            if (!running) {
                Logger.WriteLine (LogName + ": failed to start server, timed out waiting for the listener to start", Logger.Severity.Error);
                // Closing the socket ends the listener thread's blocking accept
                stopping = true;
                listener.Close ();
                listenerThread.Join ();
                listener = null;
                throw new ServerException ("Failed to start server, timed out waiting for the listener to start");
            }
            RaiseStarted ();
            Logger.WriteLine (LogName + ": started successfully", Logger.Severity.Debug);
            Logger.WriteLine (LogName + ": listening on " + Address, Logger.Severity.Debug);
        }

        /// <summary>
        /// Stop the server.
        /// </summary>
        public override void Stop ()
        {
            if (!running)
                return;
            Logger.WriteLine (LogName + ": stop requested", Logger.Severity.Debug);
            stopping = true;
            listener.Close ();
            if (!listenerThread.Join (3000))
                throw new ServerException ("Failed to stop the listener thread (timed out after 3 seconds)");
            lock (acceptedLock) {
                foreach (var client in accepted)
                    Disconnect (client, false);
                accepted.Clear ();
            }
            foreach (var client in ConnectedClients) {
                Logger.WriteLine (LogName + ": closing connection to client (" + client.Address + ")", Logger.Severity.Debug);
                Disconnect (client);
            }
            ConnectedClients.Clear ();
            Stopped ();
            running = false;
            Logger.WriteLine (LogName + ": stopped successfully", Logger.Severity.Debug);
            RaiseStopped ();
        }

        /// <summary>
        /// Update the server: remove the clients that have disconnected, and add the ones that
        /// have connected.
        /// </summary>
        public override void Update ()
        {
            for (int i = ConnectedClients.Count - 1; i >= 0; i--) {
                var client = ConnectedClients [i];
                if (!client.Connected) {
                    ConnectedClients.RemoveAt (i);
                    Disconnect (client);
                }
            }
            lock (acceptedLock) {
                var swap = adding;
                adding = accepted;
                accepted = swap;
            }
            foreach (var client in adding) {
                Logger.WriteLine (LogName + ": connection from " + client.Label () + " accepted", Logger.Severity.Debug);
                Connected (client);
            }
            adding.Clear ();
        }

        /// <summary>
        /// Whether the server is running.
        /// </summary>
        public override bool Running {
            get { return running; }
        }

        void ListenerThread ()
        {
            try {
                running = true;
                startedEvent.Set ();
                while (true) {
                    // Block until a client connects to the server
                    var socket = listener.Accept ();
                    var client = Accepted (socket);
                    Logger.WriteLine (LogName + ".Listener: client connected (" + client.Address + ")", Logger.Severity.Debug);
                    lock (acceptedLock)
                        accepted.Add (client);
                    // Ends the server's wait for calls, so that its update adds the client
                    Arrivals.Set ();
                }
            } catch (Exception e) {
                // Stop closes the socket to end the blocking accept, which then throws
                if (stopping) {
                    Logger.WriteLine (LogName + ".Listener: stopped", Logger.Severity.Debug);
                } else {
                    Logger.WriteLine (LogName + ".Listener: stopped after an exception: " + e, Logger.Severity.Error);
                    listener.Close ();
                }
            }
        }
    }
}
