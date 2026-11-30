using System;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace KRPC.Server.LocalSocket
{
    /// <summary>
    /// A raw server over a unix domain socket, for clients on the same machine.
    /// </summary>
    sealed class LocalSocketServer : SocketServer
    {
        /// <summary>
        /// A server that listens on the socket at the given path once started.
        /// </summary>
        public LocalSocketServer (string path) : base ("LocalSocketServer")
        {
            ListenPath = path;
        }

        /// <summary>
        /// Path of the socket the server listens on.
        /// </summary>
        public string ListenPath { get; }

        /// <summary>
        /// The most bytes a socket path takes, in UTF-8. The address structure holds 108 bytes
        /// on Linux and Windows and 104 on macOS, with the terminating zero, so we keep under
        /// the smallest.
        /// </summary>
        public const int MaximumPathLength = 100;

        /// <summary>
        /// How much of a socket address the given path takes up.
        /// </summary>
        public static int PathLength (string path)
        {
            return Encoding.UTF8.GetByteCount (path);
        }

        /// <summary>
        /// The default socket path: krpc.sock in the user's runtime directory, or in
        /// LOCALAPPDATA on Windows, else a per-user file in /tmp. Each client works out the same
        /// path, so it follows the rule on the local socket docs page.
        /// </summary>
        public static string DefaultPath ()
        {
            var windows = Environment.OSVersion.Platform == PlatformID.Win32NT;
            var directory = Environment.GetEnvironmentVariable (
                windows ? "LOCALAPPDATA" : "XDG_RUNTIME_DIR");
            if (!string.IsNullOrEmpty (directory))
                return Path.Combine (directory, "krpc.sock");
            var temporary = windows ? Path.GetTempPath () : "/tmp";
            return Path.Combine (temporary, "krpc-" + Environment.UserName + ".sock");
        }

        /// <summary>
        /// Open the listening socket.
        /// </summary>
        protected override Socket Listen ()
        {
            if (string.IsNullOrEmpty (ListenPath))
                throw new ServerException ("Socket path is empty");
            // Bind reports a path too long for the kernel's address structure as an invalid
            // argument, so check the length here and report what is wrong
            var pathLength = PathLength (ListenPath);
            if (pathLength > MaximumPathLength)
                throw new ServerException (
                    "Socket path takes " + pathLength + " bytes, which is longer " +
                    "than the " + MaximumPathLength + " a socket path may be");
            var directory = Path.GetDirectoryName (ListenPath);
            if (!string.IsNullOrEmpty (directory))
                Directory.CreateDirectory (directory);
            ClearStaleSocketFile ();
            var listener = new Socket (AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            try {
                UnixSocket.BindAndListen (listener, ListenPath, 16);
            } catch {
                listener.Close ();
                throw;
            }
            return listener;
        }

        // A unix socket has no remote address, so the path the client connected to is what
        // identifies it
        internal override SocketClient Accepted (Socket socket)
        {
            return new SocketClient (socket, ListenPath);
        }

        /// <summary>
        /// Remove the socket file, which outlives the socket.
        /// </summary>
        protected override void Stopped ()
        {
            try {
                File.Delete (ListenPath);
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            }
        }

        /// <summary>
        /// Remove a socket file left by a killed run, on which the bind would fail. The file
        /// outlives its server, so we connect to it to tell a server still listening from a
        /// file left over.
        /// </summary>
        void ClearStaleSocketFile ()
        {
            // The bind reports a directory at the path
            if (!File.Exists (ListenPath))
                return;
            var error = ConnectError (ListenPath);
            if (!error.HasValue)
                throw new ServerException (
                    "Another server is already listening on " + ListenPath);
            // Only a refusal shows that no server is listening, so we leave the path on any
            // other error
            if (error.Value != SocketError.ConnectionRefused)
                throw new ServerException (
                    "Could not find out whether a server is listening on " + ListenPath +
                    "; connecting to it reported '" + error.Value + "'");
            // A socket carries no content, so a path with content belongs to something
            // else. A symbolic link holds the path it names, and is reported without
            // being followed
            if (new FileInfo (ListenPath).Length > 0)
                throw new ServerException (
                    ListenPath + " already exists and is not a socket");
            try {
                File.Delete (ListenPath);
            } catch (UnauthorizedAccessException exn) {
                throw new ServerException (
                    "Could not remove the socket file left at " + ListenPath + "; " + exn.Message);
            }
        }

        /// <summary>
        /// What connecting to the given path reports, or null if the connection was made and
        /// so a server is listening there.
        /// </summary>
        static SocketError? ConnectError (string path)
        {
            using (var socket = new Socket (AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified)) {
                try {
                    UnixSocket.Connect (socket, path);
                } catch (SocketException exn) {
                    return exn.SocketErrorCode;
                }
                return null;
            }
        }

        /// <summary>
        /// The path of the socket.
        /// </summary>
        public override string Address {
            get { return ListenPath; }
        }

        /// <summary>
        /// Empty, as only clients on the same machine reach a unix domain socket, which the
        /// protocol's name already says.
        /// </summary>
        public override string Info {
            get { return string.Empty; }
        }
    }
}
