using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Service;
using KRPC.Utils;
using Moq;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    [TestFixture]
    public class ClientOwnedObjectsTest
    {
        sealed class Thing
        {
            public string Name;

            public override string ToString ()
            {
                return Name;
            }
        }

        readonly List<string> released = new List<string> ();
        ClientOwnedObjects<Thing> objects;
        Mock<IClient> first;
        Mock<IClient> second;
        bool firstConnected;

        [SetUp]
        public void SetUp ()
        {
            released.Clear ();
            objects = new ClientOwnedObjects<Thing> (x => released.Add (x.Name));
            firstConnected = true;
            first = new Mock<IClient> ();
            first.Setup (x => x.Connected).Returns (() => firstConnected);
            second = new Mock<IClient> ();
            second.Setup (x => x.Connected).Returns (true);
            ClientConnections.EndFrame ();
        }

        [TearDown]
        public void TearDown ()
        {
            // The collection stays registered with ClientOwnedState
            objects.Clear ();
            CallContext.Clear ();
            ClientConnections.EndFrame ();
        }

        // Add an object as the given client, or outside an RPC for null
        Thing Add (Mock<IClient> client, string name)
        {
            if (client != null)
                CallContext.Set (client.Object);
            else
                CallContext.Clear ();
            var obj = objects.Add (new Thing { Name = name });
            CallContext.Clear ();
            return obj;
        }

        IEnumerable<string> Names {
            get { return objects.Items.Select (x => x.Name); }
        }

        [Test]
        public void AddTagsTheCallingClient ()
        {
            Add (first, "a");
            Add (second, "b");
            objects.Clear (second.Object);
            CollectionAssert.AreEqual (new [] { "b" }, released);
            CollectionAssert.AreEqual (new [] { "a" }, Names);
        }

        [Test]
        public void AddReturnsTheObject ()
        {
            var obj = new Thing { Name = "a" };
            Assert.AreSame (obj, objects.Add (obj));
        }

        [Test]
        public void RemoveOwnedByCaller ()
        {
            var obj = Add (first, "a");
            CallContext.Set (first.Object);
            objects.RemoveOwnedByCaller (obj, "Thing");
            CollectionAssert.IsEmpty (Names);
            CollectionAssert.IsEmpty (released);
        }

        [Test]
        public void RemoveOwnedByAnotherClientThrows ()
        {
            var obj = Add (first, "a");
            CallContext.Set (second.Object);
            var exn = Assert.Throws<InvalidOperationException> (
                () => objects.RemoveOwnedByCaller (obj, "Thing"));
            Assert.AreEqual ("Thing not found among those created by this client", exn.Message);
            CollectionAssert.AreEqual (new [] { "a" }, Names);
        }

        [Test]
        public void ReleaseOwnedByCaller ()
        {
            var obj = Add (first, "a");
            Add (first, "b");
            CallContext.Set (first.Object);
            objects.ReleaseOwnedByCaller (obj, "Thing");
            CollectionAssert.AreEqual (new [] { "a" }, released);
            CollectionAssert.AreEqual (new [] { "b" }, Names);
        }

        [Test]
        public void ReleaseOwnedByAnotherClientThrows ()
        {
            var obj = Add (first, "a");
            CallContext.Set (second.Object);
            var exn = Assert.Throws<InvalidOperationException> (
                () => objects.ReleaseOwnedByCaller (obj, "Thing"));
            Assert.AreEqual ("Thing not found among those created by this client", exn.Message);
            CollectionAssert.IsEmpty (released);
            CollectionAssert.AreEqual (new [] { "a" }, Names);
        }

        [Test]
        public void ClearCallerOnly ()
        {
            Add (first, "a");
            Add (second, "b");
            Add (null, "c");
            CallContext.Set (second.Object);
            objects.Clear (true);
            CollectionAssert.AreEqual (new [] { "b" }, released);
            CollectionAssert.AreEqual (new [] { "a", "c" }, Names);
        }

        [Test]
        public void ClearNotCallerOnly ()
        {
            Add (first, "a");
            Add (second, "b");
            CallContext.Set (second.Object);
            objects.Clear (false);
            CollectionAssert.AreEqual (new [] { "a", "b" }, released);
            CollectionAssert.IsEmpty (Names);
        }

        [Test]
        public void ClearOwnerReleasesInReverseAddOrder ()
        {
            Add (first, "a");
            Add (second, "b");
            Add (first, "c");
            objects.Clear (first.Object);
            CollectionAssert.AreEqual (new [] { "c", "a" }, released);
            CollectionAssert.AreEqual (new [] { "b" }, Names);
        }

        [Test]
        public void SweepReleasesDisconnectedOwnersInReverseAddOrder ()
        {
            Add (first, "a");
            Add (second, "b");
            Add (null, "c");
            Add (first, "d");
            firstConnected = false;
            objects.Sweep ();
            CollectionAssert.AreEqual (new [] { "d", "a" }, released);
            CollectionAssert.AreEqual (new [] { "b", "c" }, Names);
        }

        [Test]
        public void SweepKeepsUnownedObjects ()
        {
            Add (null, "a");
            objects.Sweep ();
            CollectionAssert.IsEmpty (released);
            CollectionAssert.AreEqual (new [] { "a" }, Names);
        }

        [Test]
        public void ClearReleasesInAddOrder ()
        {
            Add (first, "a");
            Add (second, "b");
            Add (null, "c");
            objects.Clear ();
            CollectionAssert.AreEqual (new [] { "a", "b", "c" }, released);
            CollectionAssert.IsEmpty (Names);
        }

        [Test]
        public void ReleaseDetachedInAddOrder ()
        {
            Add (first, "a");
            Add (second, "b");
            objects.Detach ();
            CollectionAssert.IsEmpty (Names);
            Add (first, "c");
            objects.ReleaseDetached ();
            CollectionAssert.AreEqual (new [] { "a", "b" }, released);
            CollectionAssert.AreEqual (new [] { "c" }, Names);
        }

        [Test]
        public void SweepEveryCollection ()
        {
            Add (first, "a");
            Add (second, "b");
            firstConnected = false;
            ClientOwnedState.Sweep ();
            CollectionAssert.AreEqual (new [] { "a" }, released);
            CollectionAssert.AreEqual (new [] { "b" }, Names);
        }

        [Test]
        public void IndexInAddOrder ()
        {
            Add (first, "a");
            Add (second, "b");
            Assert.AreEqual (2, objects.Count);
            Assert.AreEqual ("a", objects [0].Name);
            Assert.AreEqual ("b", objects [1].Name);
        }

        [Test]
        public void ConnectionPolledOncePerFrame ()
        {
            Assert.IsFalse (ClientConnections.Disconnected (first.Object));
            firstConnected = false;
            Assert.IsFalse (ClientConnections.Disconnected (first.Object));
            first.Verify (x => x.Connected, Times.Once ());
            ClientConnections.EndFrame ();
            Assert.IsTrue (ClientConnections.Disconnected (first.Object));
            first.Verify (x => x.Connected, Times.Exactly (2));
        }

        [Test]
        public void NullClientIsNeverDisconnected ()
        {
            Assert.IsFalse (ClientConnections.Disconnected (null));
        }
    }
}
