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
            Assert.IsFalse (services ["MessageTypes"].Procedures.ContainsKey ("ReturnsAClassMessage"));
            AssertError ("MessageTypes", "KRPC.Service.Messages.Class is not a valid Procedure return type, in MessageTypes.ReturnsAClassMessage");
        }

        [Test]
        public void TupleOfEightItems ()
        {
            Assert.IsFalse (services ["TupleTypes"].Procedures.ContainsKey ("TakesEightItems"));
            Assert.IsTrue (errors.Any (x => x.Service == "TupleTypes" &&
                x.Message.EndsWith (" is not a valid Procedure parameter type, in TupleTypes.TakesEightItems", System.StringComparison.Ordinal)));
        }
    }
}
