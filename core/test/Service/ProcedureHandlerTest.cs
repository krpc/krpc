using System;
using System.Linq;
using KRPC.Service;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class ProcedureHandlerTest
    {
        public static float TestProcedure (int x, float y)
        {
            return x + y;
        }

        public static string TestProcedureWithDefaultArg (int x, string y = "foo")
        {
            return x + y;
        }

        [Test]
        public void SimpleUsage ()
        {
            var handler = new ProcedureHandler (typeof(ProcedureHandlerTest).GetMethod ("TestProcedure"), false);
            Assert.AreEqual (3.14159f, handler.Invoke (null, new object[] { 3, 0.14159f } ));
        }

        [Test]
        public void DefaultArguments ()
        {
            var handler = new ProcedureHandler (typeof(ProcedureHandlerTest).GetMethod ("TestProcedureWithDefaultArg"), false);
            Assert.AreEqual ("42foo", handler.Invoke (null, new object[] { 42, "foo" }));
        }

        [Test]
        public void Properties ()
        {
            var handler = new ProcedureHandler (typeof(ProcedureHandlerTest).GetMethod ("TestProcedure"), false);
            var parameters = handler.Parameters.ToList ();
            Assert.AreEqual (2, parameters.Count);
            Assert.AreEqual ("x", parameters [0].Name);
            Assert.AreEqual ("y", parameters [1].Name);
            Assert.AreEqual (typeof(int), parameters [0].Type);
            Assert.AreEqual (typeof(float), parameters [1].Type);
            Assert.IsFalse (parameters [0].HasDefaultValue);
            Assert.IsFalse (parameters [1].HasDefaultValue);
            Assert.AreEqual (typeof(float), handler.Method.ReturnType);
        }

        [Test]
        public void PropertiesDefaultArgument ()
        {
            var handler = new ProcedureHandler (typeof(ProcedureHandlerTest).GetMethod ("TestProcedureWithDefaultArg"), false);
            var parameters = handler.Parameters.ToList ();
            Assert.AreEqual (2, parameters.Count);
            Assert.AreEqual ("x", parameters [0].Name);
            Assert.AreEqual ("y", parameters [1].Name);
            Assert.AreEqual (typeof(int), parameters [0].Type);
            Assert.AreEqual (typeof(string), parameters [1].Type);
            Assert.IsFalse (parameters [0].HasDefaultValue);
            Assert.IsTrue (parameters [1].HasDefaultValue);
            Assert.AreEqual ("foo", parameters [1].DefaultValue);
            Assert.AreEqual (typeof(string), handler.Method.ReturnType);
        }

        [Test]
        public void ClassMethodSimpleUsage ()
        {
            var instance = new TestService.TestClass ("foo");
            var classType = typeof(TestService.TestClass);
            var handler = new ProcedureHandler (classType.GetMethod ("FloatToString"), false, instanceType: classType);
            Assert.AreEqual ("foo3.14159", handler.Invoke (instance, new object[] { 3.14159f }));
        }

        [Test]
        public void ClassMethodDefaultArguments ()
        {
            var instance = new TestService.TestClass ("foo");
            var classType = typeof(TestService.TestClass);
            var handler = new ProcedureHandler (classType.GetMethod ("IntToString"), false, instanceType: classType);
            Assert.AreEqual ("foo42", handler.Invoke (instance, new object [] { 42 }));
        }

        [Test]
        public void ClassMethodNoInstance ()
        {
            var classType = typeof(TestService.TestClass);
            var handler = new ProcedureHandler (classType.GetMethod ("FloatToString"), false, instanceType: classType);
            Assert.Throws<NullReferenceException> (() => handler.Invoke (null, new object[] { 3.14159f }));
        }

        [Test]
        public void ClassMethodProperties ()
        {
            var classType = typeof(TestService.TestClass);
            var handler = new ProcedureHandler (classType.GetMethod ("FloatToString"), false, instanceType: classType);
            var parameters = handler.Parameters.ToList ();
            Assert.AreEqual (2, parameters.Count);
            Assert.AreEqual ("this", parameters [0].Name);
            Assert.AreEqual ("x", parameters [1].Name);
            Assert.AreEqual (typeof(TestService.TestClass), parameters [0].Type);
            Assert.AreEqual (typeof(float), parameters [1].Type);
            Assert.IsFalse (parameters [0].HasDefaultValue);
            Assert.IsFalse (parameters [1].HasDefaultValue);
            Assert.AreEqual (typeof(string), handler.Method.ReturnType);
        }

        [Test]
        public void ClassMethodPropertiesDefaultArgument ()
        {
            var classType = typeof(TestService.TestClass);
            var handler = new ProcedureHandler (classType.GetMethod ("IntToString"), false, instanceType: classType);
            var parameters = handler.Parameters.ToList ();
            Assert.AreEqual (2, parameters.Count);
            Assert.AreEqual ("this", parameters [0].Name);
            Assert.AreEqual ("x", parameters [1].Name);
            Assert.AreEqual (typeof(TestService.TestClass), parameters [0].Type);
            Assert.AreEqual (typeof(int), parameters [1].Type);
            Assert.IsFalse (parameters [0].HasDefaultValue);
            Assert.IsTrue (parameters [1].HasDefaultValue);
            Assert.AreEqual (typeof(string), handler.Method.ReturnType);
        }

        [Test]
        public void ClassStaticMethod ()
        {
            var classType = typeof(TestService.TestClass);
            var handler = new ProcedureHandler (classType.GetMethod ("StaticMethod"), false);
            Assert.IsFalse (handler.HasInstance);
            Assert.AreEqual ("staticfoo", handler.Invoke (null, new object [] { "foo" }));
        }

        [Test]
        public void ExtensionMethod ()
        {
            var instance = new TestService.TestClass ("foo");
            var method = typeof(TestServiceExtensions).GetMethod ("ExtensionMethod");
            var handler = new ProcedureHandler (method, false, isExtension: true);
            // The instance is passed as argument 0, as it is the first argument of the static call
            Assert.IsFalse (handler.HasInstance);
            Assert.AreEqual ("foo42", handler.Invoke (null, new object [] { instance, 42 }));
        }

        [Test]
        public void ExtensionMethodProperties ()
        {
            var method = typeof(TestServiceExtensions).GetMethod ("ExtensionMethod");
            var handler = new ProcedureHandler (method, false, isExtension: true);
            var parameters = handler.Parameters.ToList ();
            Assert.AreEqual (2, parameters.Count);
            Assert.AreEqual ("this", parameters [0].Name);
            Assert.AreEqual ("x", parameters [1].Name);
            Assert.AreEqual (typeof(TestService.TestClass), parameters [0].Type);
            Assert.AreEqual (typeof(int), parameters [1].Type);
            Assert.IsFalse (parameters [0].HasDefaultValue);
            Assert.IsFalse (parameters [0].Nullable);
            Assert.AreEqual (typeof(string), handler.Method.ReturnType);
        }
    }
}
