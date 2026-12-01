using System;
using System.Collections.Generic;
using Google.Protobuf;
using KRPC.Server.ProtocolBuffers;
using KRPC.Service;
using KRPC.Service.Messages;
using Moq;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class ServicesTest
    {
        static ProcedureCall Call (string service, string procedure, params Argument[] args)
        {
            var call = new ProcedureCall (service, procedure);
            foreach (var arg in args)
                call.Arguments.Add (arg);
            return call;
        }

        static ProcedureCall CallById (string service, string procedure, params Argument[] args)
        {
            var serviceSignature = global::KRPC.Service.Services.Instance.GetServiceSignature (new ProcedureCall (service, procedure));
            var procedureSignature = global::KRPC.Service.Services.Instance.GetProcedureSignature (new ProcedureCall (service, procedure));
            var call = new ProcedureCall (string.Empty, serviceSignature.Id, string.Empty, procedureSignature.Id);
            foreach (var arg in args)
                call.Arguments.Add (arg);
            return call;
        }

        static Argument Arg (uint position, object value)
        {
            return new Argument (position, value);
        }

        static ProcedureResult Run (ProcedureCall call)
        {
            var continuation = new ProcedureCallContinuation(call);
            return continuation.Run();
        }

        static void CheckResultNotEmpty (ProcedureResult result)
        {
            Assert.IsTrue (result.HasValue);
            Assert.IsFalse (result.HasError);
        }

        static void CheckResultEmpty (ProcedureResult result)
        {
            Assert.IsFalse (result.HasValue);
            Assert.IsFalse (result.HasError);
        }

        static void CheckError (string name, string description, ProcedureResult result)
        {
            Assert.IsFalse (result.HasValue);
            Assert.IsTrue (result.HasError);
            Assert.AreEqual (name, result.Error.Exception);
            Assert.AreEqual (description, result.Error.Description);
        }

        static void CheckError (string name, string description, ErrorCategory category, ProcedureResult result)
        {
            CheckError (name, description, result);
            Assert.AreEqual (category, result.Error.Category);
        }

        [SetUp]
        public void SetUp ()
        {
            CallContext.GameScene = GameScene.Flight;
        }

        [Test]
        public void NonExistantService ()
        {
            CheckError (String.Empty, "Service \"NonExistantService\" not found",
                        ErrorCategory.NotFound, Run (Call ("NonExistantService", "NonExistantProcedure")));
        }

        [Test]
        public void NonExistantProcedure ()
        {
            CheckError (String.Empty, "Procedure \"NonExistantProcedure\" not found, " +
                        "in service \"TestService\"", ErrorCategory.NotFound,
                        Run (Call ("TestService", "NonExistantProcedure")));
        }

        [Test]
        public void ProcedureWithoutAttribute ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureWithoutAttribute ());
            CheckError (String.Empty, "Procedure \"ProcedureWithoutAttribute\" not found, " +
                        "in service \"TestService\"",
                        Run (Call ("TestService", "ProcedureWithoutAttribute")));
            mock.Verify (x => x.ProcedureWithoutAttribute (), Times.Never ());
        }

        [Test]
        public void ExecuteCallNoArgsNoReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsNoReturn ());
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureNoArgsNoReturn"));
            mock.Verify (x => x.ProcedureNoArgsNoReturn (), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallNoArgsNoReturnByID ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsNoReturn ());
            TestService.Service = mock.Object;
            var result = Run (CallById ("TestService", "ProcedureNoArgsNoReturn"));
            mock.Verify (x => x.ProcedureNoArgsNoReturn (), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallSingleInvalidArgNoReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.CreateTestObject (It.IsAny<string> ()));
            // should pass a string, not an int
            var request = Call ("TestService", "CreateTestObject", Arg (0, 42));
            CheckError (String.Empty, "Incorrect argument type for parameter value in " +
                        "TestService.CreateTestObject. Expected an argument of type System.String, " +
                        "got System.Int32",
                        ErrorCategory.InvalidArgument, Run (request));
            mock.Verify (x => x.CreateTestObject (It.IsAny<string> ()), Times.Never ());
        }

        [Test]
        public void ExecuteCallNoArgsReturnsNull ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ((string)null);
            TestService.Service = mock.Object;
            CheckError (String.Empty, "Incorrect value returned by TestService.ProcedureNoArgsReturns. " +
                        "Expected a non-null value of type System.String, got null, " +
                        "but the procedure is not marked as nullable.",
                        ErrorCategory.Internal,
                        Run (Call ("TestService", "ProcedureNoArgsReturns")));
            mock.Verify (x => x.ProcedureNoArgsReturns (), Times.Once ());
        }

        [Test]
        public void ExecuteCallNoArgsThrows ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Throws (new ArgumentException ("test exception"));
            TestService.Service = mock.Object;
            CheckError ("ArgumentException", "test exception",
                        Run (Call ("TestService", "ProcedureNoArgsReturns")));
            mock.Verify (x => x.ProcedureNoArgsReturns (), Times.Once ());
        }

        [Test]
        public void ExecuteCallSingleArgNoReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureSingleArgNoReturn (It.IsAny<string> ()))
                .Callback ((string x) => Assert.AreEqual ("foo", x));
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureSingleArgNoReturn", Arg (0, "foo")));
            mock.Verify (x => x.ProcedureSingleArgNoReturn (It.IsAny<string> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallThreeArgsNoReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureThreeArgsNoReturn (
                It.IsAny<string> (),
                It.IsAny<int> (),
                It.IsAny<string> ()))
                        .Callback ((string x,
                                    int y,
                                    string z) => {
                Assert.AreEqual ("foo", x);
                Assert.AreEqual (42, y);
                Assert.AreEqual ("bar", z);
            });
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureThreeArgsNoReturn",
                             Arg (0, "foo"), Arg (1, 42), Arg (2, "bar")));
            mock.Verify (x => x.ProcedureThreeArgsNoReturn (
                It.IsAny<string> (), It.IsAny<int> (), It.IsAny<string> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallNoArgsReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("foo");
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureNoArgsReturns"));
            mock.Verify (x => x.ProcedureNoArgsReturns (), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foo", (string)result.Value);
        }

        [Test]
        public void ExecuteCallArgsReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureSingleArgReturns (It.IsAny<string> ()))
                .Returns ((string x) => x + "bar");
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureSingleArgReturns", Arg (0, "foo")));
            mock.Verify (x => x.ProcedureSingleArgReturns (It.IsAny<string> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foobar", (string)result.Value);
        }

        [Test]
        public void ExecuteCallForPropertyGetter ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.PropertyWithGet).Returns ("foo");
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "get_PropertyWithGet"));
            mock.Verify (x => x.PropertyWithGet, Times.Once ());
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foo", (string)result.Value);
        }

        [Test]
        public void ExecuteCallForPropertySetter ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.SetupSet (x => x.PropertyWithSet = "foo");
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "set_PropertyWithSet", Arg (0, "foo")));
            mock.VerifySet (x => x.PropertyWithSet = "foo", Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallWithObjectReturn ()
        {
            var instance = new TestService.TestClass ("foo");
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.CreateTestObject ("foo")).Returns (instance);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "CreateTestObject", Arg (0, "foo")));
            mock.Verify (x => x.CreateTestObject (It.IsAny<string> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            Assert.AreEqual (instance, (TestService.TestClass)result.Value);
        }

        [Test]
        public void ExecuteCallWithObjectParameter ()
        {
            var instance = new TestService.TestClass ("foo");
            ObjectStore.Instance.AddInstance (instance);
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.DeleteTestObject (It.IsAny<TestService.TestClass> ()))
                .Callback ((TestService.TestClass x) => Assert.AreSame (instance, x));
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "DeleteTestObject", Arg (0, instance)));
            mock.Verify (x => x.DeleteTestObject (It.IsAny<TestService.TestClass> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallWithNullObjectParameterAndReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoTestObject (It.IsAny<TestService.TestClass> ()))
                .Callback ((TestService.TestClass x) => Assert.AreEqual (null, x))
                .Returns ((TestService.TestClass x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoTestObject", Arg (0, null)));
            //mock.Verify (x => x.EchoTestObject (It.IsAny<TestService.TestClass> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallWithNullReturnWhenNotAllowed ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ReturnNullWhenNotAllowed ())
                .Returns (() => null);
            TestService.Service = mock.Object;
            CheckError (String.Empty, "Incorrect value returned by TestService.ReturnNullWhenNotAllowed. " +
                        "Expected a non-null value of type KRPC.Test.Service.TestService+TestClass, " +
                        "got null, but the procedure is not marked as nullable.",
                        Run (Call ("TestService", "ReturnNullWhenNotAllowed")));
            mock.Verify (x => x.ReturnNullWhenNotAllowed (), Times.Once ());
        }

        [Test]
        public void ExecuteCallWithNullArgumentToNonNullableParameter ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.DeleteTestObject (It.IsAny<TestService.TestClass> ()));
            TestService.Service = mock.Object;
            CheckError (String.Empty, "Incorrect argument type for parameter obj in " +
                        "TestService.DeleteTestObject. Expected an argument of type " +
                        "KRPC.Test.Service.TestService+TestClass, got null",
                        ErrorCategory.InvalidArgument,
                        Run (Call ("TestService", "DeleteTestObject", Arg (0, null))));
            mock.Verify (x => x.DeleteTestObject (It.IsAny<TestService.TestClass> ()), Times.Never ());
        }

        [Test]
        public void ExecuteCallWithNullArgumentToAPropertySetterMarkedNullable ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.SetupSet (x => x.NullableByAttributeProperty = null);
            TestService.Service = mock.Object;
            var result = Run (
                Call ("TestService", "set_NullableByAttributeProperty", Arg (0, null)));
            CheckResultEmpty (result);
            mock.VerifySet (x => x.NullableByAttributeProperty = null, Times.Once ());
        }

        [Test]
        public void ExecuteCallWithNullableStringArgumentAndReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableString (It.IsAny<string> ()))
                .Callback ((string x) => Assert.IsNull (x))
                .Returns ((string x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNullableString", Arg (0, null)));
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallWithNullableIntArgumentAndReturnNull ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableInt (It.IsAny<int?> ()))
                .Callback ((int? x) => Assert.IsFalse (x.HasValue))
                .Returns ((int? x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNullableInt", Arg (0, null)));
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallWithNullableIntArgumentAndReturnValue ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableInt (It.IsAny<int?> ()))
                .Callback ((int? x) => Assert.AreEqual (42, x))
                .Returns ((int? x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNullableInt", Arg (0, 42)));
            CheckResultNotEmpty (result);
            Assert.AreEqual (42, (int)result.Value);
        }

        [Test]
        public void ExecuteCallWithNullableEnumArgumentAndReturnNull ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableEnum (It.IsAny<TestService.TestEnum?> ()))
                .Callback ((TestService.TestEnum? x) => Assert.IsFalse (x.HasValue))
                .Returns ((TestService.TestEnum? x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNullableEnum", Arg (0, null)));
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallWithNullableEnumArgumentAndReturnValue ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableEnum (It.IsAny<TestService.TestEnum?> ()))
                .Callback ((TestService.TestEnum? x) => Assert.AreEqual (TestService.TestEnum.Y, x))
                .Returns ((TestService.TestEnum? x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNullableEnum", Arg (0, TestService.TestEnum.Y)));
            CheckResultNotEmpty (result);
            Assert.AreEqual (TestService.TestEnum.Y, (TestService.TestEnum)result.Value);
        }

        [Test]
        public void ExecuteCallWithNullableListArgumentAndReturnNull ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableList (It.IsAny<IList<string>> ()))
                .Callback ((IList<string> l) => Assert.IsNull (l))
                .Returns ((IList<string> l) => l);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNullableList", Arg (0, null)));
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallWithNullableListArgumentAndReturnValue ()
        {
            var list = new List<string> { "foo", "bar" };
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNullableList (It.IsAny<IList<string>> ()))
                .Callback ((IList<string> l) => CollectionAssert.AreEqual (list, l))
                .Returns ((IList<string> l) => l);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNullableList", Arg (0, list)));
            CheckResultNotEmpty (result);
            CollectionAssert.AreEqual (list, (IList<string>)result.Value);
        }

        [Test]
        public void ExecuteCallForObjectMethod ()
        {
            var instance = new TestService.TestClass ("alpha");
            const float arg = 3.14159f;
            var result = Run (Call ("TestService", "TestClass_FloatToString", Arg (0, instance), Arg (1, arg)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("alpha3.14159", (string)result.Value);
        }

        [Test]
        public void ExecuteCallForObjectMethodWithObjectParameter ()
        {
            var instance = new TestService.TestClass ("gamma");
            var arg = new TestService.TestClass ("beta");
            var result = Run (Call ("TestService", "TestClass_ObjectToString", Arg (0, instance), Arg (1, arg)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("gammabeta", (string)result.Value);
        }

        [Test]
        public void ExecuteCallForClassPropertyGetter ()
        {
            var instance = new TestService.TestClass ("alpha");
            instance.IntProperty = 42;
            var result = Run (Call ("TestService", "TestClass_get_IntProperty", Arg (0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual (42, (int)result.Value);
        }

        [Test]
        public void ExecuteCallForClassPropertySetter ()
        {
            var instance = new TestService.TestClass ("alpha");
            instance.IntProperty = 42;
            var result = Run (Call ("TestService", "TestClass_set_IntProperty", Arg (0, instance), Arg (1, 1337)));
            CheckResultEmpty (result);
            Assert.AreEqual (1337, instance.IntProperty);
        }

        [Test]
        public void ExecuteCallForClassStaticMethod ()
        {
            var result = Run (Call ("TestService", "TestClass_static_StaticMethod", Arg (0, "beta")));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("staticbeta", (string)result.Value);
        }

        [Test]
        public void ExecuteCallForNullableObjectMethodWithNull ()
        {
            var instance = new TestService.TestClass ("alpha");
            var result = Run (Call ("TestService", "TestClass_EchoNullableObject",
                             Arg (0, instance), Arg (1, null)));
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallOptionalNullArgExplicitNull ()
        {
            // A null default makes the parameter nullable, so passing null explicitly is accepted
            // as well as omitting the argument (see ExecuteCallOptionalNullArg).
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureOptionalNullArg (It.IsAny<TestService.TestClass> ()))
                .Callback ((TestService.TestClass x) => Assert.IsNull (x));
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureOptionalNullArg", Arg (0, null)));
            mock.Verify (x => x.ProcedureOptionalNullArg (It.IsAny<TestService.TestClass> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallForClassStaticNullableMethod ()
        {
            var result = Run (Call ("TestService", "TestClass_static_StaticNullableMethod", Arg (0, null)));
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallSetNullablePropertyToNull ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.SetupSet (x => x.NullableProperty = null);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "set_NullableProperty", Arg (0, null)));
            mock.VerifySet (x => x.NullableProperty = null, Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallGetNullablePropertyReturningNull ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.NullableProperty).Returns ((string)null);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "get_NullableProperty"));
            CheckResultNotEmpty (result);
            Assert.IsNull (result.Value);
        }

        [Test]
        public void ExecuteCallGetNonNullablePropertyReturningNull ()
        {
            // A property getter is a return: a null read from a property not marked nullable is
            // rejected, exactly like a null return from a non-nullable procedure.
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.PropertyWithGet).Returns ((string)null);
            TestService.Service = mock.Object;
            CheckError (String.Empty, "Incorrect value returned by TestService.get_PropertyWithGet. " +
                        "Expected a non-null value of type System.String, got null, " +
                        "but the procedure is not marked as nullable.",
                        Run (Call ("TestService", "get_PropertyWithGet")));
            mock.Verify (x => x.PropertyWithGet, Times.Once ());
        }

        [Test]
        public void ExecuteCallSetNonNullablePropertyToNull ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.SetupSet (x => x.PropertyWithSet = It.IsAny<string> ());
            TestService.Service = mock.Object;
            CheckError (String.Empty, "Incorrect argument type for parameter value in " +
                        "TestService.set_PropertyWithSet. Expected an argument of type " +
                        "System.String, got null",
                        Run (Call ("TestService", "set_PropertyWithSet", Arg (0, null))));
            mock.VerifySet (x => x.PropertyWithSet = It.IsAny<string> (), Times.Never ());
        }

        [Test]
        public void ExecuteCallSetNullableClassPropertyToNull ()
        {
            var instance = new TestService.TestClass ("alpha");
            instance.ObjectProperty = new TestService.TestClass ("initial");
            var result = Run (Call ("TestService", "TestClass_set_ObjectProperty",
                             Arg (0, instance), Arg (1, null)));
            CheckResultEmpty (result);
            Assert.IsNull (instance.ObjectProperty);
        }

        [Test]
        public void ExecuteCallWithClassTypeParameterFromDifferentService ()
        {
            var instance = new TestService.TestClass ("alpha");
            instance.IntProperty = 42;
            ObjectStore.Instance.AddInstance (instance);
            var result = Run (Call ("TestService2", "ClassTypeFromOtherServiceAsParameter", Arg (0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual (42, (int)result.Value);
        }

        [Test]
        public void ExecuteCallWithClassTypeReturnFromDifferentService ()
        {
            var result = Run (Call ("TestService2", "ClassTypeFromOtherServiceAsReturn", Arg (0, "alpha")));
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            var obj = (TestService.TestClass)result.Value;
            Assert.AreEqual ("alpha", obj.Value);
        }

        [Test]
        public void ExecuteCallSingleOptionalArgNoReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureSingleOptionalArgNoReturn (It.IsAny<string> ()))
                .Callback ((string x) => Assert.AreEqual (x, "foo"));
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureSingleOptionalArgNoReturn"));
            mock.Verify (x => x.ProcedureSingleOptionalArgNoReturn (It.IsAny<string> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallThreeOptionalArgs ()
        {
            const float arg0 = 3.14159f;
            const int arg2 = 42;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureThreeOptionalArgsNoReturn (
                It.IsAny<float> (),
                It.IsAny<string> (),
                It.IsAny<int> ()))
                .Callback ((float x,
                            string y,
                            int z) => {
                Assert.AreEqual (arg0, x);
                Assert.AreEqual ("alpha", y);
                Assert.AreEqual (arg2, z);
            });
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureThreeOptionalArgsNoReturn",
                             Arg (2, arg2), Arg (0, arg0)));
            mock.Verify (x => x.ProcedureThreeOptionalArgsNoReturn (
                It.IsAny<float> (),
                It.IsAny<string> (),
                It.IsAny<int> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallOptionalNullArg ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureOptionalNullArg (It.IsAny<TestService.TestClass> ()))
                .Callback ((TestService.TestClass x) => Assert.AreEqual (x, null));
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureOptionalNullArg"));
            mock.Verify (x => x.ProcedureOptionalNullArg (It.IsAny<TestService.TestClass> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallMissingArgs ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureThreeOptionalArgsNoReturn (
                It.IsAny<float> (), It.IsAny<string> (), It.IsAny<int> ()));
            TestService.Service = mock.Object;
            CheckError (String.Empty, "Argument not specified for parameter x in " +
                        "TestService.ProcedureThreeOptionalArgsNoReturn",
                        ErrorCategory.InvalidArgument,
                        Run (Call ("TestService", "ProcedureThreeOptionalArgsNoReturn")));
            mock.Verify (x => x.ProcedureThreeOptionalArgsNoReturn (
                It.IsAny<float> (), It.IsAny<string> (), It.IsAny<int> ()), Times.Never ());
        }

        [Test]
        public void ExecuteCallSingleEnumArgNoReturn ()
        {
            var arg = TestService.TestEnum.Y;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureEnumArg (It.IsAny<TestService.TestEnum> ()))
                .Callback ((TestService.TestEnum x) => Assert.AreEqual (TestService.TestEnum.Y, x));
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureEnumArg", Arg (0, arg)));
            mock.Verify (x => x.ProcedureEnumArg (It.IsAny<TestService.TestEnum> ()), Times.Once ());
            CheckResultEmpty (result);
        }

        [Test]
        public void ExecuteCallNoArgEnumReturn ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureEnumReturn ()).Returns (TestService.TestEnum.Z);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "ProcedureEnumReturn"));
            mock.Verify (x => x.ProcedureEnumReturn (), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.AreEqual (TestService.TestEnum.Z, (TestService.TestEnum)result.Value);
        }

        [Test]
        public void ExecuteCallSingleInvalidEnumArgNoReturn ()
        {
            const int arg = 9999;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureEnumArg (It.IsAny<TestService.TestEnum> ()));
            TestService.Service = mock.Object;
            CheckError (String.Empty, "Incorrect argument type for parameter x in TestService.ProcedureEnumArg. " +
                        "Expected an argument of type KRPC.Test.Service.TestService+TestEnum, got System.Int32",
                        Run (Call ("TestService", "ProcedureEnumArg", Arg (0, arg))));
            mock.Verify (x => x.ProcedureEnumArg (It.IsAny<TestService.TestEnum> ()), Times.Never ());
        }

        int BlockingProcedureNoReturnFnCount;

        void BlockingProcedureNoReturnFn (int n)
        {
            BlockingProcedureNoReturnFnCount++;
            if (n == 0)
                return;
            throw new YieldException<Action> (() => BlockingProcedureNoReturnFn(n - 1));
        }

        int BlockingProcedureReturnsFnCount;

        int BlockingProcedureReturnsFn (int n, int sum)
        {
            BlockingProcedureReturnsFnCount++;
            if (n == 0)
                return sum;
            throw new YieldException<Func<int>> (() => BlockingProcedureReturnsFn(n - 1, sum + n));
        }

        // A string followed by a byte it does not use
        static Schema.KRPC.ProcedureCall UndecodableCall ()
        {
            var call = new Schema.KRPC.ProcedureCall { Service = "TestService", Procedure = "ProcedureSingleArgReturns" };
            call.Arguments.Add (new Schema.KRPC.Argument {
                Position = 0,
                Value = ByteString.CopyFrom (new byte [] { 1, 0x61, 0 })
            });
            return call;
        }

        // A call to ProcedureSingleArgReturns with a string argument at each position
        static Schema.KRPC.ProcedureCall CallWithPositions (params uint [] positions)
        {
            var call = new Schema.KRPC.ProcedureCall { Service = "TestService", Procedure = "ProcedureSingleArgReturns" };
            foreach (var position in positions) {
                call.Arguments.Add (new Schema.KRPC.Argument {
                    Position = position,
                    Value = ByteString.CopyFrom (new byte [] { 1, 0x61 })
                });
            }
            return call;
        }

        // Runs the call between two valid calls, and returns the error it fails with
        static Error RunFailingCall (Schema.KRPC.ProcedureCall call)
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("foo");
            TestService.Service = mock.Object;
            var valid = new Schema.KRPC.ProcedureCall { Service = "TestService", Procedure = "ProcedureNoArgsReturns" };
            var request = new Schema.KRPC.Request { Id = 7 };
            request.Calls.Add (valid);
            request.Calls.Add (call);
            request.Calls.Add (valid);
            var response = new RequestContinuation (null, request.ToMessage ()).Run ();
            // Decoded off the game thread, the call fails the same way
            var offGameThread = request.ToMessageOffGameThread ();
            offGameThread.DecodeRemaining ();
            var otherResponse = new RequestContinuation (null, offGameThread).Run ();
            Assert.AreEqual (response.Results [1].Error.Exception, otherResponse.Results [1].Error.Exception);
            Assert.AreEqual (response.Results [1].Error.Description, otherResponse.Results [1].Error.Description);
            mock.Verify (x => x.ProcedureNoArgsReturns (), Times.Exactly (4));
            Assert.AreEqual (7, response.Id);
            Assert.IsFalse (response.HasError);
            Assert.AreEqual (3, response.Results.Count);
            Assert.AreEqual ("foo", response.Results [0].Value);
            Assert.IsTrue (response.Results [1].HasError);
            Assert.AreEqual ("foo", response.Results [2].Value);
            return response.Results [1].Error;
        }

        [Test]
        public void HandleRequestWithAnUndecodableArgumentFailsOnlyThatCall ()
        {
            Assert.AreEqual ("ArgumentException", RunFailingCall (UndecodableCall ()).Exception);
        }

        [TestCase (1u)]
        [TestCase (uint.MaxValue)]
        public void HandleRequestWithAnArgumentPositionOutOfRangeFailsOnlyThatCall (uint position)
        {
            var error = RunFailingCall (CallWithPositions (position));
            Assert.AreEqual ("ArgumentException", error.Exception);
            Assert.AreEqual (
                "Argument position " + position + " out of range for TestService.ProcedureSingleArgReturns",
                error.Description);
        }

        [Test]
        public void HandleRequestWithADuplicateArgumentPositionFailsOnlyThatCall ()
        {
            var error = RunFailingCall (CallWithPositions (0, 0));
            Assert.AreEqual ("ArgumentException", error.Exception);
            Assert.AreEqual (
                "Duplicate argument position 0 for TestService.ProcedureSingleArgReturns",
                error.Description);
        }

        [TestCase ("AddStream")]
        [TestCase ("Expression_static_Call")]
        public void HandleRequestWithAnArgumentPositionOutOfRangeInANestedCall (string procedure)
        {
            var outer = new Schema.KRPC.ProcedureCall { Service = "KRPC", Procedure = procedure };
            outer.Arguments.Add (new Schema.KRPC.Argument {
                Position = 0,
                Value = CallWithPositions (5).ToByteString ()
            });
            var request = new Schema.KRPC.Request ();
            request.Calls.Add (outer);
            var response = new RequestContinuation (null, request.ToMessage ()).Run ();
            Assert.IsFalse (response.HasError);
            Assert.AreEqual ("ArgumentException", response.Results [0].Error.Exception);
            Assert.AreEqual (
                "Argument position 5 out of range for TestService.ProcedureSingleArgReturns",
                response.Results [0].Error.Description);
        }

        [Test]
        public void HandleExceptionSetsTheIdsOfTheExceptionAndItsService ()
        {
            var services = global::KRPC.Service.Services.Instance;
            var error = services.HandleException (new TestExceptionWithAnId3 ());
            Assert.AreEqual ("TestService3Name", error.Service);
            Assert.AreEqual ("TestExceptionWithAnId3", error.Exception);
            Assert.AreEqual (1234, error.ServiceId);
            Assert.AreEqual (23, error.ExceptionId);
            error = services.HandleException (new System.Exception ("Not a kRPC exception"));
            Assert.AreEqual (string.Empty, error.Exception);
            Assert.AreEqual (0, error.ServiceId);
            Assert.AreEqual (0, error.ExceptionId);
        }

        [TestCase (typeof (System.ArgumentException), ErrorCategory.InvalidArgument)]
        [TestCase (typeof (System.ArgumentNullException), ErrorCategory.InvalidArgument)]
        [TestCase (typeof (System.ArgumentOutOfRangeException), ErrorCategory.InvalidArgument)]
        [TestCase (typeof (global::KRPC.Service.KRPC.ArgumentException), ErrorCategory.InvalidArgument)]
        [TestCase (typeof (System.InvalidOperationException), ErrorCategory.FailedPrecondition)]
        [TestCase (typeof (global::KRPC.Service.KRPC.InvalidOperationException), ErrorCategory.FailedPrecondition)]
        [TestCase (typeof (global::KRPC.Service.KRPC.UnsupportedSceneException), ErrorCategory.FailedPrecondition)]
        [TestCase (typeof (global::KRPC.Service.KRPC.ObjectNotLoadedException), ErrorCategory.FailedPrecondition)]
        [TestCase (typeof (global::KRPC.Service.KRPC.ObjectDestroyedException), ErrorCategory.NotFound)]
        [TestCase (typeof (System.NullReferenceException), ErrorCategory.Internal)]
        [TestCase (typeof (System.Exception), ErrorCategory.Internal)]
        [TestCase (typeof (TestExceptionWithAnId3), ErrorCategory.FailedPrecondition)]
        public void HandleExceptionSetsTheCategory (Type type, ErrorCategory category)
        {
            var exn = (System.Exception)Activator.CreateInstance (type);
            Assert.AreEqual (category, global::KRPC.Service.Services.Instance.HandleException (exn).Category);
        }

        [Test]
        public void HandleRequestWithAnUndecodableCallToStream ()
        {
            var addStream = new Schema.KRPC.ProcedureCall { Service = "KRPC", Procedure = "AddStream" };
            addStream.Arguments.Add (new Schema.KRPC.Argument {
                Position = 0,
                Value = UndecodableCall ().ToByteString ()
            });
            var request = new Schema.KRPC.Request ();
            request.Calls.Add (addStream);
            var response = new RequestContinuation (null, request.ToMessage ()).Run ();
            Assert.IsFalse (response.HasError);
            Assert.AreEqual ("ArgumentException", response.Results [0].Error.Exception);
            Assert.AreEqual (1, response.Results [0].Error.ServiceId);
            Assert.AreEqual (1727780136, response.Results [0].Error.ExceptionId);
        }

        [Test]
        public void HandleBlockingRequestArgsNoReturn ()
        {
            const int num = 42;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureNoReturn (It.IsAny<int> ()))
                .Callback ((int n) => BlockingProcedureNoReturnFn (n));
            TestService.Service = mock.Object;
            var call = Call ("TestService", "BlockingProcedureNoReturn", Arg (0, num));
            BlockingProcedureNoReturnFnCount = 0;
            ProcedureResult result = null;
            var continuation = new ProcedureCallContinuation (call);
            while (result == null) {
                try {
                    result = continuation.Run ();
                } catch (YieldException<ProcedureCallContinuation> e) {
                    continuation = e.Value;
                }
            }
            // Verify the procedure is called once, but the handler function is called multiple times
            mock.Verify (x => x.BlockingProcedureNoReturn (It.IsAny<int> ()), Times.Once ());
            Assert.AreEqual (num + 1, BlockingProcedureNoReturnFnCount);
            CheckResultEmpty (result);
        }

        [Test]
        public void HandleBlockingRequestArgsReturns ()
        {
            const int num = 10;
            const int expectedResult = 55;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns ((int n, int sum) => BlockingProcedureReturnsFn (n, sum));
            TestService.Service = mock.Object;
            var call = Call ("TestService", "BlockingProcedureReturns", Arg (0, num));
            BlockingProcedureReturnsFnCount = 0;
            ProcedureResult result = null;
            var continuation = new ProcedureCallContinuation (call);
            while (result == null) {
                try {
                    result = continuation.Run ();
                } catch (YieldException<ProcedureCallContinuation> e) {
                    continuation = e.Value;
                }
            }
            // Verify the KRPCProcedure is called once, but the handler function is called multiple times
            mock.Verify (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()), Times.Once ());
            Assert.AreEqual (num + 1, BlockingProcedureReturnsFnCount);
            CheckResultNotEmpty (result);
            Assert.AreEqual (expectedResult, (int)result.Value);
        }

        int BlockingProcedureThrowsFnCount;

        int BlockingProcedureThrowsFn (int n)
        {
            BlockingProcedureThrowsFnCount++;
            if (n == 0)
                throw new ArgumentException ("test exception");
            throw new YieldException<Func<int>> (() => BlockingProcedureThrowsFn (n - 1));
        }

        [Test]
        public void HandleBlockingRequestArgsThrows ()
        {
            const int num = 3;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns ((int n, int sum) => BlockingProcedureThrowsFn (n));
            TestService.Service = mock.Object;
            var call = Call ("TestService", "BlockingProcedureReturns", Arg (0, num));
            BlockingProcedureThrowsFnCount = 0;
            ProcedureResult result = null;
            var continuation = new ProcedureCallContinuation (call);
            while (result == null) {
                try {
                    result = continuation.Run ();
                } catch (YieldException<ProcedureCallContinuation> e) {
                    continuation = e.Value;
                }
            }
            // The exception a continuation throws keeps its type and message
            Assert.AreEqual (num + 1, BlockingProcedureThrowsFnCount);
            CheckError ("ArgumentException", "test exception", result);
        }

        [Test]
        public void HandleRequestWithABlockingCallThatThrowsFailsOnlyThatCall ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsReturns ()).Returns ("foo");
            mock.Setup (x => x.BlockingProcedureReturns (It.IsAny<int> (), It.IsAny<int> ()))
                .Returns ((int n, int sum) => BlockingProcedureThrowsFn (n));
            TestService.Service = mock.Object;
            var valid = new Schema.KRPC.ProcedureCall { Service = "TestService", Procedure = "ProcedureNoArgsReturns" };
            var blocking = new Schema.KRPC.ProcedureCall { Service = "TestService", Procedure = "BlockingProcedureReturns" };
            blocking.Arguments.Add (new Schema.KRPC.Argument {
                Position = 0,
                Value = global::KRPC.Server.ProtocolBuffers.Encoder.Encode (3, TypeSpec.Create (typeof (int)))
            });
            var request = new Schema.KRPC.Request { Id = 7 };
            request.Calls.Add (valid);
            request.Calls.Add (blocking);
            request.Calls.Add (valid);
            BlockingProcedureThrowsFnCount = 0;
            var continuation = new RequestContinuation (null, request.ToMessage ());
            Response response = null;
            while (response == null) {
                try {
                    response = continuation.Run ();
                } catch (YieldException<RequestContinuation> e) {
                    continuation = e.Value;
                }
            }
            Assert.AreEqual (4, BlockingProcedureThrowsFnCount);
            mock.Verify (x => x.ProcedureNoArgsReturns (), Times.Exactly (2));
            Assert.AreEqual (7, response.Id);
            Assert.IsFalse (response.HasError);
            Assert.AreEqual (3, response.Results.Count);
            Assert.AreEqual ("foo", response.Results [0].Value);
            CheckError ("ArgumentException", "test exception", response.Results [1]);
            Assert.AreEqual ("foo", response.Results [2].Value);
        }

        [Test]
        public void HandleEchoList ()
        {
            var list = new List<string> { "alpha", "beta", "gamma" };
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoList (It.IsAny<IList<string>> ())).Returns ((IList<string> x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoList", Arg (0, list)));
            mock.Verify (x => x.EchoList (It.IsAny<IList<string>> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            CollectionAssert.AreEqual (list, (IList<string>)result.Value);
        }

        [Test]
        public void HandleEchoDictionary ()
        {
            var dictionary = new Dictionary<int,string> { { 0, "alpha" }, { 1, "beta" }, { 2, "gamma" } };
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoDictionary (It.IsAny<IDictionary<int,string>> ()))
                .Returns ((IDictionary<int,string> x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoDictionary", Arg (0, dictionary)));
            mock.Verify (x => x.EchoDictionary (It.IsAny<IDictionary<int,string>> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            CollectionAssert.AreEquivalent (dictionary, (IDictionary<int,string>)result.Value);
        }

        [Test]
        public void HandleEchoSet ()
        {
            var set = new HashSet<int> { 345, 723, 112 };
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoSet (It.IsAny<HashSet<int>> ())).Returns ((HashSet<int> x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoSet", Arg (0, set)));
            mock.Verify (x => x.EchoSet (It.IsAny<HashSet<int>> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            CollectionAssert.AreEqual (set, (HashSet<int>)result.Value);
        }

        [Test]
        public void HandleEchoTuple ()
        {
            var tuple = Tuple.Create (42, false);
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoTuple (It.IsAny<Tuple<int,bool>> ()))
                .Returns ((Tuple<int,bool> x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoTuple", Arg (0, tuple)));
            mock.Verify (x => x.EchoTuple (It.IsAny<Tuple<int,bool>> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            Assert.AreEqual (tuple, (Tuple<int,bool>)result.Value);
        }

        [Test]
        public void HandleEchoNestedCollection ()
        {
            var list0 = new List<string> { "alpha", "beta" };
            var list1 = new List<string> ();
            var list2 = new List<string> { "gamma", "delta" };
            var collection = new Dictionary<int, IList<string>> { { 0, list0 }, { 1, list1 }, { 2, list2 } };
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoNestedCollection (It.IsAny<IDictionary<int,IList<string>>> ()))
                .Returns ((IDictionary<int,IList<string>> x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoNestedCollection", Arg (0, collection)));
            mock.Verify (x => x.EchoNestedCollection (It.IsAny<IDictionary<int,IList<string>>> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            CollectionAssert.AreEqual (collection, (IDictionary<int, IList<string>>)result.Value);
        }

        [Test]
        public void HandleEchoListOfObjects ()
        {
            var list = new List<TestService.TestClass> {
                new TestService.TestClass ("foo"),
                new TestService.TestClass ("bar")
            };
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.EchoListOfObjects (It.IsAny<IList<TestService.TestClass>> ()))
                .Returns ((IList<TestService.TestClass> x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "EchoListOfObjects", Arg (0, list)));
            mock.Verify (x => x.EchoListOfObjects (It.IsAny<IList<TestService.TestClass>> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.IsNotNull (result.Value);
            CollectionAssert.AreEqual (list, (IList<TestService.TestClass>)result.Value);
        }

        /// <summary>
        /// Test calling a service method that takes an optional tuple as an argument
        /// </summary>
        [Test]
        public void HandleOptionalTupleNotSpecified ()
        {
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.TupleDefault (It.IsAny<Tuple<int,bool>> ()))
                .Returns ((Tuple<int,bool> x) => x);
            TestService.Service = mock.Object;
            var result = Run (Call ("TestService", "TupleDefault"));
            mock.Verify (x => x.TupleDefault (It.IsAny<Tuple<int,bool>> ()), Times.Once ());
            CheckResultNotEmpty (result);
            Assert.AreEqual (TestService.CreateTupleDefault.Create (), result.Value);
        }

        /// <summary>
        /// Test calling a service method that is not available in the current game mode
        /// </summary>
        [Test]
        public void ExecuteCallWrongGameMode ()
        {
            CallContext.GameScene = GameScene.TrackingStation;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureNoArgsNoReturn ());
            TestService.Service = mock.Object;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'TrackingStation'",
                Run (Call ("TestService", "ProcedureNoArgsNoReturn")));
            mock.Verify (x => x.ProcedureNoArgsNoReturn (), Times.Never ());
        }

        [Test]
        public void BaseClassMemberTakesADerivedInstance ()
        {
            CallContext.GameScene = GameScene.EditorVAB;
            var instance = new TestDerivedClass3 ();
            ObjectStore.Instance.AddInstance (instance);
            var result = Run (Call ("TestService3Name", "TestBaseClass3_VirtualMethod", Arg (0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("base", result.Value);
        }

        /// <summary>
        /// Test that a service procedure inherits the game mode its available in
        /// </summary>
        [Test]
        public void ProcedureGameModeInheritedFromService ()
        {
            CallContext.GameScene = GameScene.TrackingStation;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureAvailableInInheritedGameScene ());
            TestService.Service = mock.Object;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'TrackingStation'",
                Run (Call ("TestService", "ProcedureAvailableInInheritedGameScene")));
            mock.Verify (x => x.ProcedureAvailableInInheritedGameScene (), Times.Never ());
            CallContext.GameScene = GameScene.Flight;
            Run (Call ("TestService", "ProcedureAvailableInInheritedGameScene"));
            mock.Verify (x => x.ProcedureAvailableInInheritedGameScene (), Times.Once ());
        }

        /// <summary>
        /// Test that a service procedure can override the inherited the game mode its available in
        /// </summary>
        [Test]
        public void ProcedureGameModeSpecifiedInAttribute ()
        {
            CallContext.GameScene = GameScene.Flight;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.ProcedureAvailableInSpecifiedGameScene ());
            TestService.Service = mock.Object;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'Flight'",
                Run (Call ("TestService", "ProcedureAvailableInSpecifiedGameScene")));
            mock.Verify (x => x.ProcedureAvailableInSpecifiedGameScene (), Times.Never ());
            CallContext.GameScene = GameScene.EditorVAB;
            Run (Call ("TestService", "ProcedureAvailableInSpecifiedGameScene"));
            mock.Verify (x => x.ProcedureAvailableInSpecifiedGameScene (), Times.Once ());
        }

        /// <summary>
        /// Test that a service property inherits the game mode its available in
        /// </summary>
        [Test]
        public void PropertyGameModeInheritedFromService ()
        {
            CallContext.GameScene = GameScene.TrackingStation;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.PropertyAvailableInInheritedGameScene).Returns("foo");
            TestService.Service = mock.Object;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'TrackingStation'",
                Run (Call ("TestService", "get_PropertyAvailableInInheritedGameScene")));
            mock.Verify (x => x.PropertyAvailableInInheritedGameScene, Times.Never ());
            CallContext.GameScene = GameScene.Flight;
            Run (Call ("TestService", "get_PropertyAvailableInInheritedGameScene"));
            mock.Verify (x => x.PropertyAvailableInInheritedGameScene, Times.Once ());
        }

        /// <summary>
        /// Test that a service property can override the inherited the game mode its available in
        /// </summary>
        [Test]
        public void PropertyGameModeSpecifiedInAttribute ()
        {
            CallContext.GameScene = GameScene.Flight;
            var mock = new Mock<ITestService> (MockBehavior.Strict);
            mock.Setup (x => x.PropertyAvailableInSpecifiedGameScene).Returns("foo");
            TestService.Service = mock.Object;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'Flight'",
                Run (Call ("TestService", "get_PropertyAvailableInSpecifiedGameScene")));
            mock.Verify (x => x.PropertyAvailableInSpecifiedGameScene, Times.Never ());
            CallContext.GameScene = GameScene.EditorVAB;
            Run (Call ("TestService", "get_PropertyAvailableInSpecifiedGameScene"));
            mock.Verify (x => x.PropertyAvailableInSpecifiedGameScene, Times.Once ());
        }

        /// <summary>
        /// Test that a class method inherits the game mode its available in
        /// </summary>
        [Test]
        public void ClassMethodGameModeInheritedFromService ()
        {
            var instance = new TestService.TestClass ("alpha");
            CallContext.GameScene = GameScene.TrackingStation;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'TrackingStation'",
                Run (Call ("TestService", "TestClass_MethodAvailableInInheritedGameScene", Arg(0, instance))));
            CallContext.GameScene = GameScene.Flight;
            var result = Run (Call ("TestService", "TestClass_MethodAvailableInInheritedGameScene", Arg(0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foo", result.Value);
        }

        /// <summary>
        /// Test that a class method can override the inherited the game mode its available in
        /// </summary>
        [Test]
        public void ClassMethodGameModeSpecifiedInAttribute ()
        {
            var instance = new TestService.TestClass ("alpha");
            CallContext.GameScene = GameScene.Flight;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'Flight'",
                Run (Call ("TestService", "TestClass_MethodAvailableInSpecifiedGameScene", Arg(0, instance))));
            CallContext.GameScene = GameScene.EditorVAB;
            var result = Run (Call ("TestService", "TestClass_MethodAvailableInSpecifiedGameScene", Arg(0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foo", result.Value);
        }

        /// <summary>
        /// Test that a class property inherits the game mode its available in
        /// </summary>
        [Test]
        public void ClassPropertyGameModeInheritedFromService ()
        {
            var instance = new TestService.TestClass ("alpha");
            CallContext.GameScene = GameScene.TrackingStation;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'TrackingStation'",
                Run (Call ("TestService", "TestClass_get_ClassPropertyAvailableInInheritedGameScene", Arg(0, instance))));
            CallContext.GameScene = GameScene.SpaceCenter;
            var result = Run (Call ("TestService", "TestClass_get_ClassPropertyAvailableInInheritedGameScene", Arg(0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foo", result.Value);
            CallContext.GameScene = GameScene.Flight;
            result = Run (Call ("TestService", "TestClass_get_ClassPropertyAvailableInInheritedGameScene", Arg(0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foo", result.Value);
        }

        /// <summary>
        /// Test that a class property can override the inherited the game mode its available in
        /// </summary>
        [Test]
        public void ClassPropertyGameModeSpecifiedInAttribute ()
        {
            var instance = new TestService.TestClass ("alpha");
            CallContext.GameScene = GameScene.Flight;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'Flight'",
                Run (Call ("TestService", "TestClass_get_ClassPropertyAvailableInSpecifiedGameScene", Arg(0, instance))));
            CallContext.GameScene = GameScene.SpaceCenter;
            CheckError ("UnsupportedSceneException", "Procedure not available in game scene 'SpaceCenter'",
                Run (Call ("TestService", "TestClass_get_ClassPropertyAvailableInSpecifiedGameScene", Arg(0, instance))));
            CallContext.GameScene = GameScene.EditorVAB;
            var result = Run (Call ("TestService", "TestClass_get_ClassPropertyAvailableInSpecifiedGameScene", Arg(0, instance)));
            CheckResultNotEmpty (result);
            Assert.AreEqual ("foo", result.Value);
        }
    }
}
