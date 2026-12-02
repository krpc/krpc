using System.Collections.Generic;
using KRPC.Server;
using KRPC.Service;
using KRPC.Utils;
using Moq;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    [TestFixture]
    public class ClientOwnedOverridesTest
    {
        sealed class Thing
        {
            public string Name;
            public bool Destroyed;
            public bool Overridden;
        }

        sealed class Entry : ClientOwnedEntry
        {
        }

        readonly List<string> released = new List<string> ();
        ClientOwnedOverrides<Thing, Entry> overrides;
        Mock<IClient> first;
        bool firstConnected;

        [SetUp]
        public void SetUp ()
        {
            released.Clear ();
            overrides = new ClientOwnedOverrides<Thing, Entry> (
                x => {
                    x.Overridden = true;
                    return new Entry ();
                },
                (x, entry) => {
                    x.Overridden = false;
                    released.Add (x.Name);
                },
                x => x.Destroyed);
            firstConnected = true;
            first = new Mock<IClient> ();
            first.Setup (x => x.Connected).Returns (() => firstConnected);
            ClientConnections.EndFrame ();
        }

        [TearDown]
        public void TearDown ()
        {
            // The collection stays registered with ClientOwnedState
            overrides.Clear ();
            CallContext.Clear ();
            ClientConnections.EndFrame ();
        }

        // Enable or disable the override as the first client
        void Set (Thing thing, bool enabled)
        {
            CallContext.Set (first.Object);
            overrides.Set (thing, enabled);
            CallContext.Clear ();
        }

        [Test]
        public void SetInstallsAndReleases ()
        {
            var thing = new Thing { Name = "a" };
            Set (thing, true);
            Assert.IsTrue (thing.Overridden);
            Assert.IsTrue (overrides.IsSet (thing));
            Set (thing, true);
            CollectionAssert.IsEmpty (released);
            Set (thing, false);
            Assert.IsFalse (thing.Overridden);
            Assert.IsFalse (overrides.IsSet (thing));
            CollectionAssert.AreEqual (new [] { "a" }, released);
        }

        [Test]
        public void RemoveDestroyedKeepsADisconnectedClientsOverride ()
        {
            var kept = new Thing { Name = "kept" };
            var destroyed = new Thing { Name = "destroyed" };
            Set (kept, true);
            Set (destroyed, true);
            destroyed.Destroyed = true;
            firstConnected = false;
            overrides.RemoveDestroyed ();
            CollectionAssert.AreEqual (new [] { "destroyed" }, released);
            Assert.IsTrue (overrides.IsSet (kept));
        }

        [Test]
        public void TheGameStateSweepReleasesADestroyedObjectsOverride ()
        {
            var destroyed = new Thing { Name = "destroyed" };
            Set (destroyed, true);
            destroyed.Destroyed = true;
            GameState.Sweep ();
            CollectionAssert.AreEqual (new [] { "destroyed" }, released);
        }

        [Test]
        public void SweepReleasesADisconnectedClientsOverride ()
        {
            var thing = new Thing { Name = "a" };
            Set (thing, true);
            firstConnected = false;
            overrides.Sweep ();
            CollectionAssert.AreEqual (new [] { "a" }, released);
            Assert.IsFalse (overrides.IsSet (thing));
        }

        [Test]
        public void DetachReleasesLater ()
        {
            var thing = new Thing { Name = "a" };
            Set (thing, true);
            overrides.Detach ();
            Assert.IsFalse (overrides.IsSet (thing));
            CollectionAssert.IsEmpty (released);
            overrides.ReleaseDetached ();
            CollectionAssert.AreEqual (new [] { "a" }, released);
        }
    }
}
