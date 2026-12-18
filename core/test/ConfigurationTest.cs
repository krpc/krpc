using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Server.LocalSocket;
using KRPC.Server.SerialIO;
using NUnit.Framework;
#if NET
using SerialPorts = System.IO.Ports;
#else
using SerialPorts = KRPC.IO.Ports;
#endif

namespace KRPC.Test
{
    [TestFixture]
    public class ConfigurationTest
    {
        [OneTimeSetUp]
        public void RegisterProtocols ()
        {
            Configuration.ResetProtocols ();
        }

        [Test]
        public void DefaultConfig ()
        {
            var config = new Configuration ();
            Assert.AreEqual (true, config.MainWindowVisible);
            Assert.AreEqual (true, config.AutoAcceptConnections);
        }

        [Test]
        public void RemovingAServerForgetsItIsExpanded ()
        {
            var config = new Configuration ();
            var server = config.NewServer (new KRPC.Server.TCP.Protocol ());
            config.Servers.Add (server);
            config.ExpandedServers.Add (server.Id);
            config.RemoveServer (server.Id);
            Assert.IsEmpty (config.ExpandedServers);
        }

        [Test]
        public void SetExpandedServersKeepsTheKnownServers ()
        {
            var config = new Configuration ();
            var server = config.NewServer (new KRPC.Server.TCP.Protocol ());
            config.Servers.Add (server);
            config.ExpandedServers.Add (Guid.NewGuid ());
            config.SetExpandedServers (new [] { " " + server.Id + " ", Guid.NewGuid ().ToString (), "not an id", string.Empty });
            CollectionAssert.AreEquivalent (new [] { server.Id }, config.ExpandedServers);
        }

        [Test]
        public void DefaultsAreTheBalancedPreset ()
        {
            var config = new Configuration ();
            Assert.AreEqual ("Balanced", config.CurrentPreset.Name);
        }

        [Test]
        public void ApplyAPreset ()
        {
            var config = new Configuration ();
            config.TargetFrameRate = 30;
            var callsFirst = Configuration.Presets [1];
            callsFirst.Apply (config);
            Assert.AreSame (callsFirst, config.CurrentPreset);
            Assert.IsFalse (config.AdaptiveRateControl);
            Assert.AreEqual (20000, config.MaxTimePerFrame);
            Assert.AreEqual (20000, config.MaxCallWait);
            // Without adaptive rate control, the target is left as it is
            Assert.AreEqual (30, config.TargetFrameRate);
        }

        [Test]
        public void EditingASettingLeavesThePreset ()
        {
            var config = new Configuration ();
            config.MaxCallWait = 2000;
            Assert.IsNull (config.CurrentPreset);
            config.MaxCallWait = 5000;
            config.TargetFrameRate = 30;
            Assert.IsNull (config.CurrentPreset);
        }

        [Test]
        public void DefaultServers ()
        {
            var servers = Configuration.DefaultServers ();
            Assert.AreEqual (3, servers.Count);
            Assert.AreEqual ("ProtocolBuffersOverTCP", servers [0].Protocol);
            Assert.AreEqual ("127.0.0.1", servers [0].Settings ["tcpip_address"]);
            Assert.AreEqual ("50000", servers [0].Settings ["tcpip_port"]);
            Assert.AreEqual ("ProtocolBuffersOverWebsockets", servers [1].Protocol);
            Assert.AreEqual ("127.0.0.1", servers [1].Settings ["ws_address"]);
            Assert.AreEqual ("50001", servers [1].Settings ["ws_port"]);
            Assert.AreEqual ("localhost", servers [1].Settings ["ws_allowed_origins"]);
            Assert.AreEqual ("JSONOverHTTP", servers [2].Protocol);
            Assert.AreEqual ("127.0.0.1", servers [2].Settings ["http_address"]);
            Assert.AreEqual ("50002", servers [2].Settings ["http_port"]);
            Assert.AreEqual (3, servers.Select (x => x.Id).Distinct ().Count ());
        }

