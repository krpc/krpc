using System;
using System.Linq;
using KRPC.Service.Attributes;
using KRPC.Test.Service;
using KRPC.Utils;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    // These tests count types and members declared across the test assembly, so
    // they depend on the fixtures in KRPC.Test.Service and need updating when
    // fixtures are added there.
    [TestFixture]
    public class ReflectionTest
    {
        [Test]
        public void GetTypeByName ()
        {
            var core = typeof (KRPCServiceAttribute).Assembly;
            Assert.AreEqual (typeof(ReflectionTest), Reflection.GetType ("KRPC.Test.Utils.ReflectionTest", core));
            Assert.AreEqual (typeof(TestService.TestClass), Reflection.GetType ("KRPC.Test.Service.TestService+TestClass", core));
            Assert.AreEqual (typeof(TestService.TestClass), Reflection.GetType ("KRPC.Test.Service.TestService.TestClass", core));
            Assert.IsNull (Reflection.GetType ("KRPC.Test.Utils.NotAType", core));
        }

        [Test]
        public void GetTypeByNameSkipsUnrelatedAssemblies ()
        {
            Assert.IsNull (Reflection.GetType ("NUnit.Framework.TestAttribute", typeof (KRPCServiceAttribute).Assembly));
            Assert.AreEqual (typeof(TestAttribute), Reflection.GetType ("NUnit.Framework.TestAttribute", typeof (TestAttribute).Assembly));
        }

        [Test]
        public void GetTypesWithAttribute ()
        {
            Assert.AreEqual (11, Reflection.GetTypesWith<KRPCServiceAttribute> ().Count ());
            Assert.AreEqual (22, Reflection.GetTypesWith<KRPCClassAttribute> ().Count ());
            Assert.AreEqual (26, Reflection.GetTypesWith<KRPCStructAttribute> ().Count ());
            Assert.AreEqual (0, Reflection.GetTypesWith<KRPCPropertyAttribute> ().Count ());
        }

        [Test]
        public void GetMethodsWithAttribute ()
        {
            Assert.AreEqual (47, Reflection.GetMethodsWith<KRPCProcedureAttribute> (typeof(TestService)).Count ());
            Assert.AreEqual (8, Reflection.GetMethodsWith<KRPCMethodAttribute> (typeof(TestService.TestClass)).Count ());
            Assert.AreEqual (0, Reflection.GetMethodsWith<KRPCProcedureAttribute> (typeof(TestService.TestClass)).Count ());
            Assert.AreEqual (0, Reflection.GetMethodsWith<KRPCProcedureAttribute> (typeof(string)).Count ());
        }

        [Test]
        public void GetStaticClassMethodsWithAttribute ()
        {
            var methods = Reflection.GetStaticClassMethodsWith<KRPCMethodAttribute> ().ToList ();
            Assert.AreEqual (7, methods.Count (x => x.DeclaringType == typeof(TestServiceExtensions)));
            Assert.AreEqual (
                5,
                Reflection.GetStaticClassMethodsWith<KRPCPropertyAttribute> ()
                .Count (x => x.DeclaringType == typeof(TestServiceExtensions)));
            // A class that is not public is searched too, so that the scanner can report the
            // members it puts out of reach, valid or not
            Assert.AreEqual (13, methods.Count (x => x.DeclaringType == typeof(InvalidExtensions)));
            CollectionAssert.Contains (methods.Select (x => x.Name).ToList (), "MethodWithoutThis");
            // Only the assemblies that can declare the attribute are searched
            var assemblies = methods.Select (x => x.DeclaringType.Assembly).Distinct ().ToList ();
            CollectionAssert.DoesNotContain (assemblies, typeof(string).Assembly);
        }

        [Test]
        public void GetPropertiesWithAttribute ()
        {
            Assert.AreEqual (9, Reflection.GetPropertiesWith<KRPCPropertyAttribute> (typeof(TestService)).Count ());
            Assert.AreEqual (4, Reflection.GetPropertiesWith<KRPCPropertyAttribute> (typeof(TestService.TestClass)).Count ());
            Assert.AreEqual (0, Reflection.GetPropertiesWith<KRPCPropertyAttribute> (typeof(string)).Count ());
        }

        [Test]
        public void GetAttribute ()
        {
            var attr = Reflection.GetAttribute<KRPCServiceAttribute> (typeof(TestService3));
            Assert.AreNotEqual (null, attr);
            Assert.AreEqual ("TestService3Name", attr.Name);
            Assert.Throws<ArgumentException> (() => Reflection.GetAttribute<KRPCServiceAttribute> (typeof(TestService.TestClass)));
        }

        [AttributeUsage (AttributeTargets.Class, AllowMultiple = true)]
        sealed class RepeatedAttribute : Attribute
        {
        }

        [Repeated]
        [Repeated]
        static class TwoAttributes
        {
        }

        [Test]
        public void GetAttributeWrongCount ()
        {
            var error = Assert.Throws<ArgumentException> (() => Reflection.GetAttribute<RepeatedAttribute> (typeof(TwoAttributes)));
            StringAssert.Contains ("Expected one RepeatedAttribute", error.Message);
            StringAssert.Contains ("found 2", error.Message);
            error = Assert.Throws<ArgumentException> (() => Reflection.GetAttribute<RepeatedAttribute> (typeof(TestService3)));
            StringAssert.Contains ("found 0", error.Message);
        }

        [Test]
        public void HasAttribute ()
        {
            Assert.IsTrue (Reflection.HasAttribute<KRPCServiceAttribute> (typeof(TestService3)));
            Assert.IsFalse (Reflection.HasAttribute<KRPCServiceAttribute> (typeof(TestService.TestClass)));
        }

        static class TestStaticClass
        {
        }

        sealed class TestNonStaticClass
        {
        }

        public static int TestStaticProperty { get; set; }

        public int TestNonStaticProperty { get; set; }

        public int TestPublicProperty { get; set; }

        public int TestPublicGetProperty { get; private set; }

        public int TestPublicSetProperty { private get; set; }

        [Test]
        public void IsStaticType ()
        {
            Assert.IsTrue (typeof(TestStaticClass).IsStatic ());
            Assert.IsFalse (typeof(TestNonStaticClass).IsStatic ());
        }

        [Test]
        public void IsStaticProperty ()
        {
            Assert.IsTrue (typeof(ReflectionTest).GetProperty ("TestStaticProperty").IsStatic ());
            Assert.IsFalse (typeof(ReflectionTest).GetProperty ("TestNonStaticProperty").IsStatic ());
        }

        [Test]
        public void IsPublicProperty ()
        {
            Assert.IsTrue (typeof(ReflectionTest).GetProperty ("TestPublicProperty").IsPublic ());
            Assert.IsTrue (typeof(ReflectionTest).GetProperty ("TestPublicGetProperty").IsPublic ());
            Assert.IsTrue (typeof(ReflectionTest).GetProperty ("TestPublicSetProperty").IsPublic ());
        }
    }
}
