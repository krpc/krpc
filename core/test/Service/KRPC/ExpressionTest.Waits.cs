using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Messages;
using Moq;
using NUnit.Framework;
using Expression = KRPC.Service.KRPC.Expression;
using Type = KRPC.Service.KRPC.Type;

namespace KRPC.Test.Service.KRPC
{
    public partial class ExpressionTest
    {
        // A strict mock of the test service, whose BlockingProcedureReturns (n) takes n
        // updates after the call, then returns n
        static Mock<ITestService> MockOperations ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns ((int n, int sum) => Operation.Of<int> (NextThenReturn (n, n)));
            TestService.Service = mock.Object;
            return mock;
        }

        static IEnumerable<Step> NextThenReturn (int updates, int value)
        {
            for (int i = 0; i < updates; i++)
                yield return Step.Next;
            yield return Step.Return (value);
        }

        static Expression Blocking (int n)
        {
            return Expression.Call (BuildProcedureCall ("BlockingProcedureReturns", new Argument (0, n)));
        }

        // Runs a function that completes on the given update, counting the call as the
        // first, and returns its encoded value
        static byte[] RunFunctionOver (int updates, Expression function, IList<byte[]> arguments = null)
        {
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (function, arguments);
            for (int i = 1; i < updates; i++)
                Assert.IsFalse (operation.Run (), "The function completed on update " + i);
            Assert.IsTrue (operation.Run (), "The function did not complete on update " + updates);
            operation.Dispose ();
            return (byte[])operation.Value;
        }

        [Test]
        public void AFunctionWaitsForAnOperation ()
        {
            MockOperations ();
            var function = Expression.Add (Blocking (2), Expression.ConstantInt (1));
            Assert.AreEqual (3, Decode (RunFunctionOver (3, function), typeof (int)));
        }

