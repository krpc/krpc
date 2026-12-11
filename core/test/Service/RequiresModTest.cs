using System;
using System.Collections.Generic;
using KRPC.Mods;
using KRPC.Service;
using KRPC.Service.Messages;
using NUnit.Framework;
using Expression = KRPC.Service.KRPC.Expression;
using LinqExpression = System.Linq.Expressions.Expression;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class RequiresModTest
    {
        const string NotInstalled = "TestMod is not available: not installed";

        static ProcedureResult Run (string procedure, params Argument[] args)
        {
            var call = new ProcedureCall ("TestServiceMod", procedure);
            foreach (var arg in args)
                call.Arguments.Add (arg);
            return new ProcedureCallContinuation (call).Run ();
        }

        static void CheckValue (object expected, ProcedureResult result)
        {
            Assert.IsFalse (result.HasError, result.HasError ? result.Error.Description : null);
            Assert.AreEqual (expected, result.Value);
        }

        static void CheckError (string description, ProcedureResult result)
        {
            Assert.IsTrue (result.HasError);
            Assert.AreEqual ("InvalidOperationException", result.Error.Exception);
            Assert.AreEqual (description, result.Error.Description);
        }

        [SetUp]
        public void SetUp ()
        {
            CallContext.GameScene = GameScene.Flight;
        }

        [TearDown]
        public void TearDown ()
        {
            TestMod.Unready = null;
            SecondTestMod.Unready = null;
            TestMod.Load (false);
        }

        [Test]
        public void Procedure ()
        {
            TestMod.Load (true);
            CheckValue (42, Run ("get_Number"));
            TestMod.Load (false);
            CheckError (NotInstalled, Run ("get_Number"));
        }

        [Test]
        public void ClassMember ()
        {
            TestMod.Load (true);
            var instance = new TestModClass ();
            CheckValue (44, Run ("TestModClass_get_Number", new Argument (0, instance)));
            TestMod.Load (false);
            CheckError (NotInstalled, Run ("TestModClass_get_Number", new Argument (0, instance)));
        }

        [Test]
        public void BaseClassMember ()
        {
            var instance = new TestModDerivedClass ();
            var call = new ProcedureCall ("TestService3Name", "TestBaseClass3_BaseMethod");
            call.Arguments.Add (new Argument (0, instance));
            TestMod.Load (true);
            CheckValue (null, new ProcedureCallContinuation (call).Run ());
            TestMod.Load (false);
            CheckError (NotInstalled, new ProcedureCallContinuation (call).Run ());
        }

        [Test]
        public void BaseClassMemberInAServerSideFunction ()
        {
            var instance = new TestModDerivedClass ();
            var id = ObjectStore.Instance.AddInstance (instance);
            var expression = Expression.CallWithArguments (
                new global::KRPC.Service.Call (new ProcedureCall ("TestService3Name", "TestBaseClass3_get_BaseProperty")),
                new Dictionary<int, Expression> { { 0, Expression.ConstantObject (id) } });
            var function = LinqExpression.Lambda<Func<int>> (expression).Compile ();
            TestMod.Load (true);
            Assert.AreEqual (0, function ());
            TestMod.Load (false);
            var error = Assert.Throws<InvalidOperationException> (() => function ());
            Assert.AreEqual (NotInstalled, error.Message);
        }

        [Test]
        public void NearestAttribute ()
        {
            TestMod.Load (true);
            CheckError ("OtherTestMod is not available: not installed", Run ("OtherModProcedure"));
        }

        [Test]
        public void AnyMod ()
        {
            TestMod.Load (true);
            CheckValue (45, Run ("AnyModProcedure"));
            TestMod.Load (false);
            CheckError ("OtherTestMod or TestMod is not available: not installed", Run ("AnyModProcedure"));
        }

        [Test]
        public void NotReady ()
        {
            TestMod.Load (true);
            TestMod.Unready = "loading";
            CheckError ("TestMod is not ready: loading", Run ("get_Number"));
            CheckError ("OtherTestMod or TestMod is not available: OtherTestMod not installed; TestMod not ready: loading",
                Run ("AnyModProcedure"));
            TestMod.Unready = null;
            CheckValue (42, Run ("get_Number"));
        }

        [Test]
        public void NotReadyAlternatives ()
        {
            TestMod.Load (true);
            TestMod.Unready = "loading";
            CheckValue (47, Run ("EitherModProcedure"));
            SecondTestMod.Unready = "loading";
            CheckError ("TestMod or SecondTestMod is not ready: loading", Run ("EitherModProcedure"));
        }

        [Test]
        public void AllMods ()
        {
            TestMod.Load (true);
            CheckError ("OtherTestMod is not available: not installed", Run ("AllModsProcedure"));
            TestMod.Load (false);
            CheckError ("TestMod and OtherTestMod are not available: not installed", Run ("AllModsProcedure"));
        }

        [Test]
        public void AvailableIsExempt ()
        {
            TestMod.Load (false);
            CheckValue (false, Run ("get_Available"));
            TestMod.Load (true);
            CheckValue (true, Run ("get_Available"));
        }

        [Test]
        public void BeforeGameScene ()
        {
            TestMod.Load (false);
            CallContext.GameScene = GameScene.None;
            CheckError (NotInstalled, Run ("get_Number"));
        }

        [Test]
        public void ServerSideFunction ()
        {
            TestMod.Load (true);
            var expression = Expression.Call (new global::KRPC.Service.Call (new ProcedureCall ("TestServiceMod", "get_Number")));
            var function = LinqExpression.Lambda<Func<int>> (expression).Compile ();
            Assert.AreEqual (42, function ());
            TestMod.Load (false);
            var error = Assert.Throws<InvalidOperationException> (() => function ());
            Assert.AreEqual (NotInstalled, error.Message);
        }

        [Test]
        public void NotAModAPI ()
        {
            var error = Assert.Throws<ServiceException> (
                () => AttributeUtils.GetRequiredMod (typeof (InvalidRequiresMod).GetMethod ("NotAModAPI"), null));
            Assert.AreEqual (
                "KRPCRequiresMod on Void NotAModAPI() names System.String, which is not a subclass of KRPC.Mods.ModAPI",
                error.Message);
        }

        [Test]
        public void NoMods ()
        {
            var error = Assert.Throws<ServiceException> (
                () => AttributeUtils.GetRequiredMod (typeof (InvalidRequiresMod).GetMethod ("NoMods"), null));
            Assert.AreEqual ("KRPCRequiresMod on Void NoMods() names no integration", error.Message);
        }

        [Test]
        public void Accessor ()
        {
            TestMod.Load (true);
            CheckValue (48, Run ("get_Tuning"));
            CheckError ("OtherTestMod is not available: not installed", Run ("set_Tuning", new Argument (0, 1)));
        }

        [Test]
        public void AccessorInPlaceOfTheProperty ()
        {
            TestMod.Load (true);
            CheckValue (49, Run ("get_Trim"));
            CheckError ("OtherTestMod is not available: not installed", Run ("set_Trim", new Argument (0, 1)));
            SecondTestMod.Unready = "not ready";
            CheckError ("SecondTestMod is not ready: not ready", Run ("get_Trim"));
        }

        [Test]
        public void PropertySetterMethod ()
        {
            TestMod.Load (true);
            CheckValue (50, Run ("get_Gain"));
            CheckError ("OtherTestMod is not available: not installed", Run ("set_Gain", new Argument (0, 1)));
        }

        [Test]
        public void NoConstructor ()
        {
            var error = Assert.Throws<ServiceException> (
                () => AttributeUtils.GetRequiredMod (typeof (InvalidRequiresMod).GetMethod ("NoConstructor"), null));
            Assert.AreEqual (
                "KRPCRequiresMod on Void NoConstructor() names KRPC.Test.Service.NoConstructorTestMod, " +
                "which has no parameterless constructor", error.Message);
        }
    }
}
