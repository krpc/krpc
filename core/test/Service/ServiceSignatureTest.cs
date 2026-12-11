using System;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Scanner;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class ServiceSignatureTest
    {
        static ServiceSignature ServiceWithTestClass ()
        {
            var service = new ServiceSignature (typeof(TestService), 1);
            service.AddTestClass (typeof(TestService.TestClass));
            return service;
        }

        [Test]
        public void ExtensionMemberClashingWithAClassMethod ()
        {
            var service = ServiceWithTestClass ();
            var classType = typeof(TestService.TestClass);
            service.AddClassMethod (classType, classType.GetMethod ("FloatToString"));
            var exn = Assert.Throws<ServiceException> (
                () => service.AddClassExtensionMethod (
                    classType, typeof(InvalidExtensions).GetMethod ("FloatToString")));
            StringAssert.Contains ("InvalidExtensions.FloatToString", exn.Message);
            StringAssert.Contains ("TestService.TestClass_FloatToString", exn.Message);
        }

        [Test]
        public void ExtensionMemberClashingWithAnotherExtensionMember ()
        {
            var service = ServiceWithTestClass ();
            var classType = typeof(TestService.TestClass);
            var method = typeof(TestServiceExtensions).GetMethod ("ExtensionMethod");
            service.AddClassExtensionMethod (classType, method);
            var exn = Assert.Throws<ServiceException> (
                () => service.AddClassExtensionMethod (classType, method));
            StringAssert.Contains ("TestServiceExtensions", exn.Message);
        }

        [Test]
        public void ExtensionPropertyClashingWithAClassProperty ()
        {
            var service = ServiceWithTestClass ();
            var classType = typeof(TestService.TestClass);
            var property = classType.GetProperty ("ClassPropertyAvailableInInheritedGameScene");
            service.AddClassProperty (classType, property);
            var exn = Assert.Throws<ServiceException> (
                () => service.AddClassExtensionProperty (
                    classType,
                    typeof(InvalidExtensions).GetMethod ("SetClassPropertyAvailableInInheritedGameScene")));
            StringAssert.Contains ("TestService.TestClass_get_ClassPropertyAvailableInInheritedGameScene", exn.Message);
            StringAssert.Contains ("the class itself", exn.Message);
        }

        [Test]
        public void PropertySetterMethod ()
        {
            var type = typeof(InvalidPropertySetters);
            Assert.AreEqual (
                type.GetMethod ("SetValid"), ValidationUtils.GetPropertySetter (type.GetProperty ("Valid")));
        }

        [Test]
        public void PropertySetterOfAnOperationGetterTakesItsValue ()
        {
            var type = typeof(InvalidPropertySetters);
            Assert.AreEqual (
                type.GetMethod ("SetOperationGetter"),
                ValidationUtils.GetPropertySetter (type.GetProperty ("OperationGetter")));
        }

        [TestCase ("OperationGetterWithASetAccessor", "has a getter that is an operation, and a set accessor")]
        [TestCase ("WithBoth", "has a setter and a KRPCPropertySetter")]
        [TestCase ("WithTwo", "has more than one KRPCPropertySetter")]
        [TestCase ("WithAWrongType", "is not a setter")]
        [TestCase ("ReturningNothing", "is not a setter")]
        [TestCase ("WithAStaticSetter", "is not a setter")]
        public void InvalidPropertySetter (string property, string message)
        {
            var exn = Assert.Throws<ServiceException> (
                () => ValidationUtils.GetPropertySetter (typeof(InvalidPropertySetters).GetProperty (property)));
            StringAssert.Contains (message, exn.Message);
        }

        [Test]
        public void ExtensionPropertyIdForTheOtherAccessor ()
        {
            var service = ServiceWithTestClass ();
            var exn = Assert.Throws<ServiceException> (
                () => service.AddClassExtensionProperty (
                    typeof(TestService.TestClass), typeof(InvalidExtensions).GetMethod ("GetPropertyWithASetterId")));
            StringAssert.Contains ("sets SetterId, but has no setter", exn.Message);
        }

        [TestCase ("GetPropertyWithAGetterGameScene")]
        [TestCase ("GetPropertyWithASetterGameScene")]
        public void ExtensionPropertyAccessorGameScene (string method)
        {
            var service = ServiceWithTestClass ();
            var exn = Assert.Throws<ServiceException> (
                () => service.AddClassExtensionProperty (
                    typeof(TestService.TestClass), typeof(InvalidExtensions).GetMethod (method)));
            StringAssert.Contains ("sets its game scenes with GameScene", exn.Message);
        }

        [TestCase ("SetPropertyWithANullableFlag")]
        [TestCase ("SetPropertyMarkedNullable")]
        public void ExtensionPropertySetterMarkedNullable (string method)
        {
            var service = ServiceWithTestClass ();
            var exn = Assert.Throws<ServiceException> (
                () => service.AddClassExtensionProperty (
                    typeof(TestService.TestClass), typeof(InvalidExtensions).GetMethod (method)));
            StringAssert.Contains ("it marks its value parameter KRPCNullable", exn.Message);
        }

        [Test]
        public void ExtensionPropertyAccessorsDisagreeOnNullability ()
        {
            var service = ServiceWithTestClass ();
            var classType = typeof(TestService.TestClass);
            var extensions = typeof(InvalidExtensions);
            service.AddClassExtensionProperty (classType, extensions.GetMethod ("GetPropertyWithAMismatchedSetter"));
            var exn = Assert.Throws<ServiceException> (
                () => service.AddClassExtensionProperty (classType, extensions.GetMethod ("SetPropertyWithAMismatchedSetter")));
            StringAssert.Contains ("differ in the property's type or its nullability", exn.Message);
        }

        [TestCase ("GetterGameSceneWithoutAGetter", "sets GetterGameScene, but has no getter")]
        [TestCase ("SetterGameSceneWithoutASetter", "sets SetterGameScene, but has no setter")]
        [TestCase ("NullableGetter", "a property's nullability is set on the property")]
        [TestCase ("NullableGetterElementAndValue", "a property's nullability is set on the property")]
        [TestCase ("NullableSetterValue", "a property's nullability is set on the property")]
        [TestCase ("NullablePropertySetter", "a property's nullability is set on the property")]
        public void InvalidPropertyAccessor (string property, string message)
        {
            var type = typeof(InvalidPropertyAccessors);
            var exn = Assert.Throws<ServiceException> (
                () => ValidationUtils.ValidateKRPCClassProperty (type, type.GetProperty (property)));
            StringAssert.Contains (message, exn.Message);
        }

        [Test]
        public void ExtensionPropertyAccessorPair ()
        {
            var service = ServiceWithTestClass ();
            var classType = typeof(TestService.TestClass);
            var extensions = typeof(TestServiceExtensions);
            service.AddClassExtensionProperty (classType, extensions.GetMethod ("GetExtensionReadWriteProperty"));
            Assert.DoesNotThrow (
                () => service.AddClassExtensionProperty (
                    classType, extensions.GetMethod ("SetExtensionReadWriteProperty")));
        }

        [Test]
        public void ExtensionMemberOnAClassThatIsNotInTheService ()
        {
            var service = new ServiceSignature (typeof(TestService), 1);
            Assert.Throws<ServiceException> (
                () => service.AddClassExtensionMethod (
                    typeof(TestService.TestClass),
                    typeof(TestServiceExtensions).GetMethod ("ExtensionMethod")));
        }
    }

    static class ServiceSignatureTestExtensions
    {
        /// <summary>
        /// Add a class whose members are available in every game scene and require no mod,
        /// unless they set their own.
        /// </summary>
        public static string AddTestClass (this ServiceSignature service, Type classType)
        {
            return service.AddClass (classType, GameScene.All, null);
        }
    }
}
