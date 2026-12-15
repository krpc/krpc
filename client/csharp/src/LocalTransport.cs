using System.Net.Sockets;

namespace KRPC.Client
{
    /// <summary>
    /// A transport to a server on the same machine, over a unix domain socket.
    /// </summary>
    sealed class LocalTransport : Transport
    {
        /// <summary>
        /// Connect to the socket at the given path. Throws a SocketException if the connection
        /// fails.
        /// </summary>
        public LocalTransport (string path)
            : base (Connect (
                new Socket (AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified),
                socket => socket.Connect (new UnixEndPoint (path))))
        {
        }
    }
}
