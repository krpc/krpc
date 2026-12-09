using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Scanner;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class ProcedureSignatureTest
    {
        public static global::KRPC.Service.Messages.Stream ReturnsAStream ()
        {
            return null;
        }

        public static IList<global::KRPC.Service.Messages.Stream> ReturnsStreamsInAList ()
        {
            return null;
        }

        public static global::KRPC.Service.Event ReturnsAnEvent ()
        {
            return null;
        }

        public static IList<global::KRPC.Service.Event> ReturnsEventsInAList ()
        {
            return null;
        }

        public static global::KRPC.Service.Call ReturnsACall ()
        {
            return null;
        }

        public static IList<global::KRPC.Service.Call> ReturnsWrappedCallsInAList ()
        {
            return null;
        }

        public static global::KRPC.Service.Messages.Services ReturnsServices ()
        {
            return null;
        }

        public static IList<global::KRPC.Service.Messages.ProcedureCall> ReturnsCallsInAList ()
        {
            return null;
        }

        public static void TakesAProcedureCall (global::KRPC.Service.Messages.ProcedureCall call)
        {
        }

        public static void TakesCallsInADictionary (IDictionary<string, global::KRPC.Service.Messages.ProcedureCall> calls)
        {
        }

        public static void TakesACall (global::KRPC.Service.Call call)
        {
        }

        public static Operation ReturnsAnOperation ()
        {
            return null;
        }

        public static Operation<IList<int>> ReturnsAnOperationOfAList ()
        {
            return null;
        }

        static ProcedureSignature Signature (
            string method, bool isInternal = false, string service = "KRPC",
            ProcedureKind kind = ProcedureKind.Method)
        {
            var handler = new ProcedureHandler (typeof(ProcedureSignatureTest).GetMethod (method), false);
            return new ProcedureSignature (
                service, kind, null, method, 1, string.Empty, handler, GameScene.All, false, string.Empty,
                isInternal);
        }

        [TestCase ("ReturnsAStream", true)]
        [TestCase ("ReturnsAnEvent", false)]
        [TestCase ("ReturnsAnEvent", true)]
        public void ProcedureReturnsAStreamAsItsWholeValue (string method, bool isInternal)
        {
            Assert.DoesNotThrow (() => Signature (method, isInternal));
        }

        [TestCase ("ReturnsStreamsInAList", false)]
        [TestCase ("ReturnsStreamsInAList", true)]
        [TestCase ("ReturnsEventsInAList", false)]
        public void ProcedureReturnsAStream (string method, bool isInternal)
        {
            var exn = Assert.Throws<ServiceException> (() => Signature (method, isInternal));
            StringAssert.Contains ("KRPC." + method, exn.Message);
            StringAssert.Contains ("holds a stream", exn.Message);
        }

        [TestCase ("ReturnsServices")]
        [TestCase ("ReturnsAStream")]
        [TestCase ("ReturnsCallsInAList")]
        [TestCase ("TakesAProcedureCall")]
        [TestCase ("TakesCallsInADictionary")]
        public void PublicProcedureHoldsAMessage (string method)
        {
            var exn = Assert.Throws<ServiceException> (() => Signature (method));
            StringAssert.Contains ("KRPC." + method, exn.Message);
            StringAssert.Contains ("holds a message type", exn.Message);
        }

        [TestCase ("ReturnsServices")]
        [TestCase ("ReturnsCallsInAList")]
        [TestCase ("TakesAProcedureCall")]
        [TestCase ("TakesCallsInADictionary")]
        public void InternalProcedureHoldsAMessage (string method)
        {
            Assert.DoesNotThrow (() => Signature (method, true));
        }

        [TestCase ("TakesACall")]
        [TestCase ("ReturnsAnEvent")]
        public void PublicProcedureHoldsAWrapper (string method)
        {
            Assert.DoesNotThrow (() => Signature (method));
        }

        [TestCase ("ReturnsACall")]
        [TestCase ("ReturnsWrappedCallsInAList")]
        public void ProcedureReturnsACall (string method)
        {
            var exn = Assert.Throws<ServiceException> (() => Signature (method, true));
            StringAssert.Contains ("holds a call", exn.Message);
        }

        [Test]
        public void InternalProcedureOutsideTheKRPCService ()
        {
            var exn = Assert.Throws<ServiceException> (() => Signature ("ReturnsAStream", true, "TestService"));
            StringAssert.Contains ("TestService.ReturnsAStream is internal", exn.Message);
        }

        [Test]
        public void AnOperationReturnsNoValue ()
        {
            var procedure = Signature ("ReturnsAnOperation");
            Assert.IsTrue (procedure.IsOperation);
            Assert.IsFalse (procedure.HasReturnType);
        }

        [Test]
        public void AnOperationReturnsTheValueOfItsSteps ()
        {
            var procedure = Signature ("ReturnsAnOperationOfAList");
            Assert.IsTrue (procedure.IsOperation);
            Assert.AreEqual (typeof(IList<int>), procedure.ReturnSpec.Type);
        }

        [Test]
        public void AGetterReturnsAnOperationOfAValue ()
        {
            var procedure = Signature ("ReturnsAnOperationOfAList", kind: ProcedureKind.Getter);
            Assert.IsTrue (procedure.IsOperation);
            Assert.AreEqual (typeof(IList<int>), procedure.ReturnSpec.Type);
        }

        [Test]
        public void AGetterReturnsAnOperationWithNoValue ()
        {
            var exn = Assert.Throws<ServiceException> (
                () => Signature ("ReturnsAnOperation", kind: ProcedureKind.Getter));
            StringAssert.Contains ("returns an operation with no value, which a getter cannot do", exn.Message);
        }

        [TestCase ("ProcedureNoArgsNoReturn", ProcedureKind.Method, null, "ProcedureNoArgsNoReturn")]
        [TestCase ("get_PropertyWithGet", ProcedureKind.Getter, null, "PropertyWithGet")]
        [TestCase ("set_PropertyWithSet", ProcedureKind.Setter, null, "PropertyWithSet")]
        [TestCase ("TestClass_FloatToString", ProcedureKind.Method, "TestClass", "FloatToString")]
        [TestCase ("TestClass_static_StaticMethod", ProcedureKind.StaticMethod, "TestClass", "StaticMethod")]
        [TestCase ("TestClass_get_IntProperty", ProcedureKind.Getter, "TestClass", "IntProperty")]
        [TestCase ("TestClass_set_IntProperty", ProcedureKind.Setter, "TestClass", "IntProperty")]
        public void KindOfEachNameForm (string name, ProcedureKind kind, string className, string memberName)
        {
            var procedure = Services.Instance.Signatures ["TestService"].Procedures [name];
            Assert.AreEqual (kind, procedure.Kind);
            Assert.AreEqual (className, procedure.ClassName);
            Assert.AreEqual (memberName, procedure.MemberName);
            Assert.AreEqual (name, ProcedureSignature.EncodeName (kind, className, memberName));
        }
    }
}