        [Test]
        public void AFunctionWaitsForAnOperationWithNoValue ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureNoReturn (It.IsAny<int> ()))
                .Returns (() => Operation.Of (Step.Next));
            TestService.Service = mock.Object;
            var function = Expression.Call (BuildProcedureCall ("BlockingProcedureNoReturn", new Argument (0, 1)));
            Assert.AreEqual (0, RunFunctionOver (2, function).Length);
        }

        [Test]
        public void AFunctionCallsAGetterOperation ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.OperationProperty).Returns (() => Operation.Return ("text"));
            TestService.Service = mock.Object;
            var function = Expression.Call (BuildProcedureCall ("get_OperationProperty"));
            Assert.AreEqual ("text", Decode (RunFunctionOver (1, function), typeof (string)));
        }

        [Test]
        public void AnOperandBeforeAWaitKeepsItsValue ()
        {
            var obj = new TestService.TestClass ("waits");
            obj.IntProperty = 1;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns (() => Operation.Of<int> (SetThenReturn (obj)));
            TestService.Service = mock.Object;
            var function = Expression.Add (
                Expression.Call (BuildProcedureCall ("TestClass_get_IntProperty", new Argument (0, obj))),
                Blocking (1));
            Assert.AreEqual (6, Decode (RunFunctionOver (2, function), typeof (int)));
            Assert.AreEqual (10, obj.IntProperty);
        }

        static IEnumerable<Step> SetThenReturn (TestService.TestClass obj)
        {
            obj.IntProperty = 10;
            yield return Step.Next;
            yield return Step.Return (5);
        }

        [Test]
        public void AShortCircuitSkipsAWait ()
        {
            // The strict mock fails any call to the operation
            TestService.Service = new Mock<ITestService> (MockBehavior.Strict).Object;
            var waits = Expression.Equal (Blocking (1), Expression.ConstantInt (1));
            Assert.AreEqual (false, Decode (RunFunctionOver (
                1, Expression.ConditionalAnd (Expression.ConstantBool (false), waits)), typeof (bool)));
            Assert.AreEqual (true, Decode (RunFunctionOver (
                1, Expression.ConditionalOr (Expression.ConstantBool (true), waits)), typeof (bool)));
            Assert.AreEqual (2, Decode (RunFunctionOver (
                1, Expression.Conditional (Expression.ConstantBool (false), Blocking (1), Expression.ConstantInt (2))),
                typeof (int)));
        }

        [Test]
        public void AShortCircuitWaitsForItsRightOperand ()
        {
            MockOperations ();
            var waits = Expression.Equal (Blocking (1), Expression.ConstantInt (1));
            Assert.AreEqual (true, Decode (RunFunctionOver (
                2, Expression.ConditionalAnd (Expression.ConstantBool (true), waits)), typeof (bool)));
            Assert.AreEqual (true, Decode (RunFunctionOver (
                2, Expression.ConditionalOr (Expression.ConstantBool (false), waits)), typeof (bool)));
            Assert.AreEqual (1, Decode (RunFunctionOver (
                2, Expression.Conditional (Expression.ConstantBool (true), Blocking (1), Expression.ConstantInt (2))),
                typeof (int)));
        }

        [Test]
        public void ALoopWaitsOnEachIteration ()
        {
            MockOperations ();
            var i = Expression.Variable ("i", Type.Int ());
            var function = Expression.BlockWithVariables (new List<Expression> { i }, new List<Expression> {
                Expression.Assign (i, Expression.ConstantInt (0)),
                Expression.While (
                    Expression.LessThan (i, Expression.ConstantInt (3)),
                    Expression.Assign (i, Expression.Add (i, Blocking (1)))),
                i
            });
            Assert.AreEqual (3, Decode (RunFunctionOver (4, function), typeof (int)));
        }

        [Test]
        public void AReturnAfterAWait ()
        {
            MockOperations ();
            var function = Expression.Lambda (new List<Expression> (), Expression.While (
                Expression.ConstantBool (true),
                Expression.IfThen (
                    Expression.Equal (Blocking (1), Expression.ConstantInt (1)),
                    Expression.Return (Expression.ConstantInt (7)))));
            Assert.AreEqual (7, Decode (RunFunctionOver (2, function), typeof (int)));
        }

        [Test]
        public void AFunctionWithParametersWaits ()
        {
            MockOperations ();
            var n = Expression.Parameter ("n", Type.Int ());
            var function = Expression.Lambda (
                new List<Expression> { n }, Expression.Add (n, Blocking (2)));
            Assert.AreEqual (6, Decode (RunFunctionOver (
                3, function, new List<byte[]> { Encode (4, typeof (int)) }), typeof (int)));
        }

        [Test]
        public void OperandsWaitInOrder ()
        {
            MockOperations ();
            var function = Expression.Subtract (Blocking (1), Blocking (2));
            Assert.AreEqual (-1, Decode (RunFunctionOver (4, function), typeof (int)));
        }

        [Test]
        public void AWaitUsedTwiceWaitsTwice ()
        {
            MockOperations ();
            var value = Expression.Variable ("value", Type.Int ());
            var shared = Expression.BlockWithVariables (new List<Expression> { value }, new List<Expression> {
                Expression.Assign (value, Blocking (1)),
                value
            });
            var function = Expression.Add (shared, shared);
            Assert.AreEqual (2, Decode (RunFunctionOver (3, function), typeof (int)));
        }

        [Test]
        public void TheKeyOfAnAssignedElementWaits ()
        {
            MockOperations ();
            var values = Expression.Variable ("values", Type.DictionaryType (Type.Int (), Type.Int ()));
            var function = Expression.BlockWithVariables (new List<Expression> { values }, new List<Expression> {
                Expression.Assign (values, Expression.CreateDictionary (
                    new List<Expression> { Expression.ConstantInt (0) },
                    new List<Expression> { Expression.ConstantInt (0) })),
                Expression.Set (values, Blocking (1), Blocking (2)),
                Expression.Get (values, Expression.ConstantInt (1))
            });
            Assert.AreEqual (2, Decode (RunFunctionOver (4, function), typeof (int)));
        }

        [Test]
        public void AnArgumentWaits ()
        {
            var mock = MockOperations ();
            mock.Setup (x => x.EchoNullableInt (It.IsAny<int?> ())).Returns ((int? x) => x);
            var function = Expression.CallWithArguments (
                BuildProcedureCall ("EchoNullableInt"), new Dictionary<int, Expression> { { 0, Blocking (2) } });
            Assert.AreEqual (2, Decode (RunFunctionOver (3, function), typeof (int?)));
        }

        [Test]
        public void AListLoopWaits ()
        {
            MockOperations ();
            var total = Expression.Variable ("total", Type.Int ());
            var x = Expression.Variable ("x", Type.Int ());
            var values = Expression.CreateList (new List<Expression> {
                Expression.ConstantInt (1), Expression.ConstantInt (2) });
            var function = Expression.BlockWithVariables (new List<Expression> { total, x }, new List<Expression> {
                Expression.Assign (total, Expression.ConstantInt (0)),
                Expression.ForEach (x, values, Expression.Assign (
                    total, Expression.Add (total, Expression.Add (x, Blocking (1))))),
                total
            });
            Assert.AreEqual (5, Decode (RunFunctionOver (3, function), typeof (int)));
        }

        [Test]
        public void ASetLoopWaits ()
        {
            MockOperations ();
            var total = IntVariable ("total");
            var x = IntVariable ("x");
            var values = Expression.CreateSet (new HashSet<Expression> {
                Expression.ConstantInt (1), Expression.ConstantInt (2) });
            var function = Expression.BlockWithVariables (new List<Expression> { total, x }, new List<Expression> {
                Expression.Assign (total, Expression.ConstantInt (0)),
                Expression.ForEach (x, values, Expression.Assign (
                    total, Expression.Add (total, Expression.Add (x, Blocking (1))))),
                total
            });
            Assert.AreEqual (5, Decode (RunFunctionOver (3, function), typeof (int)));
        }

        [TestCase (false)]
        [TestCase (true)]
        public void AMatchOrSwitchWaits (bool isSwitch)
        {
            MockOperations ();
            var result = IntVariable ("result");
            var cases = new List<IList<Expression>> {
                new List<Expression> { Expression.ConstantInt (1) },
                new List<Expression> { Expression.ConstantInt (2) }
            };
            var bodies = new List<Expression> {
                Expression.Assign (result, Expression.ConstantInt (10)),
                Expression.Block (new List<Expression> {
                    Expression.Assign (result, Blocking (1)),
                    Expression.Break ()
                })
            };
            var statement = isSwitch
                ? Expression.Switch (Blocking (2), cases, bodies)
                : Expression.While (Expression.ConstantBool (true), Expression.Block (new List<Expression> {
                    Expression.Match (Blocking (2), cases, bodies), Expression.Break () }));
            var function = Expression.BlockWithVariables (new List<Expression> { result }, new List<Expression> {
                Expression.Assign (result, Expression.ConstantInt (0)),
                statement,
                result
            });
            Assert.AreEqual (1, Decode (RunFunctionOver (4, function), typeof (int)));
        }

        [Test]
        public void ANestedFunctionCalledInTwoPlacesWaits ()
        {
            MockOperations ();
            var n = Expression.Parameter ("n", Type.Int ());
            // The return jumps to the end of the nested function's own body
            var addOne = Expression.Lambda (new List<Expression> { n }, Expression.Block (new List<Expression> {
                Expression.IfThen (
                    Expression.Equal (n, Expression.ConstantInt (0)),
                    Expression.Return (Expression.ConstantInt (-1))),
                Expression.Return (Expression.Add (n, Blocking (1)))
            }));
            var function = Expression.Add (
                Expression.Invoke (addOne, new Dictionary<string, Expression> { { "n", Expression.ConstantInt (2) } }),
                Expression.Invoke (addOne, new Dictionary<string, Expression> { { "n", Expression.ConstantInt (3) } }));
            Assert.AreEqual (7, Decode (RunFunctionOver (3, function), typeof (int)));
        }

        [Test]
        public void AFailedOperationFailsTheFunction ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns (() => Operation.Of<int> (NextThenFail ()));
            TestService.Service = mock.Object;
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (Blocking (1));
            Assert.IsFalse (operation.Run ());
            var exn = Assert.Throws<global::KRPC.Service.KRPC.ArgumentException> (() => operation.Run ());
            Assert.AreEqual ("broken", exn.Message);
        }

        static IEnumerable<Step> NextThenFail ()
        {
            yield return Step.Next;
            throw new global::KRPC.Service.KRPC.ArgumentException ("broken");
        }

        [Test]
        public void DisposingAFunctionDisposesItsOperation ()
        {
            var cleanedUp = false;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns (() => Operation.Of<int> (NextWithCleanUp (() => cleanedUp = true)));
            TestService.Service = mock.Object;
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (Blocking (1));
            Assert.IsFalse (operation.Run ());
            Assert.IsFalse (cleanedUp);
            operation.Dispose ();
            Assert.IsTrue (cleanedUp);
        }

        static IEnumerable<Step> NextWithCleanUp (System.Action cleanUp)
        {
            try {
                yield return Step.Next;
                yield return Step.Return (1);
            } finally {
                cleanUp ();
            }
        }

        [Test]
        public void AWaitInANestedFunctionIsRefused ()
        {
            MockOperations ();
            var x = Expression.Parameter ("x", Type.Int ());
            var function = Expression.ToList (Expression.Select (
                Expression.CreateList (new List<Expression> { Expression.ConstantInt (1) }),
                Expression.Lambda (new List<Expression> { x }, Expression.Add (x, Blocking (1)))));
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => global::KRPC.Service.KRPC.KRPC.RunFunction (function));
            StringAssert.Contains ("inside a nested function", exn.Message);
        }

        // A mock whose BlockingProcedureReturns (n) takes an update, then fails for a negative
        // n, and returns n otherwise
        static Mock<ITestService> MockFailingOperations ()
        {
            var mock = MockOperations ();
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns ((int n, int sum) => Operation.Of<int> (n < 0 ? NextThenFail () : NextThenReturn (1, n)));
            return mock;
        }

        static Expression IntVariable (string name)
        {
            return Expression.Variable (name, Type.Int ());
        }

        [Test]
        public void ATryWaitsAndRunsItsFinallyOnce ()
        {
            MockOperations ();
            var result = IntVariable ("result");
            var finished = IntVariable ("finished");
            var function = Expression.BlockWithVariables (new List<Expression> { result, finished }, new List<Expression> {
                Expression.Assign (finished, Expression.ConstantInt (0)),
                Expression.TryFinally (
                    Expression.Assign (result, Expression.Add (Blocking (1), Blocking (2))),
                    Increment (finished)),
                Expression.Add (result, Expression.Multiply (finished, Expression.ConstantInt (10)))
            });
            Assert.AreEqual (13, Decode (RunFunctionOver (4, function), typeof (int)));
        }

        [Test]
        public void ATryInALoopWaitsOnEachIteration ()
        {
            MockOperations ();
            var total = IntVariable ("total");
            var finished = IntVariable ("finished");
            var x = IntVariable ("x");
            var values = Expression.CreateList (new List<Expression> {
                Expression.ConstantInt (1), Expression.ConstantInt (2) });
            var function = Expression.BlockWithVariables (new List<Expression> { total, finished, x }, new List<Expression> {
                Expression.Assign (total, Expression.ConstantInt (0)),
                Expression.Assign (finished, Expression.ConstantInt (0)),
                Expression.ForEach (x, values, Expression.TryFinally (
                    Expression.TryFinally (
                        Expression.Assign (total, Expression.Add (total, Blocking (1))),
                        Increment (finished)),
                    Increment (finished))),
                Expression.Add (total, Expression.Multiply (finished, Expression.ConstantInt (10)))
            });
            Assert.AreEqual (42, Decode (RunFunctionOver (3, function), typeof (int)));
        }

        [Test]
        public void ACatchHandlesAFailedWait ()
        {
            MockFailingOperations ();
            var result = IntVariable ("result");
            var message = Expression.Variable ("message", Type.String ());
            var function = Expression.BlockWithVariables (new List<Expression> { result, message }, new List<Expression> {
                Expression.Assign (result, Expression.ConstantInt (0)),
                Expression.TryCatch (
                    Expression.Assign (result, Blocking (-1)),
                    "KRPC", "ArgumentException", message,
                    Expression.Assign (result, Expression.ConstantInt (-1))),
                Expression.StringConcat (new List<Expression> { message, Expression.ConvertToString (result) })
            });
            Assert.AreEqual ("broken-1", Decode (RunFunctionOver (2, function), typeof (string)));
        }

        [Test]
        public void AHandlerWaits ()
        {
            MockFailingOperations ();
            var result = IntVariable ("result");
            var message = Expression.Variable ("message", Type.String ());
            var function = Expression.BlockWithVariables (new List<Expression> { result, message }, new List<Expression> {
                Expression.Assign (result, Expression.ConstantInt (0)),
                Expression.TryCatchAll (
                    Expression.Assign (result, Blocking (-1)),
                    message,
                    Expression.Assign (result, Blocking (5))),
                Expression.StringConcat (new List<Expression> { message, Expression.ConvertToString (result) })
            });
            Assert.AreEqual ("broken5", Decode (RunFunctionOver (3, function), typeof (string)));
        }

        [Test]
        public void AHandlerOfAnExceptionWithSeveralTypesWaits ()
        {
            MockOperations ();
            var result = IntVariable ("result");
            var tries = IntVariable ("tries");
            var handler = Expression.BlockWithVariables (new List<Expression> { tries }, new List<Expression> {
                Expression.Assign (tries, Expression.ConstantInt (0)),
                Expression.While (
                    Expression.LessThan (tries, Expression.ConstantInt (2)),
                    Expression.Block (new List<Expression> {
                        Expression.WaitTicks (Expression.ConstantInt (1)),
                        Increment (tries)
                    })),
                Expression.Assign (result, tries)
            });
            var function = Expression.BlockWithVariables (new List<Expression> { result }, new List<Expression> {
                Expression.Assign (result, Expression.ConstantInt (0)),
                Expression.TryCatch (
                    Expression.WaitUntil (Expression.ConstantBool (false), Expression.ConstantInt (1)),
                    "KRPC", "TimeoutException", null, handler),
                result
            });
            Assert.AreEqual (2, Decode (RunFunctionOver (4, function), typeof (int)));
        }

        [Test]
        public void AHandlerThatWaitsBreaksOutOfItsLoop ()
        {
            MockOperations ();
            var tries = IntVariable ("tries");
            var handler = Expression.Block (new List<Expression> {
                Expression.WaitTicks (Expression.ConstantInt (1)),
                Expression.Break ()
            });
            var function = Expression.BlockWithVariables (new List<Expression> { tries }, new List<Expression> {
                Expression.Assign (tries, Expression.ConstantInt (0)),
                Expression.While (Expression.ConstantBool (true), Expression.Block (new List<Expression> {
                    Increment (tries),
                    Expression.TryCatch (
                        Expression.WaitUntil (Expression.ConstantBool (false), Expression.ConstantInt (1)),
                        "KRPC", "TimeoutException", null, handler)
                })),
                tries
            });
            Assert.AreEqual (1, Decode (RunFunctionOver (3, function), typeof (int)));
        }

        [Test]
        public void AnUncaughtFailureRunsTheFinallyAndFailsTheFunction ()
        {
            var mock = MockFailingOperations ();
            mock.Setup (x => x.ProcedureNoArgsNoReturn ());
            var function = Expression.TryFinally (
                Blocking (-1), Expression.Call (BuildProcedureCall ("ProcedureNoArgsNoReturn")));
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (function);
            Assert.IsFalse (operation.Run ());
            mock.Verify (x => x.ProcedureNoArgsNoReturn (), Times.Never ());
            Assert.Throws<global::KRPC.Service.KRPC.ArgumentException> (() => operation.Run ());
            mock.Verify (x => x.ProcedureNoArgsNoReturn (), Times.Once ());
        }

        [Test]
        public void DisposingAFunctionRunsItsFinally ()
        {
            var mock = MockOperations ();
            mock.Setup (x => x.ProcedureNoArgsNoReturn ());
            var function = Expression.TryFinally (
                Blocking (1), Expression.Call (BuildProcedureCall ("ProcedureNoArgsNoReturn")));
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (function);
            Assert.IsFalse (operation.Run ());
            mock.Verify (x => x.ProcedureNoArgsNoReturn (), Times.Never ());
            operation.Dispose ();
            mock.Verify (x => x.ProcedureNoArgsNoReturn (), Times.Once ());
        }

        [Test]
        public void AWaitInAFinallyIsRefused ()
        {
            MockOperations ();
            var function = Expression.TryFinally (Expression.ConstantInt (0), Blocking (1));
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => global::KRPC.Service.KRPC.KRPC.RunFunction (function));
            StringAssert.Contains ("inside a finally block", exn.Message);
        }

        [Test]
        public void WaitTicks ()
        {
            var function = Expression.Block (new List<Expression> {
                Expression.WaitTicks (Expression.ConstantInt (2)), Expression.ConstantInt (1) });
            Assert.AreEqual (1, Decode (RunFunctionOver (3, function), typeof (int)));
            function = Expression.Block (new List<Expression> {
                Expression.WaitTicks (Expression.ConstantInt (0)), Expression.ConstantInt (1) });
            Assert.AreEqual (1, Decode (RunFunctionOver (1, function), typeof (int)));
        }

        [Test]
        public void WaitTicksIsGivenAnInteger ()
        {
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => Expression.WaitTicks (Expression.ConstantDouble (1)));
            Assert.AreEqual (
                "Expected an integer for the number of ticks; use a cast to convert a value to one", exn.Message);
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (
                Expression.WaitTicks (Expression.ConstantInt (-1)));
            Assert.Throws<global::KRPC.Service.KRPC.ArgumentOutOfRangeException> (() => operation.Run ());
        }

        [Test]
        public void WaitUntil ()
        {
            var obj = new TestService.TestClass ("waits");
            var value = Expression.Call (BuildProcedureCall ("TestClass_get_IntProperty", new Argument (0, obj)));
            var function = Expression.Block (new List<Expression> {
                Expression.WaitUntil (
                    Expression.GreaterThan (value, Expression.ConstantInt (0)), Expression.ConstantInt (0)),
                value });
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (function);
            Assert.IsFalse (operation.Run ());
            Assert.IsFalse (operation.Run ());
            obj.IntProperty = 3;
            Assert.IsTrue (operation.Run ());
            Assert.AreEqual (3, Decode ((byte[])operation.Value, typeof (int)));
        }

        [Test]
        public void WaitUntilTimesOut ()
        {
            // The timeout is evaluated on the server
            var function = Expression.WaitUntil (Expression.ConstantBool (false),
                Expression.Add (Expression.ConstantInt (1), Expression.ConstantInt (1)));
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (function);
            Assert.IsFalse (operation.Run ());
            Assert.IsFalse (operation.Run ());
            var exn = Assert.Throws<global::KRPC.Service.KRPC.TimeoutException> (() => operation.Run ());
            Assert.AreEqual ("Timed out after 2 ticks waiting for the condition", exn.Message);
        }

        [Test]
        public void WaitUntilIsGivenATimeoutOfZeroOrMore ()
        {
            Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => Expression.WaitUntil (Expression.ConstantBool (false), Expression.ConstantDouble (1)));
            var operation = global::KRPC.Service.KRPC.KRPC.RunFunction (
                Expression.WaitUntil (Expression.ConstantBool (false), Expression.ConstantInt (-1)));
            Assert.Throws<global::KRPC.Service.KRPC.ArgumentOutOfRangeException> (() => operation.Run ());
        }

        [Test]
        public void AWaitUntilConditionCannotWait ()
        {
            MockOperations ();
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => Expression.WaitUntil (
                    Expression.Equal (Blocking (1), Expression.ConstantInt (1)), Expression.ConstantInt (0)));
            Assert.AreEqual ("The condition of WaitUntil cannot wait for an operation", exn.Message);
        }

        [Test]
        public void AStateVariableCannotWaitForItsInitialValue ()
        {
            MockOperations ();
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => Expression.StateVariable ("s", Blocking (1)));
            Assert.AreEqual (
                "A function that waits for an operation cannot be the initial value of a state variable",
                exn.Message);
        }
    }
}
