using System;
using System.Collections.Generic;
using KRPC.Server;
using KRPC.Service;
using NUnit.Framework;

namespace KRPC.Test
{
    // An update that throws part way through, as when a response or a stream update cannot be
    // written. The exception reaches the game, and the next update carries on
    [TestFixture]
    public class UpdateFailureTest
    {
        Core core;
        uint maxCallWait;
        uint tickHoldTimeout;
        PinnedUpdateTime updateTime;
        readonly List<ScriptedClient> clients = new List<ScriptedClient> ();

        [SetUp]
        public void SetUp ()
        {
            core = Core.Instance;
            CallContext.GameScene = GameScene.Flight;
            var config = Configuration.Instance;
            maxCallWait = config.MaxCallWait;
            tickHoldTimeout = config.TickHoldTimeout;
            config.MaxCallWait = 0;
            updateTime = new PinnedUpdateTime ();
        }

        [TearDown]
        public void TearDown ()
        {
            foreach (var client in clients)
                core.ClientDisconnected (client);
            clients.Clear ();
            var config = Configuration.Instance;
            config.MaxCallWait = maxCallWait;
            config.TickHoldTimeout = tickHoldTimeout;
            updateTime.Restore ();
        }

        ScriptedClient Connect (ScriptedClient client)
        {
            core.ClientConnected (client);
            clients.Add (client);
            return client;
        }

        ScriptedClient Connect (params string[] procedures)
        {
            return Connect (new ScriptedClient (0, 0, procedures));
        }

        [Test]
        public void ACallWhoseResponseFailsLeavesTheOtherCallsToRunOnce ()
        {
            var first = Connect ("GetClientName");
            var failing = Connect ("GetClientName");
            var last = Connect ("GetClientName");
            failing.WriteFailures = 1;
            Assert.Throws<InvalidOperationException> (core.Update);
            core.Update ();
            core.Update ();
            Assert.AreEqual (1, first.Written.Count);
            Assert.AreEqual (0, failing.Written.Count);
            Assert.AreEqual (1, last.Written.Count);
        }

        [Test]
        public void ACallThatYieldedBeforeAFailedResponseRunsInTheNextUpdate ()
        {
            Configuration.Instance.TickHoldTimeout = 1000;
            // The second hold follows a release in the same tick, so it yields to the next.
            // The failing call is ready with it, on the update's second pass
            var yielding = Connect (ScriptedClient.Batched (
                0, 0, new [] { "HoldTick" }, new [] { "ReleaseTick", "HoldTick" }));
            var failing = Connect (new ScriptedClient (1, 0, "GetClientName"));
            failing.WriteFailures = 1;
            Assert.Throws<InvalidOperationException> (core.Update);
            Assert.AreEqual (1, yielding.Written.Count);
            core.Update ();
            core.Update ();
            Assert.AreEqual (2, yielding.Written.Count);
            Assert.IsFalse (yielding.Written [1].HasError);
        }

        [Test]
        public void AThrowingActivityHandlerLeavesTheRequestToRun ()
        {
            var client = Connect ("GetClientName");
            var throws = 1;
            EventHandler<ClientActivityEventArgs> handler = (s, e) => {
                if (throws-- > 0)
                    throw new InvalidOperationException ("the handler failed");
            };
            core.OnClientActivity += handler;
            try {
                Assert.Throws<InvalidOperationException> (core.Update);
                core.Update ();
            } finally {
                core.OnClientActivity -= handler;
            }
            Assert.IsNull (client.DisconnectedWith);
            Assert.AreEqual (1, client.Written.Count);
        }

        [Test]
        public void AFailedStreamUpdateClearsTheCallContext ()
        {
            var client = Connect ();
            client.StreamUpdateWritten = value => {
                throw new InvalidOperationException ("the write failed");
            };
            core.AddStream (client, new ConstantStream ());
            Assert.Throws<InvalidOperationException> (core.Update);
            Assert.IsNull (CallContext.Client);
        }

        sealed class ConstantStream : global::KRPC.Service.Stream
        {
            public override void UpdateInternal ()
            {
                Changed |= !Result.HasValue;
                Result.Spec = TypeSpec.Create (typeof (int));
                Result.Value = 42;
            }
        }
    }
}
