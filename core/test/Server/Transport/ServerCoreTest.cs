using System.Linq;
using KRPC.Server.Transport;
using KRPC.Service.Messages;
using KRPC.Test.Service;
using NUnit.Framework;

namespace KRPC.Test.Server.Transport
{
    [TestFixture]
    public class ServerCoreTest
    {
        [Test]
        public void Services ()
        {
            var service = ServerCore.Services.Single (x => x.Name == "TestService");
            Assert.IsTrue (service.Procedures.ContainsKey ("ProcedureNoArgsNoReturn"));
        }

        [Test]
        public void Struct ()
        {
            var signature = ServerCore.Struct (typeof (TestService.TestStruct));
            Assert.AreEqual ("TestService.TestStruct", signature.FullyQualifiedName);
            Assert.IsNull (ServerCore.Struct (typeof (string)));
        }

        [Test]
        public void Objects ()
        {
            var instance = new TestService.TestClass ("jeb");
            var id = ServerCore.AddObject (instance);
            Assert.AreSame (instance, ServerCore.GetObject (id));
        }

        [Test]
        public void CallFromASignature ()
        {
            var procedure = ServerCore.Services.Single (x => x.Name == "TestService").Procedures ["ProcedureNoArgsNoReturn"];
            var call = new ProcedureCall (procedure);
            Assert.AreEqual ("TestService", call.Service);
            Assert.AreEqual ("ProcedureNoArgsNoReturn", call.Procedure);
            Assert.AreSame (procedure, call.CachedSignature);
        }
    }
}