        [Test]
        public void BuiltInProtocols ()
        {
            CollectionAssert.AreEqual (
                new [] { "ProtocolBuffersOverTCP", "ProtocolBuffersOverWebsockets", "ProtocolBuffersOverSerialIO",
                         "ProtocolBuffersOverLocalSocket", "JSONOverHTTP" },
                Configuration.Protocols.Select (x => x.Id));
            Assert.AreEqual ("50000", new KRPC.Server.TCP.Protocol ().Defaults () ["tcpip_port"]);
            Assert.AreEqual ("50001", new KRPC.Server.WebSockets.Protocol ().Defaults () ["ws_port"]);
            Assert.AreEqual ("50002", new KRPC.Server.HTTP.Protocol ().Defaults () ["http_port"]);
            Assert.AreEqual (LocalSocketServer.DefaultPath (), new KRPC.Server.LocalSocket.Protocol ().Defaults () ["localsocket_path"]);
            Assert.AreEqual ("9600", new KRPC.Server.SerialIO.Protocol ().Defaults () ["serialio_baud_rate"]);
            Assert.IsNull (new KRPC.Server.TCP.Protocol ().AllowedOriginsKey);
            Assert.IsFalse (new KRPC.Server.HTTP.Protocol ().ListsClients);
        }

        [Test]
        public void RegisteringAProtocolAgainReplacesIt ()
        {
            var count = Configuration.Protocols.Count;
            var protocol = new KRPC.Server.TCP.Protocol ();
            Configuration.RegisterProtocol (protocol);
            Assert.AreEqual (count, Configuration.Protocols.Count);
            Assert.AreSame (protocol, Configuration.GetProtocol ("ProtocolBuffersOverTCP"));
        }

        [KRPCProtocol]
        public sealed class ModProtocol : ProtocolDescriptor
        {
            public override string Id {
                get { return "TestModProtocol"; }
            }

            public override string DisplayName {
                get { return "Test mod protocol"; }
            }

            public override string Name {
                get { return "Test Server"; }
            }

            public override IList<Setting> Settings {
                get { return new List<Setting> (); }
            }

            public override IMessageServer Create (IDictionary<string, string> settings)
            {
                throw new NotSupportedException ();
            }
        }

        [Test]
        public void RegistrationAddsModProtocols ()
        {
            try {
                Configuration.RegisterProtocols ();
                Assert.IsInstanceOf<ModProtocol> (Configuration.GetProtocol ("TestModProtocol"));
                // A protocol registered after the settings loaded would leave its servers unavailable
                Assert.Throws<InvalidOperationException> (() => Configuration.RegisterProtocol (new KRPC.Server.TCP.Protocol ()));
            } finally {
                Configuration.ResetProtocols ();
            }
        }

        [Test]
        public void RegistrationRunsOnce ()
        {
            try {
                Configuration.RegisterProtocols ();
                var ids = Configuration.Protocols.Select (x => x.Id).ToList ();
                // The built-in protocols come first, then the mod protocols
                Assert.AreEqual (KRPC.Server.TCP.Protocol.ProtocolId, ids [0]);
                Assert.Greater (ids.IndexOf ("TestModProtocol"), ids.IndexOf (KRPC.Server.HTTP.Protocol.ProtocolId));
                Configuration.RegisterProtocols ();
                CollectionAssert.AreEqual (ids, Configuration.Protocols.Select (x => x.Id).ToList ());
            } finally {
                Configuration.ResetProtocols ();
            }
        }

        [Test]
        public void UnregisteredProtocol ()
        {
            Assert.IsNull (Configuration.GetProtocol ("NoSuchProtocol"));
            var config = new Configuration.Server { Name = "Unknown", Protocol = "NoSuchProtocol" };
            Assert.IsNull (config.Descriptor);
            Assert.Throws<InvalidOperationException> (() => config.Create ());
        }

        [TestCase ("tcpip_address", "127.0.0.1", true)]
        [TestCase ("tcpip_address", "localhost", false)]
        [TestCase ("tcpip_port", "65535", true)]
        [TestCase ("tcpip_port", "65536", false)]
        [TestCase ("tcpip_port", "-1", false)]
        public void PortProtocolSettings (string key, string value, bool valid)
        {
            Assert.AreEqual (valid, new KRPC.Server.TCP.Protocol ().GetSetting (key).IsValid (value));
        }

        [TestCase ("serialio_data_bits", "5", true)]
        [TestCase ("serialio_data_bits", "9", false)]
        [TestCase ("serialio_baud_rate", "115200", true)]
        [TestCase ("serialio_baud_rate", "fast", false)]
        [TestCase ("serialio_parity", "Odd", true)]
        [TestCase ("serialio_parity", "odd", false)]
        [TestCase ("serialio_port", "", false)]
        public void SerialProtocolSettings (string key, string value, bool valid)
        {
            Assert.AreEqual (valid, new KRPC.Server.SerialIO.Protocol ().GetSetting (key).IsValid (value));
        }

