using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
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
            var core = Core.Instance;
            var config = Configuration.Instance;
            var saved = config.AutoAcceptConnections;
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
                config.AutoAcceptConnections = saved;
            }
        }

        [Test]
        public void StartAllStartsTheServersAfterOneThatFails ()
        {
            var core = Core.Instance;
            var first = new TestServer ().Server;
            var failing = new TestServer (true).Server;
            var last = new TestServer ().Server;
            failing.Name = "Failing";
            core.Add (first);
            core.Add (failing);
            core.Add (last);
            try {
                var failures = core.StartAll ();
                Assert.AreEqual (1, failures.Count);
                Assert.AreSame (failing, failures [0].Key);
                Assert.AreEqual ("address in use", failures [0].Value.Message);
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
            return Core.SettingsText (new KRPC.Server.Server (Guid.NewGuid (), protocol.Id, "Server", server));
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
            var core = Core.Instance;
            var config = Configuration.Instance;
            var saved = config.Servers.ToList ();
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
                config.Servers.Clear ();
                foreach (var server in saved)
                    config.Servers.Add (server);
            }
        }

        [Test]
        public void TooFewCallsHaveNoCallRateLimit ()
        {
            var core = Core.Instance;
            core.ClearStats ();
            Assert.AreEqual (CallRateLimit.None, core.CallRateLimit);
        }

        [Test]
        public void TheObjectStoreOutlivesAServerThatStops ()
        {
            var core = Core.Instance;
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
            var core = Core.Instance;
            var config = Configuration.Instance;
            var maxCallWait = config.MaxCallWait;
            var enabled = Logger.Enabled;
            var level = Logger.Level;
            var writer = Logger.Writer;
            config.MaxCallWait = 0;
            Logger.Enabled = true;
            Logger.Level = Logger.Severity.Debug;
            Logger.Writer = (message, severity) => { };
            var updateTime = new PinnedUpdateTime ();
            var client = new ScriptedClient (0, 0, "NoSuchProcedure");
            core.ClientConnected (client);
            try {
                core.Update ();
                Assert.IsNull (client.DisconnectedWith);
                Assert.AreEqual (1, client.Written.Count);
                Assert.IsTrue (client.Written [0].Results [0].HasError);
            } finally {
                core.ClientDisconnected (client);
                updateTime.Restore ();
                config.MaxCallWait = maxCallWait;
                Logger.Enabled = enabled;
                Logger.Level = level;
                Logger.Writer = writer;
            }
        }

        [Test]
        public void AdaptiveRateControlKeepsTheConfiguredMaxTimePerFrame ()
        {
            var core = Core.Instance;
            var config = Configuration.Instance;
            var maxCallWait = config.MaxCallWait;
            var maxTimePerFrame = config.MaxTimePerFrame;
            var adaptiveRateControl = config.AdaptiveRateControl;
            config.MaxCallWait = 0;
            config.AdaptiveRateControl = true;
            config.MaxTimePerFrame = 5000;
            try {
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
            } finally {
                config.MaxCallWait = maxCallWait;
                config.MaxTimePerFrame = maxTimePerFrame;
                config.AdaptiveRateControl = adaptiveRateControl;
            }
        }
    }
}
