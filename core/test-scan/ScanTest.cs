using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Scanner;
using NUnit.Framework;

namespace KRPC.Test.Scan
{
    [TestFixture]
    public class ScanTest
    {
        IDictionary<string, ServiceSignature> services;
        IList<ScanError> errors;

        [SetUp]
        public void SetUp ()
        {
            errors = new List<ScanError> ();
            services = KRPC.Service.Scanner.Scanner.GetServices (errors, new List<string> ());
        }

        void AssertError (string service, string message)
        {
            CollectionAssert.Contains (errors.Select (x => x.ToString ()).ToList (), "In service " + service + ": " + message);
        }

        [Test]
        public void ServiceNestedInAClass ()
        {
            Assert.DoesNotThrow (() => ValidationUtils.ValidateKRPCService (typeof(NotAService.NestedService)));
            Assert.IsTrue (services.ContainsKey ("NestedService"));
            Assert.IsFalse (errors.Any (x => x.Service == "NestedService"));
        }

        [Test]
        public void ServiceNestedInAService ()
        {
            const string message = "KRPCService KRPC.Test.Scan.OuterService+ServiceInAService must not be declared inside another KRPCService";
            var exn = Assert.Throws<ServiceException> (
                () => ValidationUtils.ValidateKRPCService (typeof(OuterService.ServiceInAService)));
            Assert.AreEqual (message, exn.Message);
            Assert.IsFalse (services.ContainsKey ("ServiceInAService"));
            AssertError ("ServiceInAService", message);
        }

        [Test]
        public void EnumerationThatNamesItsServiceInAService ()
        {
            const string message = "KRPCEnum KRPC.Test.Scan.OuterService+EnumThatNamesItsService is declared inside a KRPCService, but has the service name explicitly set";
            var exn = Assert.Throws<ServiceException> (
                () => ValidationUtils.ValidateKRPCEnum (typeof(OuterService.EnumThatNamesItsService)));
            Assert.AreEqual (message, exn.Message);
            AssertError ("OuterService", message);
        }

        [Test]
        public void MessageTypeThatIsNotEncoded ()
        {
            Assert.IsFalse (services ["MessageTypes"].Procedures.ContainsKey ("ReturnsARequestMessage"));
            AssertError ("MessageTypes", "KRPC.Service.Messages.Request is not a valid Procedure return type, in MessageTypes.ReturnsARequestMessage");
        }

        [Test]
        public void TupleOfEightItems ()
        {
            Assert.IsFalse (services ["TupleTypes"].Procedures.ContainsKey ("TakesEightItems"));
            Assert.IsTrue (errors.Any (x => x.Service == "TupleTypes" &&
                x.Message.EndsWith (" is not a valid Procedure parameter type, in TupleTypes.TakesEightItems", System.StringComparison.Ordinal)));
        }

        [TestCase ("WithoutCreate",
            "The default value of parameter x of KRPC.Test.Scan.DefaultValues.WithoutCreate cannot be created, as KRPC.Test.Scan.NoCreate has no public static method Create that takes no arguments")]
        [TestCase ("CreateThrows",
            "The default value of parameter x of KRPC.Test.Scan.DefaultValues.CreateThrows cannot be created, as KRPC.Test.Scan.ThrowingCreate.Create threw System.InvalidOperationException: No value")]
        public void DefaultValueThatCannotBeCreated (string procedure, string message)
        {
            Assert.IsFalse (services ["DefaultValues"].Procedures.ContainsKey (procedure));
            AssertError ("DefaultValues", message);
        }

        [Test]
        public void FirstErrorThrowsWithoutAnErrorList ()
        {
            var exn = Assert.Throws<ServiceException> (() => KRPC.Service.Scanner.Scanner.GetServices ());
            Assert.AreEqual (errors [0].ToString (), exn.Message);
        }
    }
}
