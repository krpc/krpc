using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KRPC.Server;
using KRPC.Settings;
using KRPC.Test.Settings;
using KRPC.UI;
using Moq;
using NUnit.Framework;

namespace KRPC.Test.UI
{
    [TestFixture]
    public class ServerWindowTest
    {
        // Records the prompts the view opens
        sealed class TestView : IPromptView
        {
            public readonly List<Prompt> Opened = new List<Prompt> ();

            public void Open (Prompt prompt)
            {
                Opened.Add (prompt);
            }

            public void Close (Prompt prompt)
            {
            }
        }

        string directory;
        TestSettingsFormat format;
        Core core;
        ServerWindow window;
        TestView view;

        [SetUp]
        public void SetUp ()
        {
            Configuration.ResetProtocols ();
            directory = Path.Combine (Path.GetTempPath (), Path.GetRandomFileName ());
            Directory.CreateDirectory (directory);
            format = new TestSettingsFormat ();
            core = new Core (new SettingsStore (Path.Combine (directory, "settings.cfg"), format));
            core.Version = "1.2.3";
            view = new TestView ();
            core.Prompts.View = view;
            window = core.ServerWindow;
            window.Update ();
        }

        [TearDown]
        public void TearDown ()
        {
            core.Dispose ();
            Directory.Delete (directory, true);
        }

        // Replace the first server with one that runs without a socket, or fails to start
        KRPC.Server.Server ReplaceFirst (bool failsToStart, Mock<IClient<IMessageStream>> client = null)
        {
            var running = false;
            var inner = new Mock<IMessageServer> ();
            inner.SetupGet (x => x.Running).Returns (() => running);
            inner.SetupGet (x => x.Address).Returns ("127.0.0.1:50000");
            inner.SetupGet (x => x.Info).Returns ("Local clients only");
            inner.SetupGet (x => x.Clients).Returns (() => client == null ? new IClient<IMessageStream> [0] : new [] { client.Object });
            if (failsToStart)
                inner.Setup (x => x.Start ()).Throws (new ServerException ("address in use"));
            else
                inner.Setup (x => x.Start ()).Callback (() => running = true);
            inner.Setup (x => x.Stop ()).Callback (() => running = false);
            var saved = core.Configuration.Servers [0];
            var server = new KRPC.Server.Server (saved.Id, saved.Protocol, saved.Name, inner.Object);
            core.Replace (server);
            window.Update ();
            return server;
        }

        [Test]
        public void TitleHasTheVersion ()
        {
            Assert.AreEqual ("kRPC v1.2.3", window.Title);
        }

        [Test]
        public void RowsFollowTheSettings ()
        {
            Assert.AreEqual (new [] { "TCP/IP Server", "WebSockets Server", "HTTP Server" }, window.Rows.Select (x => x.Name).ToArray ());
            Assert.AreEqual ("Start all servers", window.StartAllText);
            var row = window.Rows [0];
            Assert.AreEqual (ServerStatus.Stopped, row.Status);
            Assert.AreEqual (new [] { "Protocol", "Address", null }, row.Details.Select (x => x.Key).ToArray ());
            Assert.AreEqual ("Server not running", row.NoClients);
            Assert.IsNull (row.ClientsText);
        }

        [Test]
        public void AddServerOpensItsEditForm ()
        {
            window.AddServer ();
            window.Update ();
            Assert.AreEqual (4, window.Rows.Count);
            Assert.IsTrue (window.Rows [3].Expanded);
            Assert.IsTrue (window.Rows [3].Editing);
        }

        [Test]
        public void CancelRemovesAServerJustAdded ()
        {
            window.AddServer ();
            window.Update ();
            var id = window.Rows [3].Id;
            window.Rows [3].Cancel ();
            window.Update ();
            Assert.AreEqual (3, window.Rows.Count);
            Assert.IsFalse (core.Servers.Any (x => x.Id == id));
            Assert.IsFalse (core.Settings.Configuration.Servers.Any (x => x.Id == id));
        }

        [Test]
        public void CancelKeepsAServerAddedAndSaved ()
        {
            window.AddServer ();
            window.Update ();
            var row = window.Rows [3];
            row.EditOrSave ();
            row.EditOrSave ();
            row.Cancel ();
            window.Update ();
            Assert.AreEqual (4, window.Rows.Count);
        }

        [Test]
        public void MoveServerReordersAndSaves ()
        {
            window.AddServer ();
            window.Rows [3].Edit.Name = "Third";
            window.Rows [3].EditOrSave ();
            window.MoveServer (3, 0);
            Assert.AreEqual (new [] { "Third", "TCP/IP Server", "WebSockets Server", "HTTP Server" }, window.Rows.Select (x => x.Name).ToArray ());
            window.MoveServer (0, 1);
            Assert.AreEqual (new [] { "TCP/IP Server", "Third", "WebSockets Server", "HTTP Server" }, window.Rows.Select (x => x.Name).ToArray ());
            Assert.AreEqual (new [] { "TCP/IP Server", "Third", "WebSockets Server", "HTTP Server" },
                format.Saved.Tables ["servers"].Select (x => x.Values ["name"]).ToArray ());
        }

