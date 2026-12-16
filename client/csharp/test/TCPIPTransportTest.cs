using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;

namespace KRPC.Client.Test
{
    [TestFixture]
    public class TCPIPTransportTest
    {
        const int Attempts = 50;

        static int HandleCount {
            get {
                using (var process = Process.GetCurrentProcess ())
                    return process.HandleCount;
            }
        }

        static void FailToConnect (TimeSpan timeout)
        {
            // No server can listen on port 0, so the connection fails at once
            Assert.Throws<SocketException> (
                () => new TCPIPTransport (IPAddress.Loopback, 0, timeout));
        }

        // Note: the handle count is always 0 on macOS
        [TestCase (true)]
        [TestCase (false)]
        public void FailedConnectClosesTheSocket (bool infinite)
        {
            var timeout = infinite ? Timeout.InfiniteTimeSpan : TimeSpan.FromSeconds (10);
            // The first attempt opens the handles the runtime keeps
            FailToConnect (timeout);
            var before = HandleCount;
            for (var i = 0; i < Attempts; i++)
                FailToConnect (timeout);
            Assert.Less (HandleCount - before, Attempts / 2);
        }
    }
}