        [Test]
        public void AllowedOriginsText ()
        {
            var http = new KRPC.Server.HTTP.Protocol ();
            Assert.AreEqual ("Same origin only", http.AllowedOriginsText (new Dictionary<string, string> ()));
            var ws = new KRPC.Server.WebSockets.Protocol ();
            Assert.AreEqual ("No web pages", ws.AllowedOriginsText (new Dictionary<string, string> { { "ws_allowed_origins", "" } }));
            Assert.AreEqual ("No web pages", ws.AllowedOriginsText (new Dictionary<string, string> { { "ws_allowed_origins", "localhost:8080" } }));
            Assert.AreEqual (new AllowedOrigins ("localhost").ToString (), ws.AllowedOriginsText (new Dictionary<string, string> ()));
        }

        [Test]
        public void AllowedOriginsTextIsCachedByValue ()
        {
            var ws = new KRPC.Server.WebSockets.Protocol ();
            var any = new Dictionary<string, string> { { "ws_allowed_origins", "*" } };
            var text = ws.AllowedOriginsText (any);
            Assert.AreSame (text, ws.AllowedOriginsText (any));
            var local = ws.AllowedOriginsText (new Dictionary<string, string> { { "ws_allowed_origins", "localhost" } });
            Assert.AreNotEqual (text, local);
            Assert.AreEqual (new AllowedOrigins ("localhost").ToString (), local);
        }

        [Test]
        public void ValuesAndErrors ()
        {
            var tcp = new KRPC.Server.TCP.Protocol ();
            var settings = new Dictionary<string, string> { { "tcpip_port", "70000" }, { "other", "x" } };
            CollectionAssert.AreEquivalent (
                new Dictionary<string, string> { { "tcpip_address", "127.0.0.1" }, { "tcpip_port", "70000" } },
                tcp.Values (settings));
            CollectionAssert.AreEqual (new [] { "Port must be between 0 and 65535" }, tcp.Errors (settings));
            CollectionAssert.IsEmpty (tcp.Errors (new Dictionary<string, string> ()));
        }

        [Test]
        public void HTTPServer ()
        {
            var config = new Configuration.Server (new KRPC.Server.HTTP.Protocol ());
            Assert.AreEqual ("HTTP Server", config.Name);
            Assert.AreEqual ("127.0.0.1", config.Settings ["http_address"]);
            Assert.AreEqual ("50002", config.Settings ["http_port"]);
            var server = config.Create ();
            Assert.IsInstanceOf<KRPC.Server.HTTP.Server> (server.InnerServer);
            Assert.AreEqual ("http://127.0.0.1:50002", server.Address);
            Assert.IsTrue (((KRPC.Server.HTTP.Server)server.InnerServer).AllowedOrigins.None);
        }

        [Test]
        public void WebSocketsServerAllowedOrigins ()
        {
            var config = new Configuration.Server (new KRPC.Server.WebSockets.Protocol ());
            Assert.IsTrue (((KRPC.Server.WebSockets.Server)config.Create ().InnerServer).AllowedOrigins.Local);
            // A server saved before the setting existed allows pages from this machine
            config.Settings.Remove ("ws_allowed_origins");
            Assert.IsTrue (((KRPC.Server.WebSockets.Server)config.Create ().InnerServer).AllowedOrigins.Local);
            config.Settings ["ws_allowed_origins"] = "*";
            Assert.IsTrue (((KRPC.Server.WebSockets.Server)config.Create ().InnerServer).AllowedOrigins.Any);
        }

        [Test]
        public void HTTPServerAllowedOrigins ()
        {
            var config = new Configuration.Server (new KRPC.Server.HTTP.Protocol ());
            config.Settings ["http_allowed_origins"] = "http://localhost:8080";
            var origins = ((KRPC.Server.HTTP.Server)config.Create ().InnerServer).AllowedOrigins;
            Assert.IsTrue (origins.Allows ("http://localhost:8080"));
            // An invalid setting allows no other origin
            config.Settings ["http_allowed_origins"] = "localhost:8080";
            origins = ((KRPC.Server.HTTP.Server)config.Create ().InnerServer).AllowedOrigins;
            Assert.IsTrue (origins.None);
        }

