using System.IO;
using System.Linq;
using System.Reflection;
using KRPC.Client.Attributes;
using KRPC.Client.Services.TestService;
using NUnit.Framework;

namespace KRPC.Client.Test
{
    [TestFixture]
    public class TypeEncodingTest
    {
        [Test]
        public void ClassInAnAssemblyLoadedAfterALookup ()
        {
            var attribute = typeof(Circle).GetCustomAttribute<KRPCClassAttribute> ();
            Assert.Contains (typeof(Circle), TypeEncoding.ForClass (attribute.ServiceId, attribute.ClassId).ToList ());
            // A second copy of the generated code, loaded after the ids are known
            var copy = Assembly.Load (File.ReadAllBytes (typeof(Circle).Assembly.Location));
            var copied = copy.GetType (typeof(Circle).FullName);
            Assert.Contains (copied, TypeEncoding.ForClass (attribute.ServiceId, attribute.ClassId).ToList ());
        }
    }
}
