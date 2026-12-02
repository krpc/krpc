using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Settings;
using KRPC.Utils;
using Moq;
using NUnit.Framework;

namespace KRPC.Test
{
    [TestFixture]
    public class CoreTest
    {
        // A server whose running state is driven by the test, so that stopping it
        // can be simulated without any network activity.
        sealed class TestServer
        {
            readonly Mock<IMessageServer> messageServer = new Mock<IMessageServer> ();
            bool running;

            public TestServer (bool failsToStart = false)
            {
                messageServer.SetupGet (x => x.Running).Returns (() => running);
                if (failsToStart)
                    messageServer.Setup (x => x.Start ()).Throws (new ServerException ("address in use"));
                else
                    messageServer.Setup (x => x.Start ()).Callback (() => {
                        running = true;
                        messageServer.Raise (x => x.OnStarted += null, EventArgs.Empty);
                    });
                messageServer.Setup (x => x.Stop ()).Callback (() => {
                    running = false;
                    messageServer.Raise (x => x.OnStopped += null, EventArgs.Empty);
                });
                Server = new KRPC.Server.Server (
                    Guid.NewGuid (), KRPC.Server.TCP.Protocol.ProtocolId, "TestServer",
                    messageServer.Object);
            }

            public KRPC.Server.Server Server { get; private set; }

            public ClientConnectionRequest RequestConnection (IClient<IMessageStream> client)
            {
                var args = new ClientRequestingConnectionEventArgs<IMessageStream> (client);
                messageServer.Raise (x => x.OnClientRequestingConnection += null, args);
                return args.Request;
            }
        }

        [TestCase (true)]
        [TestCase (false)]
        public void AutoAcceptConnectionsAllowsAClientWithoutRaisingTheEvent (bool autoAccept)
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var config = core.Configuration;
            var server = new TestServer ();
            var raised = 0;
            EventHandler<ClientRequestingConnectionEventArgs> handler = (s, e) => raised++;
            config.AutoAcceptConnections = autoAccept;
            core.Add (server.Server);
            core.OnClientRequestingConnection += handler;
            try {
                var request = server.RequestConnection (new ScriptedClient (0, 0));
                Assert.AreEqual (autoAccept, request.ShouldAllow);
                Assert.AreEqual (autoAccept ? 0 : 1, raised);
            } finally {
                core.OnClientRequestingConnection -= handler;
                core.Remove (server.Server.Id);
            }
        }

        [TestCase (2ul, 5ul, 3ul)]
        [TestCase (5ul, 5ul, 0ul)]
        [TestCase (5ul, 2ul, 0ul)]
        public void IncreaseIsZeroWhenTheCountWentDown (ulong start, ulong end, ulong increase)
        {
            Assert.AreEqual (increase, Core.Increase (start, end));
        }

