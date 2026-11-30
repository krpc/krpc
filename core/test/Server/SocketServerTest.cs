using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using KRPC.Server;
using NUnit.Framework;

namespace KRPC.Test.Server
{
    [TestFixture]
    public class SocketServerTest
    {
        // A server on a loopback port whose first accept fails, as for a client that resets as
        // it connects
        sealed class FailingFirstAccept : SocketServer
        {
            internal Socket Listener;
            bool failed;

            public FailingFirstAccept () : base ("FailingFirstAccept")
            {
            }

            protected override Socket Listen ()
            {
                Listener = new Socket (AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                Listener.Bind (new IPEndPoint (IPAddress.Loopback, 0));
                Listener.Listen (4);
                return Listener;
            }

            internal override SocketClient Accepted (Socket socket)
            {
                if (!failed) {
                    failed = true;
                    throw new SocketException ((int)SocketError.ConnectionReset);
                }
                return new SocketClient (socket, "address");
            }

            public int Port {
                get { return ((IPEndPoint)Listener.LocalEndPoint).Port; }
            }

            public override string Address {
                get { return string.Empty; }
            }

            public override string Info {
                get { return string.Empty; }
            }
        }

        static void UpdateUntil (IServer<IByteStream> server, Func<bool> predicate)
        {
            for (int i = 0; i < 100; i++) {
                server.Update ();
                if (predicate ())
                    return;
                Thread.Sleep (10);
            }
            Assert.Fail ("Timed out");
        }

        [Test]
        public void AcceptsClientsAfterAFailedAccept ()
        {
            var server = new FailingFirstAccept ();
            server.Start ();
            try {
                using (var first = new TcpClient ())
                using (var second = new TcpClient ()) {
                    first.Connect (IPAddress.Loopback, server.Port);
                    second.Connect (IPAddress.Loopback, server.Port);
                    UpdateUntil (server, () => server.Clients.Count () == 1);
                    Assert.IsTrue (server.Running);
                }
            } finally {
                server.Stop ();
            }
        }

        [Test]
        public void StopsWhenTheListenerFails ()
        {
            var server = new FailingFirstAccept ();
            var stopped = false;
            server.OnStopped += (s, e) => stopped = true;
            server.Start ();
            // Closing the socket ends the listener's accept with no stop requested
            server.Listener.Close ();
            UpdateUntil (server, () => !server.Running);
            Assert.IsTrue (stopped);
        }
    }
}
