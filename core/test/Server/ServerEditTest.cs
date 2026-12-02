using System.Collections.Generic;
using KRPC.Server;
using NUnit.Framework;

namespace KRPC.Test.Server
{
    [TestFixture]
    public class ServerEditTest
    {
        KRPC.Server.TCP.Protocol tcp;
        Setting address;
        Setting port;

        [OneTimeSetUp]
        public void RegisterProtocols ()
        {
            Configuration.ResetProtocols ();
            tcp = (KRPC.Server.TCP.Protocol)Configuration.GetProtocol (KRPC.Server.TCP.Protocol.ProtocolId);
            address = tcp.GetSetting ("tcpip_address");
            port = tcp.GetSetting ("tcpip_port");
        }

        [Test]
        public void CopiesTheServer ()
        {
            var server = new Configuration.Server (tcp) { Name = "Server" };
            var edit = new ServerEdit (server);
            Assert.AreEqual (server.Id, edit.Id);
            Assert.AreEqual ("Server", edit.Name);
            Assert.AreSame (tcp, edit.Protocol);
            Assert.AreEqual ("50000", edit.Value (port));
            edit.SetValue (port, "1234");
            Assert.AreEqual ("1234", edit.Value (port));
            Assert.AreEqual ("50000", server.Settings ["tcpip_port"]);
        }

        [Test]
        public void MissingSettingTakesItsDefault ()
        {
            var server = new Configuration.Server (tcp);
            server.Settings.Remove ("tcpip_port");
            var edit = new ServerEdit (server);
            Assert.AreEqual ("50000", edit.Value (port));
        }

        [Test]
        public void ListedAddress ()
        {
            var edit = new ServerEdit (new Configuration.Server (tcp));
            Assert.AreEqual (0, edit.SelectedAddress (address));
            Assert.IsFalse (edit.SelectAddress (address, 1));
            Assert.AreEqual ("0.0.0.0", edit.Value (address));
            Assert.AreEqual (1, edit.SelectedAddress (address));
        }

        [Test]
        public void ManualAddress ()
        {
            var edit = new ServerEdit (new Configuration.Server (tcp));
            var manual = edit.AddressChoices.Manual;
            Assert.IsTrue (edit.SelectAddress (address, manual));
            Assert.AreEqual ("127.0.0.1", edit.Value (address));
            // An address entered by hand stays manual, even one that is listed
            Assert.AreEqual (manual, edit.SelectedAddress (address));
            edit.SetValue (address, "192.0.2.1");
            Assert.AreEqual (manual, edit.SelectedAddress (address));
            Assert.IsFalse (edit.SelectAddress (address, 0));
            Assert.AreEqual ("127.0.0.1", edit.Value (address));
            Assert.AreEqual (0, edit.SelectedAddress (address));
        }

        [Test]
        public void UnlistedAddressIsManual ()
        {
            var server = new Configuration.Server (tcp);
            server.Settings ["tcpip_address"] = "192.0.2.1";
            var edit = new ServerEdit (server);
            Assert.AreEqual (edit.AddressChoices.Manual, edit.SelectedAddress (address));
        }

        [Test]
        public void SaveWithASettingThatIsNotValid ()
        {
            var edit = new ServerEdit (new Configuration.Server (tcp));
            Assert.IsTrue (edit.Valid);
            Assert.IsNull (edit.ErrorText (port));
            edit.SetValue (port, "70000");
            Assert.IsFalse (edit.Valid);
            Assert.AreEqual ("Port must be between 0 and 65535", edit.ErrorText (port));
            Assert.IsNull (edit.Save ());
        }

        [Test]
        public void Save ()
        {
            var server = new Configuration.Server (tcp);
            server.Settings.Remove ("tcpip_port");
            server.Settings ["other"] = "x";
            var edit = new ServerEdit (server);
            edit.Name = "Renamed";
            edit.SetValue (address, "0.0.0.0");
            var saved = edit.Save ();
            Assert.AreEqual (server.Id, saved.Id);
            Assert.AreEqual ("Renamed", saved.Name);
            Assert.AreEqual (KRPC.Server.TCP.Protocol.ProtocolId, saved.Protocol);
            CollectionAssert.AreEquivalent (
                new Dictionary<string, string> { { "tcpip_address", "0.0.0.0" }, { "tcpip_port", "50000" } },
                saved.Settings);
        }

        [Test]
        public void ChoiceAndValidity ()
        {
            var flowControl = Setting.Choice ("flow", "Flow control", "None", new [] { "None", "RequestToSend" });
            var edit = new ServerEdit (new Configuration.Server (tcp));
            Assert.AreEqual (0, edit.SelectedOption (flowControl));
            edit.SelectOption (flowControl, 1);
            Assert.AreEqual ("RequestToSend", edit.Value (flowControl));
            Assert.AreEqual (1, edit.SelectedOption (flowControl));
            Assert.IsNull (edit.ErrorText (port));
            edit.SetValue (port, "99999");
            Assert.IsNotNull (edit.ErrorText (port));
        }

        [Test]
        public void IntegerIsCutToItsLengthAndKeepsOtherCharacters ()
        {
            var edit = new ServerEdit (new Configuration.Server (tcp));
            edit.SetValue (port, "1.2345678");
            Assert.AreEqual ("1.234", edit.Value (port));
            Assert.IsNotNull (edit.ErrorText (port));
        }
    }
}
