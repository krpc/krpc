using System;
using System.Collections.Generic;
using KRPC.Server;
using KRPC.Utils;
using Moq;
using NUnit.Framework;

namespace KRPC.Test.Server
{
    [TestFixture]
    public class ConnectionPromptTest
    {
        readonly List<string> opened = new List<string> ();
        readonly List<string> log = new List<string> ();
        int closed;
        int saved;
        ConnectionPrompt prompt;
        Mock<IClient> first;
        Mock<IClient> second;
        bool firstConnected;
        bool autoAccept;
        bool logEnabled;
        Logger.Severity logLevel;
        Action<string, Logger.Severity> logWriter;

        [SetUp]
        public void SetUp ()
        {
            opened.Clear ();
            log.Clear ();
            closed = 0;
            saved = 0;
            prompt = NewPrompt ();
            firstConnected = true;
            first = NewClient ("first", "00000001-0000-0000-0000-000000000000");
            first.Setup (x => x.Connected).Returns (() => firstConnected);
            second = NewClient ("second", "00000002-0000-0000-0000-000000000000");
            second.Setup (x => x.Connected).Returns (true);
            autoAccept = Configuration.Instance.AutoAcceptConnections;
            Configuration.Instance.AutoAcceptConnections = false;
            logEnabled = Logger.Enabled;
            logLevel = Logger.Level;
            logWriter = Logger.Writer;
            Logger.Enabled = true;
            Logger.Level = Logger.Severity.Info;
            Logger.Writer = (message, severity) => log.Add (message);
        }

        [TearDown]
        public void TearDown ()
        {
            Configuration.Instance.AutoAcceptConnections = autoAccept;
            Logger.Enabled = logEnabled;
            Logger.Level = logLevel;
            Logger.Writer = logWriter;
        }

        ConnectionPrompt NewPrompt ()
        {
            return new ConnectionPrompt (client => opened.Add (client.Name), () => closed++, () => saved++);
        }

        static Mock<IClient> NewClient (string name, string guid)
        {
            var client = new Mock<IClient> ();
            client.Setup (x => x.Name).Returns (name);
            client.Setup (x => x.Address).Returns ("127.0.0.1");
            client.Setup (x => x.Guid).Returns (new Guid (guid));
            return client;
        }

        // Raise the core's event for the client, returning its request
        static ClientConnectionRequest Request (ConnectionPrompt prompt, Mock<IClient> client)
        {
            var request = new ClientConnectionRequest ();
            prompt.OnClientRequestingConnection (null, new ClientRequestingConnectionEventArgs (client.Object, request));
            return request;
        }

        [Test]
        public void TheFirstRequestOpensThePrompt ()
        {
            var request = Request (prompt, first);
            CollectionAssert.AreEqual (new [] { "first" }, opened);
            CollectionAssert.AreEqual (new [] { "[kRPC] Info - Asking the player to allow the connection from client 127.0.0.1 (01000000) ('first')" }, log);
            Assert.IsTrue (request.StillPending);
            Assert.AreEqual (0, closed);
        }

        [Test]
        public void TheSameClientUnansweredIsIgnored ()
        {
            Request (prompt, first);
            var request = Request (prompt, first);
            Assert.IsTrue (request.StillPending);
            Assert.AreEqual (1, opened.Count);
            Assert.AreEqual (0, closed);
        }

        [Test]
        public void AnAllowIsPassedOnAtTheClientsNextRequest ()
        {
            Request (prompt, first);
            prompt.Allow ();
            Assert.AreEqual (0, closed);
            var request = Request (prompt, first);
            Assert.IsTrue (request.ShouldAllow);
            Assert.AreEqual (1, closed);
        }

        [Test]
        public void ADenyIsPassedOnAtTheClientsNextRequest ()
        {
            Request (prompt, first);
            prompt.Deny ();
            var request = Request (prompt, first);
            Assert.IsTrue (request.ShouldDeny);
            Assert.AreEqual (1, closed);
        }

        [Test]
        public void AnotherClientIsHeldWhileARequestIsStored ()
        {
            Request (prompt, first);
            Assert.IsTrue (Request (prompt, second).StillPending);
            prompt.Allow ();
            // The answer is kept for its client
            Assert.IsTrue (Request (prompt, second).StillPending);
            Assert.IsTrue (Request (prompt, first).ShouldAllow);
            CollectionAssert.AreEqual (new [] { "first" }, opened);
            Assert.AreEqual (1, closed);
        }

        [Test]
        public void AllowAlwaysTurnsOnAutoAcceptSavesAndCloses ()
        {
            Request (prompt, first);
            prompt.AllowAlways ();
            Assert.IsTrue (Configuration.Instance.AutoAcceptConnections);
            Assert.AreEqual (1, saved);
            Assert.AreEqual (1, closed);
        }

        [Test]
        public void ADisconnectedClientClosesThePrompt ()
        {
            Request (prompt, first);
            prompt.Update ();
            Assert.AreEqual (0, closed);
            firstConnected = false;
            prompt.Update ();
            Assert.AreEqual (1, closed);
            Assert.AreEqual ("[kRPC] Info - Client 127.0.0.1 (01000000) disconnected before the player allowed or denied it", log [log.Count - 1]);
            prompt.Update ();
            Assert.AreEqual (1, closed);
        }

        [Test]
        public void UpdateWithNothingStoredDoesNothing ()
        {
            prompt.Update ();
            Assert.AreEqual (0, closed);
            Assert.IsEmpty (log);
        }

        [Test]
        public void TheNextClientOpensAPromptAfterAClose ()
        {
            Request (prompt, first);
            Request (prompt, second);
            prompt.Deny ();
            Request (prompt, first);
            Request (prompt, second);
            CollectionAssert.AreEqual (new [] { "first", "second" }, opened);
        }

        [Test]
        public void ANewPromptAsksAgainForAStoredRequest ()
        {
            // A scene change replaces the game's prompt, and the old one is dropped unanswered
            Request (prompt, first);
            var next = NewPrompt ();
            var request = Request (next, first);
            Assert.IsTrue (request.StillPending);
            CollectionAssert.AreEqual (new [] { "first", "first" }, opened);
        }
    }
}
