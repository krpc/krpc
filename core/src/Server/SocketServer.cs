using System;
using System.Collections.Generic;
using System.IO;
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
        bool running;
        volatile bool stopping;
        // Set by the listener thread when it ends with no stop requested
        volatile bool listenerFailed;

        // Clients the listener thread has accepted, for the next update to add
        readonly object acceptedLock = new object ();
        List<SocketClient> accepted = new List<SocketClient> ();
        List<SocketClient> adding = new List<SocketClient> ();

        // How long the listener thread waits for a connection before checking for a stop
        const int ListenPollMicroseconds = 100000;

        /// <summary>
        /// A server whose log lines start with the given name.
        /// </summary>
        protected SocketServer (string name) : base (name)
        {
        }

        /// <summary>
        /// Open the listening socket. Throws a <see cref="ServerException"/>,
        /// <see cref="SocketException"/>, <see cref="IOException"/> or
        /// <see cref="UnauthorizedAccessException"/> if it cannot be opened.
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
            // A listener thread that outlived its stop would close the new socket as it ends
            if (listenerThread != null && listenerThread.IsAlive)
                throw StartFailed ("The listener thread of the last run has not stopped");
            // Clients the last run's listener accepted after its stop
            lock (acceptedLock) {
                foreach (var client in accepted)
                    Disconnect (client, false);
                accepted.Clear ();
            }
            stopping = false;
            listenerFailed = false;
            try {
                listener = Listen ();
                // A client that resets between the poll and the accept leaves no connection to
                // accept, and a blocked accept would miss a stop
                listener.Blocking = false;
            } catch (SocketException exn) {
                throw StartFailed ("socket error '" + exn.SocketErrorCode + "': " + exn.Message);
            } catch (IOException exn) {
                throw StartFailed (exn.Message);
            } catch (UnauthorizedAccessException exn) {
                throw StartFailed (exn.Message);
            }
            running = true;
            listenerThread = new Thread (ListenerThread);
            listenerThread.Start ();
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
            // The thread ends at its next poll, so the socket closes after it. On macOS, closing
            // a socket leaves an accept blocked on it, and the close does not return.
            if (!listenerThread.Join (3000))
                Logger.WriteLine (LogName + ": failed to stop the listener thread (timed out after 3 seconds)", Logger.Severity.Error);
            listener.Close ();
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
            // The server stops once its listener has failed, as no client can connect
            if (listenerFailed) {
                Stop ();
                return;
            }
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

        ServerException StartFailed (string message)
        {
            Logger.WriteLine (LogName + ": failed to start server; " + message, Logger.Severity.Error);
            return new ServerException (message);
        }

        void ListenerThread ()
        {
            try {
                while (!stopping) {
                    if (!listener.Poll (ListenPollMicroseconds, SelectMode.SelectRead))
                        continue;
                    Socket socket;
                    try {
                        socket = listener.Accept ();
                    } catch (SocketException e) when (e.SocketErrorCode == SocketError.WouldBlock) {
                        continue;
                    }
                    SocketClient client;
                    try {
                        // On macOS an accepted socket inherits the listener's non-blocking mode
                        socket.Blocking = true;
                        client = Accepted (socket);
                    } catch (Exception e) {
                        // A client that fails to set up, such as one that resets as it
                        // connects, fails only its own connection
                        Logger.WriteLine (LogName + ".Listener: failed to accept a client: " + e.Message, Logger.Severity.Warning);
                        socket.Close ();
                        continue;
                    }
                    Logger.WriteLine (LogName + ".Listener: client connected (" + client.Address + ")", Logger.Severity.Debug);
                    lock (acceptedLock)
                        accepted.Add (client);
                    // Ends the server's wait for calls, so that its update adds the client
                    Arrivals.Set ();
                }
                Logger.WriteLine (LogName + ".Listener: stopped", Logger.Severity.Debug);
            } catch (Exception e) {
                // A stop that timed out closes the socket, which fails the poll
                if (stopping) {
                    Logger.WriteLine (LogName + ".Listener: stopped", Logger.Severity.Debug);
                } else {
                    Logger.WriteLine (LogName + ".Listener: stopped after an exception: " + e, Logger.Severity.Error);
                    listener.Close ();
                    listenerFailed = true;
                    Arrivals.Set ();
                }
            }
        }
    }
}
