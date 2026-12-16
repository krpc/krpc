using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace KRPC.Client
{
    /// <summary>
    /// A transport to a server over TCP/IP.
    /// </summary>
    sealed class TCPIPTransport : Transport
    {
        /// <summary>
        /// Connect. An infinite timeout waits for as long as the operating system does. Throws a
        /// SocketException if the connection fails.
        /// </summary>
        public TCPIPTransport (IPAddress address, int port, TimeSpan timeout)
            : base (Connect (
                new Socket (address.AddressFamily, SocketType.Stream, ProtocolType.Tcp),
                socket => Open (socket, address, port, timeout)))
        {
        }

        static void Open (Socket socket, IPAddress address, int port, TimeSpan timeout)
        {
            if (timeout == Timeout.InfiniteTimeSpan) {
                socket.Connect (address, port);
            } else {
                // A network that drops a connection attempt instead of refusing it leaves the
                // client waiting, so bound the wait where one was asked for.
                var pending = socket.BeginConnect (address, port, null, null);
                using (var wait = pending.AsyncWaitHandle) {
                    if (!wait.WaitOne (timeout))
                        throw new SocketException ((int)SocketError.TimedOut);
                    socket.EndConnect (pending);
                }
            }
            // A message is sent as soon as it is written, so waiting for more data to coalesce
            // with can only add latency
            socket.NoDelay = true;
        }
    }
}
