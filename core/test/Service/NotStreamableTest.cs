using KRPC.Service;
using KRPC.Service.Messages;
using NUnit.Framework;
using ScannerType = KRPC.Service.Scanner.Scanner;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class NotStreamableTest
    {
        static bool Streamable (string procedure)
        {
            return Services.Instance.Signatures ["TestServiceNotStreamable"].Procedures [procedure].Streamable;
        }

        [TestCase ("Streamable", true)]
        [TestCase ("CreateClass", true)]
        [TestCase ("NotStreamable", false)]
        [TestCase ("get_Property", false)]
        [TestCase ("set_Property", false)]
        [TestCase ("get_GetterProperty", false)]
        [TestCase ("set_GetterProperty", true)]
        [TestCase ("get_SetterProperty", true)]
        [TestCase ("set_SetterProperty", false)]
        [TestCase ("get_PropertyWithSetterMethod", false)]
        [TestCase ("set_PropertyWithSetterMethod", false)]
        [TestCase ("get_SetterMethodProperty", true)]
        [TestCase ("set_SetterMethodProperty", false)]
        [TestCase ("NotStreamableClass_Method", false)]
        [TestCase ("NotStreamableClass_static_StaticMethod", false)]
        [TestCase ("NotStreamableClass_get_Property", false)]
        [TestCase ("NotStreamableClass_set_Property", false)]
        [TestCase ("NotStreamableClass_ExtensionMethod", false)]
        [TestCase ("NotStreamableClass_get_ExtensionProperty", false)]
        [TestCase ("NotStreamableClass_set_ExtensionProperty", true)]
        public void Attribute (string procedure, bool streamable)
        {
            Assert.AreEqual (streamable, Streamable (procedure));
        }

        [Test]
        public void StreamRefused ()
        {
            var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (
                () => new ProcedureCallStream (new ProcedureCall ("TestServiceNotStreamable", "get_GetterProperty")));
            Assert.AreEqual ("TestServiceNotStreamable.get_GetterProperty cannot be streamed.", exn.Message);
        }

        [Test]
        public void StreamAdded ()
        {
            Assert.DoesNotThrow (
                () => new ProcedureCallStream (new ProcedureCall ("TestServiceNotStreamable", "get_SetterProperty")));
        }

        [Test]
        public void AttributeHasEffect ()
        {
            var service = typeof (TestServiceNotStreamable);
            Assert.IsTrue (ScannerType.MemberAttributesHaveEffect (service.GetMethod ("NotStreamable")));
            Assert.IsTrue (ScannerType.MemberAttributesHaveEffect (service.GetProperty ("Property")));
            Assert.IsTrue (ScannerType.MemberAttributesHaveEffect (service.GetProperty ("GetterProperty").GetGetMethod ()));
            Assert.IsTrue (ScannerType.MemberAttributesHaveEffect (service.GetMethod ("SetSetterMethodProperty")));
            Assert.IsTrue (ScannerType.MemberAttributesHaveEffect (
                typeof (NotStreamableExtensions).GetMethod ("GetExtensionProperty")));
            Assert.IsFalse (ScannerType.MemberAttributesHaveEffect (typeof (NotStreamableHelpers).GetMethod ("NotAnRPC")));
            Assert.IsFalse (ScannerType.MemberAttributesHaveEffect (
                typeof (NotStreamableHelpers).GetProperty ("NotAnRPCProperty").GetGetMethod ()));
            var field = typeof (TestService.TestStruct).GetProperty ("IntField");
            Assert.IsFalse (ScannerType.MemberAttributesHaveEffect (field));
            Assert.IsFalse (ScannerType.MemberAttributesHaveEffect (field.GetGetMethod ()));
        }
    }
}
