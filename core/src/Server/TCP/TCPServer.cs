using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace KRPC.Server.TCP
{
    /// <summary>
    /// A raw TCP server.
    /// </summary>
    sealed class TCPServer : SocketServer
    {
        /// <summary>
        /// The actual local port number of the server. Will be identical to
        /// port, unless port was set to 0.
        /// </summary>
        ushort actualPort;

        /// <summary>
        /// A server that listens on the given local address and port once started.
        /// </summary>
        public TCPServer (IPAddress address, ushort port) : base ("TCPServer")
        {
            ListenAddress = address;
            ListenPort = port;
        }

        /// <summary>
        /// Local address that the server listens on.
        /// </summary>
        public IPAddress ListenAddress { get; }

        /// <summary>
        /// Port number that the server listens on.
        /// If set to 0, an available port number is automatically chosen
        /// when the server starts. See <see cref="ActualPort"/>.
        /// </summary>
        public ushort ListenPort { get; }

        /// <summary>
        /// Port number that the server is currently listening on.
        /// </summary>
        public ushort ActualPort {
            get {
                if (!Running)
                    throw new InvalidOperationException ("Server is not running");
                return actualPort;
            }
        }

        /// <summary>
        /// Open the listening socket.
        /// </summary>
        protected override Socket Listen ()
        {
            var listener = new TcpListener (ListenAddress, ListenPort);
            listener.Start ();
            actualPort = (ushort)((IPEndPoint)listener.LocalEndpoint).Port;
            return listener.Server;
        }

        internal override SocketClient Accepted (Socket socket)
        {
            socket.NoDelay = true;
            var address = string.Empty;
            try {
                var remoteEndPoint = socket.RemoteEndPoint as IPEndPoint;
                if (remoteEndPoint != null)
                    address = remoteEndPoint.Address.ToString ();
            } catch (SocketException) {
            } catch (ObjectDisposedException) {
            }
            return new SocketClient (socket, address);
        }

        /// <summary>
        /// The address and port the server listens on.
        /// </summary>
        public override string Address {
            // An IPv6 address is bracketed
            get { return new IPEndPoint (ListenAddress, Running ? ActualPort : ListenPort).ToString (); }
        }

        /// <summary>
        /// Which clients can reach the server.
        /// </summary>
        public override string Info {
            get {
                if (IPAddress.IsLoopback (ListenAddress))
                    return "Local clients only";
                if (ListenAddress.Equals (IPAddress.Any) || ListenAddress.Equals (IPAddress.IPv6Any))
                    return "Any client";
                try {
                    var subnet = NetworkInformation.GetSubnetMask (ListenAddress);
                    return string.Format (CultureInfo.InvariantCulture, "Subnet {0}", subnet);
                } catch (NotImplementedException) {
                } catch (ArgumentException) {
                } catch (DllNotFoundException) {
                }
                return "Unknown visibility";
            }
        }
    }
}