        [Test]
        public void StartAllStartsTheServersAfterOneThatFails ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var first = new TestServer ().Server;
            var failing = new TestServer (true).Server;
            var last = new TestServer ().Server;
            failing.Name = "Failing";
            core.Add (first);
            core.Add (failing);
            core.Add (last);
            try {
                Assert.IsFalse (core.StartAll ());
                Assert.AreEqual (new [] { "address in use" }, core.Errors [failing.Id].ToArray ());
                Assert.IsTrue (first.Running);
                Assert.IsFalse (failing.Running);
                Assert.IsTrue (last.Running);
            } finally {
                core.StopAll ();
                core.Remove (first.Id);
                core.Remove (failing.Id);
                core.Remove (last.Id);
            }
        }

        const string SharedSettingsText =
            ", debugLogging = False, autoStartServers = True, autoAcceptConnections = True" +
            ", pauseServerWithGame = False, verboseErrors = True, adaptiveRateControl = True" +
            ", targetFrameRate = 60, maxTimePerFrame = 10000, maxCallWait = 5000" +
            ", tickHoldTimeout = 1000000";

        static string SettingsText (ProtocolDescriptor protocol, IDictionary<string, string> settings = null)
        {
            var server = protocol.Create (settings ?? new Dictionary<string, string> ());
            return new Core (new SettingsStore (new Configuration ())).SettingsText (new KRPC.Server.Server (Guid.NewGuid (), protocol.Id, "Server", server));
        }

        [Test]
        public void SettingsTextNamesEachServersSettings ()
        {
            var level = Logger.Level;
            Logger.Level = Logger.Severity.Info;
            try {
                Assert.AreEqual (
                    "protocol = ProtocolBuffersOverTCP, address = 127.0.0.1:50000" + SharedSettingsText,
                    SettingsText (new KRPC.Server.TCP.Protocol ()));
                Assert.AreEqual (
                    "protocol = ProtocolBuffersOverSerialIO, address = COM1, serialio_baud_rate = 9600" +
                    ", serialio_data_bits = 8, serialio_parity = None, serialio_stop_bits = One" +
                    ", serialio_flow_control = RequestToSend" + SharedSettingsText,
                    SettingsText (new KRPC.Server.SerialIO.Protocol (), new Dictionary<string, string> {
                        { "serialio_port", "COM1" }, { "serialio_flow_control", "RequestToSend" } }));
                Assert.AreEqual (
                    "protocol = JSONOverHTTP, address = http://127.0.0.1:50003, http_allowed_origins = " +
                    SharedSettingsText,
                    SettingsText (new KRPC.Server.HTTP.Protocol ()));
                Assert.AreEqual (
                    "protocol = ProtocolBuffersOverWebsockets, address = ws://127.0.0.1:50001" +
                    ", ws_allowed_origins = localhost, http://a.example, http://b.example" + SharedSettingsText,
                    SettingsText (new KRPC.Server.WebSockets.Protocol (), new Dictionary<string, string> {
                        { "ws_allowed_origins", "http://b.example, localhost, http://a.example" } }));
            } finally {
                Logger.Level = level;
            }
        }

        [Test]
        public void LoadServersReplacesTheServers ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var config = core.Configuration;
            var old = new TestServer ().Server;
            var loaded = new Configuration.Server (new KRPC.Server.TCP.Protocol ());
            core.Add (old);
            config.Servers.Clear ();
            config.Servers.Add (loaded);
            try {
                old.Start ();
                core.LoadServers ();
                Assert.IsFalse (old.Running);
                CollectionAssert.AreEqual (new [] { loaded.Id }, core.Servers.Select (x => x.Id));
                Assert.IsFalse (core.Servers [0].Running);
            } finally {
                foreach (var server in core.Servers.ToList ())
                    core.Remove (server.Id);
            }
        }

        [Test]
        public void TooFewCallsHaveNoCallRateLimit ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            core.ClearStats ();
            Assert.AreEqual (CallRateLimit.None, core.CallRateLimit);
        }

        [Test]
        public void TheObjectStoreOutlivesAServerThatStops ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var first = new TestServer ().Server;
            var second = new TestServer ().Server;
            core.Add (first);
            core.Add (second);
            try {
                first.Start ();
                second.Start ();
                var obj = new object ();
                var id = ObjectStore.Instance.AddInstance (obj);

                first.Stop ();
                Assert.AreSame (obj, ObjectStore.Instance.GetInstance (id));

                second.Stop ();
                Assert.Throws<ArgumentException> (() => ObjectStore.Instance.GetInstance (id));
            } finally {
                core.Remove (first.Id);
                core.Remove (second.Id);
            }
        }

        [Test]
        public void AnUnknownProcedureLoggedAtDebugGetsAnError ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var config = core.Configuration;
            var enabled = Logger.Enabled;
            var level = Logger.Level;
            var writer = Logger.Writer;
            config.MaxCallWait = 0;
            Logger.Enabled = true;
            Logger.Level = Logger.Severity.Debug;
            Logger.Writer = (message, severity) => { };
            PinnedUpdateTime.Pin (config);
            var client = new ScriptedClient (0, 0, "NoSuchProcedure");
            core.ClientConnected (client);
            try {
                core.Update ();
                Assert.IsNull (client.DisconnectedWith);
                Assert.AreEqual (1, client.Written.Count);
                Assert.IsTrue (client.Written [0].Results [0].HasError);
            } finally {
                core.ClientDisconnected (client);
                Logger.Enabled = enabled;
                Logger.Level = level;
                Logger.Writer = writer;
            }
        }

        [Test]
        public void AdaptiveRateControlKeepsTheConfiguredMaxTimePerFrame ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var config = core.Configuration;
            config.MaxCallWait = 0;
            config.AdaptiveRateControl = true;
            config.MaxTimePerFrame = 5000;
            Assert.AreEqual (0.005f, core.BudgetPerFrame);
            core.Update ();
            Assert.AreEqual (5000, config.MaxTimePerFrame);

            // A change to the settings restarts the budget from the maximum
            config.MaxTimePerFrame = 2000;
            Assert.AreEqual (0.002f, core.BudgetPerFrame);
            config.AdaptiveRateControl = false;
            Assert.AreEqual (0.002f, core.BudgetPerFrame);
            core.Update ();
            Assert.AreEqual (0.002f, core.BudgetPerFrame);

            // At most one second
            config.MaxTimePerFrame = 5000000;
            Assert.AreEqual (1f, core.BudgetPerFrame);
        }

        [Test]
        public void AStartFailureIsTheServersError ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var failing = new TestServer (true).Server;
            core.Add (failing);
            core.Start (failing);
            core.Start (failing);
            Assert.AreEqual (new [] { "address in use" }, core.Errors [failing.Id].ToArray ());
        }

        [Test]
        public void StartStopAndRemoveClearTheServersErrors ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var server = new TestServer ().Server;
            core.Add (server);
            core.Errors.Set (server.Id, new [] { "save failed" });
            core.Start (server);
            CollectionAssert.IsEmpty (core.Errors [server.Id]);
            core.Errors.Set (server.Id, new [] { "save failed" });
            core.Stop (server);
            CollectionAssert.IsEmpty (core.Errors [server.Id]);
            core.Errors.Set (server.Id, new [] { "save failed" });
            core.Remove (server.Id);
            CollectionAssert.IsEmpty (core.Errors [server.Id]);
        }

        [Test]
        public void EnteringAGameAutoStartsTheServers ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var server = new TestServer ().Server;
            core.Add (server);
            Assert.IsFalse (core.InGame);
            core.SetInGame (true);
            Assert.IsTrue (core.InGame);
            Assert.IsTrue (server.Running);
            // A scene change within the game starts nothing
            core.Stop (server);
            core.SetInGame (true);
            Assert.IsFalse (server.Running);
            // A save load starts the servers again
            core.GameLoaded ();
            Assert.IsTrue (server.Running);
            core.SetInGame (false);
            Assert.IsFalse (core.InGame);
            Assert.IsFalse (server.Running);
        }

        [Test]
        public void EnteringAGameWithoutAutoStart ()
        {
            var core = new Core (new SettingsStore (new Configuration { AutoStartServers = false }));
            var server = new TestServer ().Server;
            core.Add (server);
            core.SetInGame (true);
            Assert.IsFalse (server.Running);
        }

        [Test]
        public void DisposeStopsTheServers ()
        {
            var core = new Core (new SettingsStore (new Configuration ()));
            var server = new TestServer ().Server;
            core.Add (server);
            core.Start (server);
            core.Dispose ();
            Assert.IsFalse (server.Running);
            Assert.IsNull (Core.Instance);
        }
    }
}