        [Test]
        public void RemoveDropsTheRow ()
        {
            var id = window.Rows [0].Id;
            window.Rows [0].Remove ();
            window.Update ();
            Assert.AreEqual (2, window.Rows.Count);
            Assert.IsFalse (core.Servers.Any (x => x.Id == id));
        }

        [Test]
        public void AFailedStartIsTheRowsError ()
        {
            ReplaceFirst (true);
            var row = window.Rows [0];
            row.StartOrStop ();
            Assert.AreEqual (new [] { "address in use" }, row.Errors.ToArray ());
        }

        [Test]
        public void ServersStartOnlyWhileAGameIsLoaded ()
        {
            var row = window.Rows [0];
            Assert.IsFalse (window.StartAllEnabled);
            Assert.IsFalse (row.StartStopEnabled);
            core.GameLoaded ();
            Assert.IsTrue (window.StartAllEnabled);
            Assert.IsTrue (row.StartStopEnabled);
        }

        [Test]
        public void EditClearsTheErrorsAndExpands ()
        {
            var row = window.Rows [0];
            row.Expanded = false;
            core.Errors.Set (row.Id, new [] { "error" });
            row.EditOrSave ();
            Assert.IsTrue (row.Editing);
            Assert.IsTrue (row.Expanded);
            CollectionAssert.IsEmpty (row.Errors);
            Assert.AreEqual ("Save", row.EditSaveText);
            Assert.IsFalse (row.StartStopEnabled);
            Assert.IsFalse (row.RemoveEnabled);
            Assert.IsFalse (window.StartAllEnabled);
            row.Expanded = false;
            Assert.IsTrue (row.Expanded);
        }

        [Test]
        public void SaveIsDisabledWhileASettingIsNotValid ()
        {
            var row = window.Rows [0];
            row.EditOrSave ();
            var port = row.Edit.Protocol.Settings.First (x => x.Kind == SettingKind.Integer);
            row.Edit.SetValue (port, "99999");
            Assert.IsFalse (row.EditSaveEnabled);
            row.EditOrSave ();
            Assert.IsTrue (row.Editing);
            CollectionAssert.IsEmpty (row.Errors);
            row.Edit.SetValue (port, "50000");
            Assert.IsTrue (row.EditSaveEnabled);
            row.Cancel ();
            Assert.IsFalse (row.Editing);
            Assert.AreEqual (3, window.Rows.Count);
        }

        [Test]
        public void SaveReplacesTheServer ()
        {
            var row = window.Rows [0];
            row.EditOrSave ();
            row.Edit.Name = "Renamed";
            row.EditOrSave ();
            window.Update ();
            Assert.IsFalse (row.Editing);
            Assert.AreEqual ("Renamed", row.Name);
            Assert.AreEqual ("Renamed", core.Servers.First (x => x.Id == row.Id).Name);
        }

        [Test]
        public void DisconnectAsksOnceAtATime ()
        {
            var client = new Mock<IClient<IMessageStream>> ();
            client.Setup (x => x.Name).Returns ("Client");
            client.Setup (x => x.Address).Returns ("127.0.0.1");
            client.Setup (x => x.Guid).Returns (Guid.NewGuid ());
            ReplaceFirst (false, client).Start ();
            window.Update ();
            var row = window.Rows [0];
            Assert.AreEqual ("1 client", row.ClientsText);
            Assert.AreEqual ("Client @ 127.0.0.1", row.Clients [0].Description);
            row.Clients [0].Disconnect ();
            row.Clients [0].Disconnect ();
            Assert.AreEqual (1, view.Opened.Count);
            var prompt = view.Opened [0];
            Assert.AreEqual ("Are you sure you want to disconnect 'Client' at address 127.0.0.1?", prompt.Message);
            prompt.Answers [1].Choose ();
            client.Verify (x => x.Close (), Times.Once ());
            Assert.IsFalse (core.Configuration.ConfirmRemoveClient);
            // No longer asked
            row.Clients [0].Disconnect ();
            Assert.AreEqual (1, view.Opened.Count);
            client.Verify (x => x.Close (), Times.Exactly (2));
        }

