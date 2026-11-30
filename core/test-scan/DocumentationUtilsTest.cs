using KRPC.Service;
using NUnit.Framework;

namespace KRPC.Test.Scan
{
    [TestFixture]
    public class DocumentationUtilsTest
    {
        [TestCase ("<see cref=\"M:KRPC.Test.Scan.Overloads.Format(System.Single)\" />",
            "<see cref=\"M:Overloads.Format\" />")]
        [TestCase ("<see cref=\"M:KRPC.Test.Scan.Overloads.Overloaded.FloatToString(System.Single)\" />",
            "<see cref=\"M:Overloads.Overloaded.FloatToString\" />")]
        public void ResolveCrefToAnOverload (string input, string output)
        {
            Assert.AreEqual (output, DocumentationUtils.ResolveCrefs (input));
        }

        [TestCase ("<see cref=\"M:KRPC.Test.Scan.Overloads.Format(System.Double)\" />")]
        [TestCase ("<see cref=\"M:KRPC.Test.Scan.Overloads.Overloaded.FloatToString(System.Double)\" />")]
        public void ResolveCrefToAnOverloadThatIsNotAKRPCMember (string input)
        {
            var exn = Assert.Throws<DocumentationException> (() => DocumentationUtils.ResolveCrefs (input));
            StringAssert.EndsWith ("is not a kRPC procedure or method", exn.Message);
        }

        [TestCase ("Use <see cref='Format'/> instead.", "Use <see cref=\"M:Overloads.Format\" /> instead.")]
        [TestCase ("Use <see cref='Overloaded.FloatToString'/> instead.",
            "Use <see cref=\"M:Overloads.Overloaded.FloatToString\" /> instead.")]
        public void ResolveDeprecationReasonWithAnOverload (string input, string output)
        {
            Assert.AreEqual (output, DocumentationUtils.ResolveDeprecationReason (input, typeof(Overloads)));
        }
    }
}
