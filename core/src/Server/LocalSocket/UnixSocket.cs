using System;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace KRPC.Server.LocalSocket
{
    /// <summary>
    /// Binding a unix domain socket and starting it listening. Mono on Windows, which the game
    /// runs on, is built without a unix domain case for a bind, which fails with "address
    /// family not supported". There we bind and listen by calling winsock on the handle, as
    /// Mono's listen throws for a socket it did not bind. Mono accepts, reads and writes on
    /// such a socket as usual. Every other runtime binds the socket itself, as its accept
    /// throws for a socket bound through the handle.
    /// </summary>
    static class UnixSocket
    {
        /// <summary>
        /// What winsock returns from a call that failed.
        /// </summary>
        const int Failed = -1;

        [DllImport ("ws2_32.dll", EntryPoint = "bind")]
        static extern int WinsockBind (IntPtr socket, byte[] address, int addressLength);

        [DllImport ("ws2_32.dll", EntryPoint = "listen")]
        static extern int WinsockListen (IntPtr socket, int backlog);

        [DllImport ("ws2_32.dll", EntryPoint = "connect")]
        static extern int WinsockConnect (IntPtr socket, byte[] address, int addressLength);

        [DllImport ("ws2_32.dll", EntryPoint = "WSAGetLastError")]
        static extern int WinsockLastError ();

        /// <summary>
        /// Whether the runtime is Mono on Windows, which binds a unix domain socket through
        /// winsock.
        /// </summary>
        static bool NeedsWinsock {
            get {
                return Environment.OSVersion.Platform == PlatformID.Win32NT &&
                    Type.GetType ("Mono.Runtime") != null;
            }
        }

        /// <summary>
        /// Bind the socket to the given path and start it listening, allowing the given number
        /// of connections to be waiting to be accepted.
        /// </summary>
        public static void BindAndListen (Socket socket, string path, int backlog)
        {
            if (!NeedsWinsock) {
                socket.Bind (new UnixEndPoint (path));
                socket.Listen (backlog);
                return;
            }
            BindAndListenThroughWinsock (socket, path, backlog);
        }

        /// <summary>
        /// Bind and listen by calling winsock, on any runtime. Only Mono on Windows needs it,
        /// and any runtime on Windows can call it, so the tests run it there.
        /// </summary>
        public static void BindAndListenThroughWinsock (Socket socket, string path, int backlog)
        {
            var address = Address (path);
            if (WinsockBind (socket.Handle, address, address.Length) == Failed)
                throw new SocketException (WinsockLastError ());
            if (WinsockListen (socket.Handle, backlog) == Failed)
                throw new SocketException (WinsockLastError ());
        }

        /// <summary>
        /// Connect the socket to the given path, whichever way this runtime allows.
        /// </summary>
        public static void Connect (Socket socket, string path)
        {
            if (!NeedsWinsock) {
                socket.Connect (new UnixEndPoint (path));
                return;
            }
            ConnectThroughWinsock (socket, path);
        }

        /// <summary>
        /// Connect by calling winsock, whatever runtime this is, as with the bind above.
        /// </summary>
        static void ConnectThroughWinsock (Socket socket, string path)
        {
            var address = Address (path);
            if (WinsockConnect (socket.Handle, address, address.Length) == Failed)
                throw new SocketException (WinsockLastError ());
        }

        /// <summary>
        /// The path as the socket address winsock is handed. It is encoded once, here as
        /// everywhere, and copied into the whole of the field the system expects, with the room
        /// left over already zero.
        /// </summary>
        static byte[] Address (string path)
        {
            var endPoint = new UnixEndPoint (path).Serialize ();
            var address = new byte [UnixEndPoint.AddressLength];
            for (int i = 0; i < endPoint.Size; i++)
                address [i] = endPoint [i];
            return address;
        }
    }
}