        [Test]
        public void ADisconnectPromptClosesWhenItsClientLeaves ()
        {
            var connected = true;
            var client = new Mock<IClient<IMessageStream>> ();
            client.Setup (x => x.Name).Returns (string.Empty);
            client.Setup (x => x.Address).Returns ("127.0.0.1");
            client.Setup (x => x.Guid).Returns (Guid.NewGuid ());
            client.Setup (x => x.Connected).Returns (() => connected);
            ReplaceFirst (false, client).Start ();
            window.Update ();
            window.Rows [0].Clients [0].Disconnect ();
            var prompt = view.Opened [0];
            Assert.AreEqual ("Are you sure you want to disconnect the client at address 127.0.0.1?", prompt.Message);
            core.Prompts.Update ();
            Assert.IsTrue (prompt.Open);
            connected = false;
            core.Prompts.Update ();
            Assert.IsFalse (prompt.Open);
        }

        [Test]
        public void NumberFieldReportsTheRange ()
        {
            var row = window.Settings.Rows.First (x => x.Id == "target_frame_rate");
            row.Text = "10";
            Assert.AreEqual (10, core.Configuration.TargetFrameRate);
            Assert.IsNull (row.ErrorText);
            row.Text = "1.5";
            Assert.AreEqual ("1.5", row.Text);
            Assert.AreEqual (10, core.Configuration.TargetFrameRate);
            Assert.IsNotNull (row.ErrorText);
            row.Text = "0";
            Assert.AreEqual (10, core.Configuration.TargetFrameRate);
            Assert.AreEqual ("Target frame rate must be a whole number from " + Configuration.TargetFrameRateMin +
                " to " + Configuration.TargetFrameRateMax, row.ErrorText);
            Assert.AreEqual ("fps", row.Unit);
        }

        [Test]
        public void TheTargetFrameRateAppliesWithAdaptiveRateControl ()
        {
            var adaptive = window.Settings.Rows.First (x => x.Id == "adaptive_rate_control");
            var target = window.Settings.Rows.First (x => x.Id == "target_frame_rate");
            var preset = window.Settings.Rows.First (x => x.Id == "preset");
            preset.Selected = preset.Options.Count - 1;
            adaptive.Value = false;
            Assert.IsFalse (target.Enabled);
            adaptive.Value = true;
            Assert.IsTrue (target.Enabled);
        }

        [Test]
        public void APresetSetsTheRateFields ()
        {
            var preset = window.Settings.Rows.First (x => x.Id == "preset");
            var maxCallWait = window.Settings.Rows.First (x => x.Id == "max_call_wait");
            var chosen = Configuration.Presets.Count - 1;
            preset.Selected = chosen;
            Assert.AreEqual (chosen, preset.Selected);
            Assert.AreEqual (core.Configuration.MaxCallWait.ToString (System.Globalization.CultureInfo.InvariantCulture), maxCallWait.Text);
            maxCallWait.Text = "12345";
            Assert.AreEqual (preset.Options.Count - 1, preset.Selected);
        }

        [Test]
        public void TheRateFieldsChangeOnlyWithTheCustomPreset ()
        {
            var preset = window.Settings.Rows.First (x => x.Id == "preset");
            var maxCallWait = window.Settings.Rows.First (x => x.Id == "max_call_wait");
            var custom = preset.Options.Count - 1;
            Assert.AreNotEqual (custom, preset.Selected);
            Assert.IsFalse (maxCallWait.Enabled);
            preset.Selected = custom;
            Assert.AreEqual (custom, preset.Selected);
            Assert.IsTrue (maxCallWait.Enabled);
            preset.Selected = 0;
            Assert.AreEqual (0, preset.Selected);
            Assert.IsFalse (maxCallWait.Enabled);
        }

        [Test]
        public void APresetLeavesTheOtherFields ()
        {
            var preset = window.Settings.Rows.First (x => x.Id == "preset");
            var tickHoldTimeout = window.Settings.Rows.First (x => x.Id == "tick_hold_timeout");
            tickHoldTimeout.Text = string.Empty;
            preset.Selected = 1;
            Assert.AreEqual (string.Empty, tickHoldTimeout.Text);
            Assert.IsNotNull (tickHoldTimeout.ErrorText);
        }

        [Test]
        public void StartAllNeedsAServer ()
        {
            core.GameLoaded ();
            Assert.IsTrue (window.StartAllEnabled);
            while (window.Rows.Count > 0) {
                window.Rows [0].Remove ();
                window.Update ();
            }
            Assert.IsFalse (window.StartAllEnabled);
        }

        [Test]
        public void TheEditFormLimitsItsFields ()
        {
            var row = window.Rows [0];
            row.EditOrSave ();
            var edit = row.Edit;
            edit.Name = new string ('a', 40);
            Assert.AreEqual (ServerEdit.NameMaxLength, edit.Name.Length);
            var address = edit.Protocol.Settings.First (x => x.Kind == SettingKind.Address);
            edit.SelectAddress (address, edit.AddressChoices.Manual);
            Assert.IsTrue (edit.IsManual (address));
            edit.SetValue (address, "::1");
            Assert.AreEqual ("::1", edit.Value (address));
        }
    }
}
