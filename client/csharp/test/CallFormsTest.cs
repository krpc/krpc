using System;
using KRPC.Client.Services.TestService;
using NUnit.Framework;
using KRPCExpression = KRPC.Client.Services.KRPC.Expression;

namespace KRPC.Client.Test
{
    [TestFixture]
    public class CallFormsTest : ServerTestCase
    {
        void Run (Procedure call)
        {
            Connection.Run (KRPCExpression.Call (Connection, call));
        }

        [Test]
        public void GetterByName ()
        {
            var service = Connection.TestService ();
            var obj = service.CreateTestObject ("jeb");
            Assert.AreEqual (
                Connection.GetCall (() => obj.IntProperty).Message,
                Connection.GetCall (obj, nameof (TestClass.IntProperty)).Message);
            Assert.AreEqual (
                Connection.GetCall (() => service.StringProperty).Message,
                Connection.GetCall (service, nameof (Service.StringProperty)).Message);
        }

        [Test]
        public void StreamByName ()
        {
            var obj = Connection.TestService ().CreateTestObject ("jeb");
            obj.IntProperty = 42;
            using (var stream = Connection.AddStream<int> (obj, nameof (TestClass.IntProperty)))
                Assert.AreEqual (42, stream.Get ());
        }

        [Test]
        public void NotAProperty ()
        {
            var obj = Connection.TestService ().CreateTestObject ("jeb");
            Assert.Throws<ArgumentException> (() => Connection.GetCall (obj, "Missing"));
            Assert.Throws<ArgumentException> (
                () => Connection.AddStream<int> (obj, nameof (TestClass.FloatToString)));
            Assert.Throws<ArgumentException> (
                () => Connection.AddEvent (obj, nameof (TestClass.IntProperty)));
        }

        [Test]
        public void SetCallOfAClassProperty ()
        {
            var obj = Connection.TestService ().CreateTestObject ("jeb");
            var call = Connection.GetSetCall (() => obj.IntProperty, 7);
            Assert.AreEqual (
                call.Message, Connection.GetSetCall (obj, nameof (TestClass.IntProperty), 7).Message);
            Assert.AreEqual ("TestClass_set_IntProperty", call.Message.Procedure);
            Run (call);
            Assert.AreEqual (7, obj.IntProperty);
        }

        [Test]
        public void SetCallOfAServiceProperty ()
        {
            var service = Connection.TestService ();
            var call = Connection.GetSetCall (() => service.StringProperty, "foo");
            Assert.AreEqual (
                call.Message, Connection.GetSetCall (service, nameof (Service.StringProperty), "foo").Message);
            Run (call);
            Assert.AreEqual ("foo", service.StringProperty);
        }

        [Test]
        public void SetStream ()
        {
            var obj = Connection.TestService ().CreateTestObject ("jeb");
            using (var stream = Connection.AddSetStream (() => obj.IntProperty, 42)) {
                stream.Get ();
                Assert.AreEqual (42, obj.IntProperty);
            }
        }

        [Test]
        public void SetCallOfAPropertyWithNoSetter ()
        {
            var obj = Connection.TestService ().CreateTestObject ("jeb");
            Assert.Throws<ArgumentException> (
                () => Connection.GetSetCall (() => obj.StringPropertyPrivateSet, "foo"));
            Assert.Throws<ArgumentException> (
                () => Connection.GetSetCall (obj, nameof (TestClass.StringPropertyPrivateSet), "foo"));
            Assert.Throws<ArgumentException> (
                () => Connection.GetSetCall (obj, nameof (TestClass.IntProperty), "foo"));
            Assert.Throws<ArgumentException> (
                () => Connection.GetSetCall (() => obj.IntProperty + 1, 1));
            Assert.Throws<ArgumentException> (
                () => Connection.GetSetCall (() => obj.IntProperty, 1.5));
        }
    }
}
