using System;
using System.Collections.Generic;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Settings;
using KRPC.Test.Service;
using KRPC.Utils;
using Moq;
using NUnit.Framework;

namespace KRPC.Test
{
    [TestFixture]
    public class StreamUpdateTest
    {
        // A copy of a result, as the server reuses its result objects across updates
        sealed class SentResult
        {
            public ulong Id;
            public bool HasValue;
            public object Value;
            public string Error;
            public string ErrorName;
        }

        sealed class ConstantStream : global::KRPC.Service.Stream
        {
            readonly int value;

            public ConstantStream (int value)
            {
                this.value = value;
            }

            public override void UpdateInternal ()
            {
                Changed |= !Result.HasValue;
                Result.Spec = TypeSpec.Create (typeof (int));
                Result.Value = value;
            }
        }

        // A stream that counts its runs, at a time the test sets
        sealed class CountingStream : global::KRPC.Service.Stream
        {
            public int Runs;
            public double Time;

            public CountingStream ()
            {
                Now = () => Time;
            }

            public override void UpdateInternal ()
            {
                Runs++;
                Result.Spec = TypeSpec.Create (typeof (int));
                Result.Value = Runs;
                Changed = true;
            }
        }

        sealed class ThrowingStream : global::KRPC.Service.Stream
        {
            public override void UpdateInternal ()
            {
                throw new InvalidOperationException ("the stream failed");
            }
        }

        Core core;
        ScriptedClient client;
        List<List<SentResult>> updates;

        [SetUp]
        public void SetUp ()
        {
            core = new Core (new SettingsStore (new Configuration ()));
            CallContext.GameScene = GameScene.Flight;
            core.Configuration.MaxCallWait = 0;
            PinnedUpdateTime.Pin (core.Configuration);
            client = new ScriptedClient (0, 0);
            updates = new List<List<SentResult>> ();
            client.StreamUpdateWritten = value => {
                var update = new List<SentResult> ();
                foreach (var result in value.Results)
                    update.Add (new SentResult {
                        Id = result.Id,
                        HasValue = result.Result.HasValue,
                        Value = result.Result.Value,
                        Error = result.Result.HasError ? result.Result.Error.Description : null,
                        ErrorName = result.Result.HasError ? result.Result.Error.Exception : null
                    });
                updates.Add (update);
            };
            core.ClientConnected (client);
        }

        [TearDown]
        public void TearDown ()
        {
            core.ClientDisconnected (client);
        }

        ulong Add (global::KRPC.Service.Stream stream)
        {
            return core.AddStream (client, stream);
        }

        List<SentResult> Update ()
        {
            var count = updates.Count;
            core.Update ();
            Assert.LessOrEqual (updates.Count, count + 1);
            return updates.Count > count ? updates [count] : new List<SentResult> ();
        }

        static SentResult ResultFor (List<SentResult> update, ulong id)
        {
            return update.Find (x => x.Id == id);
        }

        [Test]
        public void OnlyAChangedValueSendsAnUpdate ()
        {
            var sent = core.StreamUpdatesSent;
            Add (new ConstantStream (42));
            Assert.AreEqual (1, Update ().Count);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (sent + 1, core.StreamUpdatesSent);
        }

        [Test]
        public void AThrowingStreamFailsOnlyItself ()
        {
            var failing = Add (new ThrowingStream ());
            var working = Add (new ConstantStream (42));

            var update = Update ();
            Assert.AreEqual (2, update.Count);
            StringAssert.Contains ("the stream failed", ResultFor (update, failing).Error);
            Assert.AreEqual (42, ResultFor (update, working).Value);

            // The failed stream is removed once its error is sent
            Assert.AreEqual (new List<ulong> { failing }, client.RemovedStreams);
            Assert.AreEqual (0, Update ().Count);
        }

