using KRPC.Service;
using KRPC.Service.Messages;
using NUnit.Framework;

namespace KRPC.Test.Scan
{
    [TestFixture]
    public class ServicesTest
    {
        [Test]
        public void ExceptionTheScanLeftOut ()
        {
            Assert.IsFalse (KRPC.Service.Services.Instance.Signatures ["DroppedException"].Exceptions.ContainsKey ("NotPublicException"));
            var error = KRPC.Service.Services.Instance.HandleException (new NotPublicException ("Not public"));
            Assert.AreEqual (string.Empty, error.Service);
            Assert.AreEqual (string.Empty, error.Exception);
            Assert.AreEqual ("Not public", error.Description);
            Assert.AreEqual (ErrorCategory.Internal, error.Category);
        }

        [Test]
        public void RequestWithAnExceptionTheScanLeftOutFailsOnlyThatCall ()
        {
            CallContext.GameScene = GameScene.Flight;
            var request = new Request { Id = 7 };
            request.Calls.Add (new ProcedureCall ("DroppedException", "Value"));
            request.Calls.Add (new ProcedureCall ("DroppedException", "Throw"));
            request.Calls.Add (new ProcedureCall ("DroppedException", "Value"));
            var response = new RequestContinuation (null, request).Run ();
            Assert.IsFalse (response.HasError);
            Assert.AreEqual (3, response.Results.Count);
            Assert.AreEqual (42, response.Results [0].Value);
            Assert.AreEqual ("Not public", response.Results [1].Error.Description);
            Assert.AreEqual (42, response.Results [2].Value);
        }
    }
}