        [Test]
        public void NewServer ()
        {
            var config = new Configuration ();
            foreach (var server in Configuration.DefaultServers ())
                config.Servers.Add (server);
            Assert.AreEqual ("Server", config.NewServer (new KRPC.Server.TCP.Protocol ()).Name);
            config.Servers.Add (config.NewServer (new KRPC.Server.TCP.Protocol ()));
            Assert.AreEqual ("Server 2", config.NewServer (new KRPC.Server.WebSockets.Protocol ()).Name);
            config.Servers.Add (config.NewServer (new KRPC.Server.TCP.Protocol ()));
            Assert.AreEqual ("Server 3", config.NewServer (new KRPC.Server.TCP.Protocol ()).Name);
        }

        [Test]
        public void NewServerName ()
        {
            var config = new Configuration ();
            Assert.AreEqual ("Server", config.NewServerName ());
            config.Servers.Add (new Configuration.Server (new KRPC.Server.TCP.Protocol ()) { Name = "Server" });
            Assert.AreEqual ("Server 2", config.NewServerName ());
            config.Servers.Add (new Configuration.Server (new KRPC.Server.TCP.Protocol ()) { Name = "Server 3" });
            Assert.AreEqual ("Server 2", config.NewServerName ());
            config.Servers.Add (new Configuration.Server (new KRPC.Server.TCP.Protocol ()) { Name = "Server 2" });
            Assert.AreEqual ("Server 4", config.NewServerName ());
        }

        [Test]
        public void ServerWithoutPortSetting ()
        {
            // A server whose settings have no port listens on its protocol's default port
            var config = new Configuration.Server (new KRPC.Server.WebSockets.Protocol ());
            config.Settings.Remove ("ws_port");
            Assert.AreEqual ("ws://127.0.0.1:50001", config.Create ().Address);
        }

        static ByteServer SerialServer (string flowControl)
        {
            var settings = new Dictionary<string, string> ();
            if (flowControl != null)
                settings ["serialio_flow_control"] = flowControl;
            return SerialServer (settings);
        }

        static ByteServer SerialServer (Dictionary<string, string> settings)
        {
            settings ["serialio_port"] = "COM1";
            var config = new Configuration.Server {
                Id = Guid.NewGuid (),
                Name = "Serial",
                Protocol = KRPC.Server.SerialIO.Protocol.ProtocolId,
                Settings = settings
            };
            var server = config.Create ();
            return (ByteServer)((KRPC.Server.SerialIO.Server)server.InnerServer).InnerServer;
        }

        [Test]
        public void SerialFlowControl ()
        {
            Assert.AreEqual (SerialPorts.Handshake.None, SerialServer ((string)null).FlowControl);
            Assert.AreEqual (SerialPorts.Handshake.None, SerialServer ("None").FlowControl);
            Assert.AreEqual (SerialPorts.Handshake.RequestToSend, SerialServer ("RequestToSend").FlowControl);
        }

        // XON/XOFF bytes would collide with the binary messages, and "2" is the number of
        // RequestToSend, which the server window would show and save as None
        [TestCase ("serialio_flow_control", "XOnXOff")]
        [TestCase ("serialio_flow_control", "RequestToSendXOnXOff")]
        [TestCase ("serialio_flow_control", "Unknown")]
        [TestCase ("serialio_flow_control", "2")]
        [TestCase ("serialio_parity", "7")]
        [TestCase ("serialio_stop_bits", "Three")]
        [TestCase ("serialio_stop_bits", "None")]
        [TestCase ("serialio_baud_rate", "0")]
        [TestCase ("serialio_baud_rate", "4294967295")]
        [TestCase ("serialio_data_bits", "9")]
        public void SerialSettingInvalid (string key, string value)
        {
            var settings = new Dictionary<string, string> { { key, value } };
            Assert.Throws<ServerException> (() => SerialServer (settings));
        }

        [Test]
        public void SerialServerRejectsXOnXOff ()
        {
            Assert.Throws<ArgumentException> (() => new ByteServer (
                "COM1", 9600, 8, SerialPorts.Parity.None, SerialPorts.StopBits.One, SerialPorts.Handshake.XOnXOff));
        }
    }
}
