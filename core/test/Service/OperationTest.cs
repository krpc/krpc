using System;
using System.Collections.Generic;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Utils;
using Moq;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class OperationTest
    {
        Mock<ITestService> mock;
        bool paused;

        [SetUp]
        public void SetUp ()
        {
            mock = new Mock<ITestService> (MockBehavior.Strict);
            TestService.Service = mock.Object;
            paused = false;
            CallContext.IsPaused = () => paused;
        }

        [TearDown]
        public void TearDown ()
        {
            CallContext.IsPaused = null;
        }

        // A call to BlockingProcedureReturns, whose operation has the given steps
        ProcedureCallContinuation Returns (IEnumerable<Step> steps)
        {
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns (Operation.Of<int> (steps));
            var call = new ProcedureCall ("TestService", "BlockingProcedureReturns");
            call.Arguments.Add (new Argument (0, 0));
            return new ProcedureCallContinuation (call);
        }

        // A call to BlockingProcedureNoReturn, whose operation has the given steps
        ProcedureCallContinuation NoReturn (IEnumerable<Step> steps)
        {
            mock.Setup (x => x.BlockingProcedureNoReturn (It.IsAny<int> ()))
                .Returns (Operation.Of (steps));
            var call = new ProcedureCall ("TestService", "BlockingProcedureNoReturn");
            call.Arguments.Add (new Argument (0, 0));
            return new ProcedureCallContinuation (call);
        }

        // Runs a call in the given number of updates, and returns its result, or null if it
        // has not completed
        static ProcedureResult RunUpdates (ProcedureCallContinuation call, int updates)
        {
            for (int i = 0; i < updates; i++) {
                var result = call.Run ();
                if (result != null)
                    return result;
            }
            return null;
        }

        static void CheckValue (int expected, ProcedureResult result)
        {
            Assert.IsNotNull (result);
            Assert.IsFalse (result.HasError, result.HasError ? result.Error.Description : null);
            Assert.AreEqual (expected, result.Value);
        }

        static void CheckError (string name, string description, ProcedureResult result)
        {
            Assert.IsNotNull (result);
            Assert.IsTrue (result.HasError);
            Assert.AreEqual (name, result.Error.Exception);
            StringAssert.Contains (description, result.Error.Description);
        }

        static IEnumerable<Step> Steps (params Step[] steps)
        {
            return steps;
        }

        [Test]
        public void AnErrorBeforeTheStepsFailsTheCall ()
        {
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Throws (new ArgumentException ("no operation"));
            var call = new ProcedureCall ("TestService", "BlockingProcedureReturns");
            call.Arguments.Add (new Argument (0, 0));
            CheckError ("ArgumentException", "no operation", RunUpdates (new ProcedureCallContinuation (call), 1));
        }

        [Test]
        public void ANullOperationFailsTheCall ()
        {
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns ((Operation<int>)null);
            var call = new ProcedureCall ("TestService", "BlockingProcedureReturns");
            call.Arguments.Add (new Argument (0, 0));
            CheckError (string.Empty, "returned a null operation", RunUpdates (new ProcedureCallContinuation (call), 1));
        }

        IEnumerable<Step> ActThenWait (List<string> log, bool returns = true)
        {
            log.Add ("act");
            yield return Step.Next;
            log.Add ("resumed");
            if (returns)
                yield return Step.Return (1);
        }

        [Test]
        public void TheFirstStepRunsInTheCall ()
        {
            var log = new List<string> ();
            var call = Returns (ActThenWait (log));
            Assert.IsNull (call.Run ());
            CollectionAssert.AreEqual (new [] { "act" }, log);
            CheckValue (1, call.Run ());
            CollectionAssert.AreEqual (new [] { "act", "resumed" }, log);
        }

        [Test]
        public void AnOperationWithNoStepsCompletesInTheCall ()
        {
            var result = RunUpdates (NoReturn (Steps ()), 1);
            Assert.IsNotNull (result);
            Assert.IsFalse (result.HasValue);
            Assert.IsFalse (result.HasError);
        }

        [Test]
        public void TicksWaitsTheGivenNumberOfUpdates ()
        {
            var call = Returns (Steps (Step.Ticks (3), Step.Return (3)));
            Assert.IsNull (RunUpdates (call, 3));
            CheckValue (3, call.Run ());
        }

        [Test]
        public void TicksOfZeroDoesNotWait ()
        {
            CheckValue (0, RunUpdates (Returns (Steps (Step.Ticks (0), Step.Return (0))), 1));
        }

        [Test]
        public void APausedUpdateIsNotATick ()
        {
            var call = Returns (Steps (Step.Ticks (1), Step.Return (1)));
            Assert.IsNull (call.Run ());
            paused = true;
            Assert.IsNull (RunUpdates (call, 5));
            paused = false;
            CheckValue (1, call.Run ());
        }

        [Test]
        public void NextResumesInAPausedUpdate ()
        {
            paused = true;
            var call = Returns (Steps (Step.Next, Step.Return (1)));
            Assert.IsNull (call.Run ());
            CheckValue (1, call.Run ());
        }

        [Test]
        public void UntilChecksTheConditionInTheCall ()
        {
            CheckValue (2, RunUpdates (Returns (Steps (Step.Until (() => true), Step.Return (2))), 1));
        }

        [Test]
        public void UntilWaitsForTheCondition ()
        {
            var ready = false;
            var call = Returns (Steps (Step.Until (() => ready), Step.Return (2)));
            Assert.IsNull (RunUpdates (call, 10));
            ready = true;
            CheckValue (2, call.Run ());
        }

        [Test]
        public void UntilTimesOut ()
        {
            var call = Returns (Steps (Step.Until (() => false, 2, "It never happened"), Step.Return (2)));
            Assert.IsNull (RunUpdates (call, 2));
            CheckError ("TimeoutException", "It never happened", call.Run ());
        }

        [Test]
        public void UntilTimesOutInTicks ()
        {
            var call = Returns (Steps (Step.Until (() => false, 1, "It never happened"), Step.Return (2)));
            Assert.IsNull (call.Run ());
            paused = true;
            Assert.IsNull (RunUpdates (call, 5));
            paused = false;
            CheckError ("TimeoutException", "It never happened", call.Run ());
        }

        IEnumerable<Step> InUpdate (List<string> log, bool fail)
        {
            yield return Step.Update;
            log.Add ("update");
            if (fail)
                throw new ArgumentException ("failed in the update");
            yield return Step.Return (3);
        }

        [Test]
        public void UpdateRunsTheNextStepsInTheFrameUpdate ()
        {
            var log = new List<string> ();
            var call = Returns (InUpdate (log, false));
            Assert.IsNull (RunUpdates (call, 3));
            CollectionAssert.IsEmpty (log);
            DeferredActions.RunAll ();
            CollectionAssert.AreEqual (new [] { "update" }, log);
            CheckValue (3, call.Run ());
        }

        [Test]
        public void AnErrorInTheFrameUpdateFailsTheCall ()
        {
            var log = new List<string> ();
            var call = Returns (InUpdate (log, true));
            Assert.IsNull (call.Run ());
            DeferredActions.RunAll ();
            CheckError ("ArgumentException", "failed in the update", call.Run ());
        }

        [Test]
        public void AFrameUpdateAfterADisposeDoesNotRunTheSteps ()
        {
            var log = new List<string> ();
            var call = Returns (InUpdate (log, false));
            Assert.IsNull (call.Run ());
            call.Dispose ();
            DeferredActions.RunAll ();
            CollectionAssert.IsEmpty (log);
        }

        [Test]
        public void AValueOfTheWrongType ()
        {
            var call = Returns (Steps (Step.Return ("foo")));
            CheckError (string.Empty, "Expected a value of type System.Int32", RunUpdates (call, 1));
        }

        [Test]
        public void NoValue ()
        {
            var call = Returns (Steps (Step.Next));
            CheckError (string.Empty, "completed without returning a value", RunUpdates (call, 2));
        }

        [Test]
        public void AValueFromAnOperationWithNoReturnType ()
        {
            var call = NoReturn (Steps (Step.Return (1)));
            CheckError (string.Empty, "returned a value, but has no return type", RunUpdates (call, 1));
        }

        [Test]
        public void ANullStep ()
        {
            var call = Returns (Steps (null, Step.Return (1)));
            CheckError ("InvalidOperationException", "yielded null", RunUpdates (call, 1));
        }

        int cleanups;

        IEnumerable<Step> HoldsAResource (Step step)
        {
            try {
                yield return step;
                yield return Step.Return (4);
            } finally {
                cleanups++;
            }
        }

        [Test]
        public void ACompletedOperationIsCleanedUp ()
        {
            cleanups = 0;
            CheckValue (4, RunUpdates (Returns (HoldsAResource (Step.Next)), 2));
            Assert.AreEqual (1, cleanups);
        }

        [Test]
        public void AFailedOperationIsCleanedUp ()
        {
            cleanups = 0;
            var call = Returns (HoldsAResource (Step.Until (() => false, 1, "timed out")));
            CheckError ("TimeoutException", "timed out", RunUpdates (call, 2));
            Assert.AreEqual (1, cleanups);
        }

        [Test]
        public void ADisposedCallCleansUpItsOperation ()
        {
            cleanups = 0;
            var call = Returns (HoldsAResource (Step.Until (() => false)));
            Assert.IsNull (RunUpdates (call, 3));
            Assert.AreEqual (0, cleanups);
            call.Dispose ();
            Assert.AreEqual (1, cleanups);
            call.Dispose ();
            Assert.AreEqual (1, cleanups);
        }

        static ProcedureCallContinuation Set (string property, string value)
        {
            var call = new ProcedureCall ("TestService", "set_" + property);
            call.Arguments.Add (new Argument (0, value));
            return new ProcedureCallContinuation (call);
        }

        [Test]
        public void ASetterIsAnOperation ()
        {
            var log = new List<string> ();
            mock.Setup (x => x.SetOperationProperty ("foo"))
                .Returns (() => Operation.Of (ActThenWait (log, false)));
            var call = Set ("OperationProperty", "foo");
            Assert.IsNull (call.Run ());
            CollectionAssert.AreEqual (new [] { "act" }, log);
            var result = call.Run ();
            Assert.IsNotNull (result);
            Assert.IsFalse (result.HasError);
            Assert.IsFalse (result.HasValue);
        }

        [Test]
        public void AnOperationOfAValueCompletesInTheCall ()
        {
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns (Operation.Return (42));
            var call = new ProcedureCall ("TestService", "BlockingProcedureReturns");
            call.Arguments.Add (new Argument (0, 0));
            CheckValue (42, new ProcedureCallContinuation (call).Run ());
        }

        [Test]
        public void AGetterIsAnOperation ()
        {
            var ready = false;
            mock.Setup (x => x.OperationProperty)
                .Returns (() => Operation.Of<string> (Steps (Step.Until (() => ready), Step.Return ("foo"))));
            var call = new ProcedureCallContinuation (new ProcedureCall ("TestService", "get_OperationProperty"));
            Assert.IsNull (RunUpdates (call, 3));
            ready = true;
            var result = call.Run ();
            Assert.IsNotNull (result);
            Assert.IsFalse (result.HasError);
            Assert.AreEqual ("foo", result.Value);
        }

        [Test]
        public void ADisposedOperationCleansUpInTheContextOfItsCall ()
        {
            var client = new Mock<IClient> ().Object;
            IClient cleanedUpBy = null;
            var operation = Operation.Of (NextWithCleanUp (() => cleanedUpBy = CallContext.Client));
            CallContext.Set (client);
            Assert.IsFalse (operation.Run ());
            CallContext.Clear ();
            operation.Dispose ();
            Assert.AreSame (client, cleanedUpBy);
            Assert.IsNull (CallContext.Client);
        }

        static IEnumerable<Step> NextWithCleanUp (Action cleanUp)
        {
            try {
                yield return Step.Next;
            } finally {
                cleanUp ();
            }
        }
    }
}
