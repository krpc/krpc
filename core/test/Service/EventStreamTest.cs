using System;
using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Messages;
using Moq;
using NUnit.Framework;
using Expression = KRPC.Service.KRPC.Expression;
using Type = KRPC.Service.KRPC.Type;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class EventStreamTest
    {
        [SetUp]
        public void SetUp ()
        {
            CallContext.GameScene = GameScene.Flight;
        }

        [Test]
        public void TriggersAndResets ()
        {
            var triggered = false;
            var stream = new EventStream (() => triggered);

            // The first update sends that the event has not fired
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.AreEqual (false, stream.Result.Value);
            stream.Sent ();

            stream.UpdateInternal ();
            Assert.IsFalse (stream.Changed);

            triggered = true;
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.AreEqual (true, stream.Result.Value);

            stream.Sent ();
            Assert.IsFalse (stream.Changed);
            Assert.AreEqual (false, stream.Result.Value);
        }

        [Test]
        public void ErrorsAreCaptured ()
        {
            var stream = new EventStream (
                () => { throw new InvalidOperationException ("it went wrong"); });
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.IsFalse (stream.Result.HasValue);
            Assert.IsTrue (stream.Result.HasError);
            StringAssert.Contains ("it went wrong", stream.Result.Error.Description);
            stream.Sent ();
            Assert.IsFalse (stream.Changed);
            Assert.IsTrue (stream.Result.HasError);
        }

        [Test]
        public void AFiringIsSentBeforeAnErrorInTheSameUpdate ()
        {
            var fail = false;
            var stream = new EventStream (() => {
                if (fail)
                    throw new InvalidOperationException ("it went wrong");
                return false;
            });
            stream.UpdateInternal ();
            stream.Sent ();
            fail = true;
            stream.Trigger ();
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.AreEqual (true, stream.Result.Value);
            stream.Sent ();
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.IsTrue (stream.Result.HasError);
            StringAssert.Contains ("it went wrong", stream.Result.Error.Description);
        }

        [Test]
        public void TriggerClearsAnError ()
        {
            var fail = true;
            var stream = new EventStream (() => {
                if (fail)
                    throw new InvalidOperationException ("it went wrong");
                return true;
            });
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Result.HasError);
            stream.Sent ();
            fail = false;
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.IsFalse (stream.Result.HasError);
            Assert.AreEqual (true, stream.Result.Value);
        }

        [TestCase ("AddStream")]
        [TestCase ("AddFunctionStream")]
        [TestCase ("AddEvent")]
        [TestCase ("RunFunction")]
        [TestCase ("RemoveStream")]
        [TestCase ("SetStreamRate")]
        [TestCase ("CompileFunction")]
        public void AnInternalProcedureCannotBeStreamed (string procedure)
        {
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => new ProcedureCallStream (new ProcedureCall ("KRPC", procedure)));
            Assert.AreEqual ("KRPC." + procedure + " is internal, and cannot be streamed.", exn.Message);
        }

        [Test]
        public void AProcedureReturningAnEventCannotBeStreamed ()
        {
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => new ProcedureCallStream (new ProcedureCall ("TestService", "CreateEvent")));
            Assert.AreEqual ("TestService.CreateEvent returns an event, and cannot be streamed.", exn.Message);
        }

        [TestCase ("HoldTick")]
        [TestCase ("NextTick")]
        [TestCase ("ReleaseTick")]
        public void ATickProcedureCannotBeStreamed (string procedure)
        {
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => new ProcedureCallStream (new ProcedureCall ("KRPC", procedure)));
            Assert.AreEqual ("KRPC." + procedure + " cannot be streamed.", exn.Message);
        }

        [Test]
        public void AFunctionEventEndsOnAnObjectNotLoaded ()
        {
            var stream = new EventStream (
                () => { throw new global::KRPC.Service.KRPC.ObjectNotLoadedException ("not loaded"); },
                false);
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Result.HasError);
            StringAssert.Contains ("not loaded", stream.Result.Error.Description);
        }

        [Test]
        public void FunctionEvent ()
        {
            var stream = new EventStream (global::KRPC.Service.KRPC.KRPC.EventCondition (
                Expression.Equal (Expression.ConstantInt (1), Expression.ConstantInt (1))));
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.AreEqual (true, stream.Result.Value);
        }

        [Test]
        public void FunctionEventFiresWhenTheFunctionBecomesTrue ()
        {
            var value = "on";
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns (() => value);
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "ProcedureNoArgsReturns");
            var stream = new EventStream (global::KRPC.Service.KRPC.KRPC.EventCondition (
                Expression.Equal (Expression.Call (call), Expression.ConstantString ("on"))));
            // True at the first update
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.AreEqual (true, stream.Result.Value);
            stream.Sent ();
            // Still true
            stream.UpdateInternal ();
            Assert.IsFalse (stream.Changed);
            value = "off";
            stream.UpdateInternal ();
            Assert.IsFalse (stream.Changed);
            // True again after being false
            value = "on";
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.AreEqual (true, stream.Result.Value);
        }

        [Test]
        public void FunctionEventFromALambdaWithNoParameters ()
        {
            var stream = new EventStream (global::KRPC.Service.KRPC.KRPC.EventCondition (
                Expression.Lambda (new List<Expression> (),
                    Expression.Equal (Expression.ConstantInt (1), Expression.ConstantInt (1)))));
            stream.UpdateInternal ();
            Assert.AreEqual (true, stream.Result.Value);
        }

        [Test]
        public void FunctionThatIsNotBooleanIsRejected ()
        {
            var exn = Assert.Throws<global::KRPC.Service.KRPC.ArgumentException> (
                () => global::KRPC.Service.KRPC.KRPC.AddEvent (Expression.ConstantInt (1)));
            StringAssert.Contains ("must evaluate to a boolean value", exn.Message);
        }

        [Test]
        public void NullableFunctionFiresWhenTrue ()
        {
            var stream = new EventStream (global::KRPC.Service.KRPC.KRPC.EventCondition (
                Expression.Cast (Expression.ConstantBool (true), Type.NullableType (Type.Bool ()))));
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.AreEqual (true, stream.Result.Value);
        }

        [Test]
        public void NullableFunctionEvaluatingToNullIsAnError ()
        {
            var stream = new EventStream (global::KRPC.Service.KRPC.KRPC.EventCondition (
                Expression.ConstantNull (Type.Bool ())));
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.IsTrue (stream.Result.HasError);
            Assert.AreEqual (
                "The function evaluated to null, which an event does not allow",
                stream.Result.Error.Description);
        }

        [Test]
        public void YieldingProcedureIsReported ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns ((int n, int sum) => {
                    throw new YieldException<Func<int>> (() => 0);
                });
            TestService.Service = mock.Object;
            var call = new ProcedureCall ("TestService", "BlockingProcedureReturns");
            call.Arguments.Add (new Argument (0, 1));
            var stream = new EventStream (global::KRPC.Service.KRPC.KRPC.EventCondition (
                Expression.Equal (Expression.Call (call), Expression.ConstantInt (0))));
            stream.UpdateInternal ();
            Assert.IsTrue (stream.Changed);
            Assert.IsTrue (stream.Result.HasError);
            StringAssert.Contains ("paused execution", stream.Result.Error.Description);
            Assert.IsNotNull (stream.Result.Error.StackTrace);
        }
    }
}