        [Test]
        public void AnEncodingFailureFailsOnlyItsStream ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoListOfObjects (It.IsAny<IList<TestService.TestClass>> ()))
                .Returns (new List<TestService.TestClass> { null });
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "EchoListOfObjects");
            call.Arguments.Add (new Argument (0, new List<TestService.TestClass> ()));
            var failing = Add (new ProcedureCallStream (call));
            var working = Add (new ConstantStream (42));

            var update = Update ();
            Assert.AreEqual (2, update.Count);
            Assert.IsNotNull (ResultFor (update, failing).Error);
            Assert.AreEqual (42, ResultFor (update, working).Value);
            Assert.AreEqual (new List<ulong> { failing }, client.RemovedStreams);
        }

        [Test]
        public void AProcedureWithNoValueRunsOnEachUpdate ()
        {
            var calls = 0;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsNoReturn ()).Callback (() => calls++);
            TestService.Service = mock.Object;
            var id = Add (new ProcedureCallStream (new ProcedureCall ("TestService", "ProcedureNoArgsNoReturn")));

            // The first run sends an empty result, and later runs send nothing
            var result = ResultFor (Update (), id);
            Assert.IsFalse (result.HasValue);
            Assert.IsNull (result.Error);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (3, calls);
        }

        [Test]
        public void AProcedureWithNoValueEndsOnAnError ()
        {
            var calls = 0;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsNoReturn ()).Callback (() => {
                if (++calls == 2)
                    throw new InvalidOperationException ("the call failed");
            });
            TestService.Service = mock.Object;
            var id = Add (new ProcedureCallStream (new ProcedureCall ("TestService", "ProcedureNoArgsNoReturn")));

            Assert.IsNull (ResultFor (Update (), id).Error);
            StringAssert.Contains ("the call failed", ResultFor (Update (), id).Error);
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (2, calls);
        }

        [Test]
        public void AFunctionWithNoValueRunsOnEachUpdate ()
        {
            var calls = 0;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsNoReturn ()).Callback (() => {
                if (++calls == 3)
                    throw new InvalidOperationException ("the function failed");
            });
            TestService.Service = mock.Object;
            var function = global::KRPC.Service.KRPC.Expression.Call (
                new global::KRPC.Service.Call (new ProcedureCall ("TestService", "ProcedureNoArgsNoReturn")));
            var id = Add (new FunctionStream (function));

            var result = ResultFor (Update (), id);
            Assert.IsFalse (result.HasValue);
            Assert.IsNull (result.Error);
            Assert.AreEqual (0, Update ().Count);
            StringAssert.Contains ("the function failed", ResultFor (Update (), id).Error);
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
        }

        [Test]
        public void AChangeToNegativeZeroIsSent ()
        {
            double? value = 0.0;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableDouble (It.IsAny<double?> ())).Returns (() => value);
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "EchoNullableDouble");
            call.Arguments.Add (new Argument (0, 0.0));
            var id = Add (new ProcedureCallStream (call));

            Assert.AreEqual (0.0, ResultFor (Update (), id).Value);
            value = -0.0;
            var sent = (double)ResultFor (Update (), id).Value;
            Assert.Less (BitConverter.DoubleToInt64Bits (sent), 0);
            Assert.AreEqual (0, Update ().Count);
        }

        [Test]
        public void AListChangedInPlaceIsSent ()
        {
            var list = new List<string> { "a" };
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoList (It.IsAny<IList<string>> ())).Returns (list);
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "EchoList");
            call.Arguments.Add (new Argument (0, new List<string> ()));
            var id = Add (new ProcedureCallStream (call));

            Assert.AreEqual (new List<string> { "a" }, ResultFor (Update (), id).Value);
            Assert.AreEqual (0, Update ().Count);
            list.Add ("b");
            Assert.AreEqual (new List<string> { "a", "b" }, ResultFor (Update (), id).Value);
        }

        [Test]
        public void AReorderedSetIsNotSent ()
        {
            var calls = 0;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoSet (It.IsAny<HashSet<int>> ()))
                .Returns (() => ++calls % 2 == 1 ? new HashSet<int> { 1, 2, 3 } : new HashSet<int> { 3, 1, 2 });
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "EchoSet");
            call.Arguments.Add (new Argument (0, new HashSet<int> ()));
            var id = Add (new ProcedureCallStream (call));

            CollectionAssert.AreEquivalent (new [] { 1, 2, 3 }, (HashSet<int>)ResultFor (Update (), id).Value);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (2, calls);
        }

        [Test]
        public void AReorderedDictionaryIsNotSent ()
        {
            var calls = 0;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoDictionary (It.IsAny<IDictionary<int,string>> ()))
                .Returns (() => ++calls % 2 == 1 ?
                    new Dictionary<int,string> { { 1, "a" }, { 2, "b" } } :
                    new Dictionary<int,string> { { 2, "b" }, { 1, "a" } });
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "EchoDictionary");
            call.Arguments.Add (new Argument (0, new Dictionary<int,string> ()));
            var id = Add (new ProcedureCallStream (call));

            Assert.AreEqual (2, ((IDictionary<int,string>)ResultFor (Update (), id).Value).Count);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (2, calls);
        }

        [Test]
        public void ARateSetBeforeTheFirstUpdateDoesNotDelayIt ()
        {
            var id = Add (new ConstantStream (42));
            core.SetStreamRate (client, id, 0.1f);
            var update = Update ();
            Assert.AreEqual (1, update.Count);
            Assert.AreEqual (42, ResultFor (update, id).Value);
        }

        [TestCase (10)]
        [TestCase (15)]
        [TestCase (30)]
        public void ARateLimitedStreamKeepsItsRateOverBurstsOfUpdates (int rate)
        {
            var stream = new CountingStream ();
            var id = Add (stream);
            core.SetStreamRate (client, id, rate);
            // Ten seconds of 50 Hz physics ticks, run three at a time every 60 ms
            for (int tick = 0; tick < 500; tick++) {
                stream.Time = (tick / 3) * 60 + (tick % 3) * 0.1;
                Update ();
            }
            Assert.AreEqual (rate * 10, stream.Runs, rate / 2);
        }

        [Test]
        public void ARaisedRateAppliesFromTheLastRun ()
        {
            var stream = new CountingStream ();
            var id = Add (stream);
            core.SetStreamRate (client, id, 0.2f);
            Update ();
            stream.Time = 100;
            core.SetStreamRate (client, id, 30);
            Update ();
            Assert.AreEqual (2, stream.Runs);
        }

        [Test]
        public void ARateAppliesAfterATinyRate ()
        {
            var stream = new CountingStream ();
            var id = Add (stream);
            core.SetStreamRate (client, id, float.Epsilon);
            Update ();
            core.SetStreamRate (client, id, 10);
            stream.Time = 99;
            Update ();
            Assert.AreEqual (1, stream.Runs);
            stream.Time = 100;
            Update ();
            Assert.AreEqual (2, stream.Runs);
        }

        [Test]
        public void ARateLimitedStreamCatchesUpAtMostAFewUpdatesAfterAStall ()
        {
            var stream = new CountingStream ();
            var id = Add (stream);
            core.SetStreamRate (client, id, 50);
            Update ();
            // A one second stall, then updates in quick succession
            stream.Time = 1000;
            for (int i = 0; i < 20; i++)
                Update ();
            // The stream runs until it is no more than 100 ms behind, at 20 ms a run
            Assert.AreEqual (1 + 6, stream.Runs);
        }

        [TestCase (float.NaN)]
        [TestCase (-1f)]
        [TestCase (float.NegativeInfinity)]
        public void ARateThatIsNotANumberOrIsNegativeIsRefused (float rate)
        {
            var stream = new CountingStream ();
            var id = Add (stream);
            core.SetStreamRate (client, id, 10);
            Update ();
            CallContext.Set (client);
            try {
                Assert.Throws<global::KRPC.Service.KRPC.ArgumentException> (
                    () => global::KRPC.Service.KRPC.KRPC.SetStreamRate (id, rate));
            } finally {
                CallContext.Clear ();
            }
            // The stream keeps its rate of 10 Hz
            for (int i = 0; i < 5; i++)
                Update ();
            Assert.AreEqual (1, stream.Runs);
        }

        [Test]
        public void ManagementCallsOnAnEndedStreamDoNothing ()
        {
            var id = Add (new ConstantStream (42));
            core.RemoveStream (client, id);
            Update ();
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
            core.RemoveStream (client, id);
            core.SetStreamRate (client, id, 1);
            Assert.AreEqual (0, Update ().Count);
        }

        [Test]
        public void ADisconnectRemovesTheClientsStreams ()
        {
            var streams = core.Streams;
            var other = new ScriptedClient (0, 0);
            core.ClientConnected (other);
            var removed = core.AddStream (other, new ConstantStream (1));
            core.AddStream (other, new ConstantStream (2));
            Add (new ConstantStream (3));
            Assert.AreEqual (streams + 3, core.Streams);
            // A removal queued before the disconnect finds the stream already gone
            core.RemoveStream (other, removed);
            core.ClientDisconnected (other);
            Assert.AreEqual (streams + 1, core.Streams);
            CollectionAssert.AreEquivalent (new [] { removed, removed + 1 }, other.RemovedStreams);
            Assert.AreEqual (1, Update ().Count);
            Assert.AreEqual (streams + 1, core.Streams);
            Assert.AreEqual (2, other.RemovedStreams.Count);
        }

        [Test]
        public void ManagementCallsOnAnIdNeverIssuedThrow ()
        {
            var id = Add (new ConstantStream (42));
            Assert.Throws<ArgumentException> (() => core.RemoveStream (client, id + 1));
            Assert.Throws<ArgumentException> (() => core.SetStreamRate (client, id + 1, 1));
        }

        [Test]
        public void AnEventEndedWithoutAFiringSendsStreamRemoved ()
        {
            var evnt = new EventStream ((Func<bool>)null);
            var id = Add (evnt);
            evnt.Remove ();
            var update = Update ();
            Assert.AreEqual (1, update.Count);
            Assert.AreEqual ("StreamRemovedException", ResultFor (update, id).ErrorName);
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
        }

        [Test]
        public void AnEventThatFiresAndEndsSendsTheFiringFirst ()
        {
            var evnt = new EventStream ((Func<bool>)null);
            var id = Add (evnt);
            evnt.Trigger ();
            evnt.Remove ();
            var update = Update ();
            Assert.AreEqual (true, ResultFor (update, id).Value);
            Assert.IsEmpty (client.RemovedStreams);
            update = Update ();
            Assert.AreEqual ("StreamRemovedException", ResultFor (update, id).ErrorName);
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
        }

        [Test]
        public void AnEventThatFiresAndEndsInOneUpdateSendsTheFiringFirst ()
        {
            EventStream evnt = null;
            evnt = new EventStream (() => {
                evnt.Remove ();
                return true;
            });
            var id = Add (evnt);
            Assert.AreEqual (true, ResultFor (Update (), id).Value);
            Assert.AreEqual ("StreamRemovedException", ResultFor (Update (), id).ErrorName);
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
        }

        [Test]
        public void AnEventSendsThatItHasNotFiredOnItsFirstUpdate ()
        {
            var id = Add (new EventStream ((Func<bool>)null));
            Assert.AreEqual (false, ResultFor (Update (), id).Value);
            Assert.AreEqual (0, Update ().Count);
        }

        [Test]
        public void EqualStreamsAreEvaluatedAndSentSeparately ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("foo");
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "ProcedureNoArgsReturns");
            var first = Add (new ProcedureCallStream (call));
            var second = Add (new ProcedureCallStream (call));
            Assert.AreNotEqual (first, second);

            var update = Update ();
            Assert.AreEqual ("foo", ResultFor (update, first).Value);
            Assert.AreEqual ("foo", ResultFor (update, second).Value);
            mock.Verify (x => x.ProcedureNoArgsReturns (), Times.Exactly (2));

            // Removing one leaves the other
            core.RemoveStream (client, first);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("bar");
            update = Update ();
            Assert.AreEqual (1, update.Count);
            Assert.AreEqual ("bar", ResultFor (update, second).Value);
        }

        [Test]
        public void AStreamOverAnObjectNotLoadedKeepsItsValue ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("foo");
            TestService.Service = mock.Object;
            var id = Add (new ProcedureCallStream (new ProcedureCall ("TestService", "ProcedureNoArgsReturns")));
            Assert.AreEqual ("foo", ResultFor (Update (), id).Value);

            mock.Setup (x => x.ProcedureNoArgsReturns ())
                .Throws (new global::KRPC.Service.KRPC.ObjectNotLoadedException ("not loaded"));
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, Update ().Count);
            Assert.IsEmpty (client.RemovedStreams);

            // The value it holds is the one sent, so an equal value is not sent again
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("foo");
            Assert.AreEqual (0, Update ().Count);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("bar");
            Assert.AreEqual ("bar", ResultFor (Update (), id).Value);
        }

        [Test]
        public void AStreamOverAProcedureNotAvailableInTheSceneIsHeld ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.PropertyAvailableInInheritedGameScene).Returns ("foo");
            TestService.Service = mock.Object;
            CallContext.GameScene = GameScene.SpaceCenter;
            var id = Add (new ProcedureCallStream (
                new ProcedureCall ("TestService", "get_PropertyAvailableInInheritedGameScene")));
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, Update ().Count);
            Assert.IsEmpty (client.RemovedStreams);

            CallContext.GameScene = GameScene.Flight;
            Assert.AreEqual ("foo", ResultFor (Update (), id).Value);
        }

        // A stream of OperationProperty, whose runs wait until ready, return the value, and
        // count their cleanups
        ulong AddOperationStream (Func<bool> ready, Func<string> value)
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.OperationProperty)
                .Returns (() => Operation.Of<string> (OperationSteps (ready, value)));
            TestService.Service = mock.Object;
            return Add (new ProcedureCallStream (new ProcedureCall ("TestService", "get_OperationProperty")));
        }

        int cleanups;

        IEnumerable<Step> OperationSteps (Func<bool> ready, Func<string> value)
        {
            try {
                yield return Step.Until (ready);
                yield return Step.Return (value ());
            } finally {
                cleanups++;
            }
        }

        [Test]
        public void AStreamOfAnOperationHoldsItsValueDuringARun ()
        {
            var ready = false;
            var value = "foo";
            var id = AddOperationStream (() => ready, () => value);
            for (var i = 0; i < 4; i++)
                Assert.AreEqual (0, Update ().Count);
            ready = true;
            Assert.AreEqual ("foo", ResultFor (Update (), id).Value);
            // Each update after a run completes starts the next run
            ready = false;
            value = "bar";
            for (var i = 0; i < 4; i++)
                Assert.AreEqual (0, Update ().Count);
            ready = true;
            Assert.AreEqual ("bar", ResultFor (Update (), id).Value);
            Assert.IsEmpty (client.RemovedStreams);
        }

        [Test]
        public void ARunAdvancesInEachUpdateOfARateLimitedStream ()
        {
            var checks = 0;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.OperationProperty)
                .Returns (() => Operation.Of<string> (OperationSteps (() => ++checks >= 3, () => "foo")));
            TestService.Service = mock.Object;
            // The clock stands still, so the rate allows only the first run to start
            var stream = new ProcedureCallStream (new ProcedureCall ("TestService", "get_OperationProperty"));
            stream.Now = () => 0;
            var id = Add (stream);
            core.SetStreamRate (client, id, 1);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual ("foo", ResultFor (Update (), id).Value);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (3, checks);
        }

        [Test]
        public void RemovingAStreamCleansUpItsRun ()
        {
            cleanups = 0;
            var id = AddOperationStream (() => false, () => "foo");
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, cleanups);
            core.RemoveStream (client, id);
            Update ();
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
            Assert.AreEqual (1, cleanups);
        }

        [Test]
        public void AFailedRunEndsTheStream ()
        {
            AssertAFailedRunEnds (call => new ProcedureCallStream (call));
        }

        [Test]
        public void AFailedRunEndsTheFunctionStream ()
        {
            AssertAFailedRunEnds (call => new FunctionStream (global::KRPC.Service.KRPC.Expression.Call (new global::KRPC.Service.Call (call))));
        }

        // A stream over a call of OperationProperty, whose run times out, ends with the timeout
        void AssertAFailedRunEnds (Func<ProcedureCall, global::KRPC.Service.Stream> stream)
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.OperationProperty)
                .Returns (() => Operation.Of<string> (new [] { Step.Until (() => false, 2, "timed out") }));
            TestService.Service = mock.Object;
            var id = Add (stream (new ProcedureCall ("TestService", "get_OperationProperty")));
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, Update ().Count);
            var result = ResultFor (Update (), id);
            Assert.AreEqual ("TimeoutException", result.ErrorName);
            Assert.AreEqual ("timed out", result.Error);
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
        }

        // A function that reads OperationProperty, whose runs wait until ready, return the
        // value, and count their cleanups
        global::KRPC.Service.KRPC.Expression OperationFunction (Func<bool> ready, Func<string> value)
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.OperationProperty)
                .Returns (() => Operation.Of<string> (OperationSteps (ready, value)));
            TestService.Service = mock.Object;
            return global::KRPC.Service.KRPC.Expression.Call (
                new global::KRPC.Service.Call (new ProcedureCall ("TestService", "get_OperationProperty")));
        }

        [Test]
        public void AFunctionStreamHoldsItsValueDuringARun ()
        {
            var ready = false;
            var value = "foo";
            var id = Add (new FunctionStream (OperationFunction (() => ready, () => value)));
            for (var i = 0; i < 4; i++)
                Assert.AreEqual (0, Update ().Count);
            ready = true;
            Assert.AreEqual ("foo", ResultFor (Update (), id).Value);
            ready = false;
            value = "bar";
            for (var i = 0; i < 4; i++)
                Assert.AreEqual (0, Update ().Count);
            ready = true;
            Assert.AreEqual ("bar", ResultFor (Update (), id).Value);
            Assert.IsEmpty (client.RemovedStreams);
        }

        [Test]
        public void AFunctionRunAdvancesInEachUpdateOfARateLimitedStream ()
        {
            var checks = 0;
            // The clock stands still, so the rate allows only the first run to start
            var stream = new FunctionStream (OperationFunction (() => ++checks >= 3, () => "foo"));
            stream.Now = () => 0;
            var id = Add (stream);
            core.SetStreamRate (client, id, 1);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual ("foo", ResultFor (Update (), id).Value);
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (3, checks);
        }

        [Test]
        public void RemovingAFunctionStreamCleansUpItsRun ()
        {
            cleanups = 0;
            var id = Add (new FunctionStream (OperationFunction (() => false, () => "foo")));
            Assert.AreEqual (0, Update ().Count);
            Assert.AreEqual (0, cleanups);
            core.RemoveStream (client, id);
            Update ();
            Assert.AreEqual (new List<ulong> { id }, client.RemovedStreams);
            Assert.AreEqual (1, cleanups);
        }

        [Test]
        public void AFunctionEventFiresWhenARunEndsTrue ()
        {
            cleanups = 0;
            var ready = false;
            var value = "on";
            var condition = global::KRPC.Service.KRPC.Expression.Equal (
                OperationFunction (() => ready, () => value),
                global::KRPC.Service.KRPC.Expression.ConstantString ("on"));
            var id = Add (new EventStream (global::KRPC.Service.KRPC.KRPC.EventCondition (condition)));
            // The first update sends that the event has not fired
            Assert.AreEqual (false, ResultFor (Update (), id).Value);
            for (var i = 0; i < 3; i++)
                Assert.AreEqual (0, Update ().Count);
            ready = true;
            Assert.AreEqual (true, ResultFor (Update (), id).Value);
            // A run that ends true again does not fire again
            Update ();
            Update ();
            value = "off";
            Assert.AreEqual (0, Update ().Count);
            value = "on";
            Assert.AreEqual (true, ResultFor (Update (), id).Value);
            // Removing the event cleans up the run under way
            ready = false;
            Update ();
            var before = cleanups;
            core.RemoveStream (client, id);
            Update ();
            Assert.AreEqual (before + 1, cleanups);
        }

        [Test]
        public void AHeldStreamIsNotLogged ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ())
                .Throws (new global::KRPC.Service.KRPC.ObjectNotLoadedException ("not loaded"));
            TestService.Service = mock.Object;
            var writer = Logger.Writer;
            var level = Logger.Level;
            var messages = new List<string> ();
            try {
                Logger.Level = Logger.Severity.Debug;
                Logger.Writer = (message, severity) => messages.Add (message);
                Add (new ProcedureCallStream (new ProcedureCall ("TestService", "ProcedureNoArgsReturns")));
                messages.Clear ();
                Update ();
                Update ();
            } finally {
                Logger.Writer = writer;
                Logger.Level = level;
            }
            Assert.IsEmpty (messages);
        }

        [Test]
        public void AnEventOverAnObjectNotLoadedHolds ()
        {
            var loaded = false;
            var fired = false;
            var id = Add (new EventStream (() => {
                if (!loaded)
                    throw new global::KRPC.Service.KRPC.ObjectNotLoadedException ("not loaded");
                return fired;
            }));
            // The first update sends that the event has not fired, and nothing follows
            Assert.AreEqual (false, ResultFor (Update (), id).Value);
            Assert.AreEqual (0, Update ().Count);
            loaded = true;
            fired = true;
            Assert.AreEqual (true, ResultFor (Update (), id).Value);
            Assert.IsEmpty (client.RemovedStreams);
        }

        [Test]
        public void AnEventOverAProcedureNotAvailableInTheSceneHolds ()
        {
            var available = false;
            var id = Add (new EventStream (() => {
                if (!available)
                    throw new global::KRPC.Service.KRPC.UnsupportedSceneException ("not available");
                return true;
            }));
            Assert.AreEqual (false, ResultFor (Update (), id).Value);
            Assert.AreEqual (0, Update ().Count);
            available = true;
            Assert.AreEqual (true, ResultFor (Update (), id).Value);
            Assert.IsEmpty (client.RemovedStreams);
        }
    }
}
