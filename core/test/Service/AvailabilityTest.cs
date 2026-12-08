using System;
using KRPC.Service;
using KRPC.Service.Messages;
using NUnit.Framework;
using ScannerType = KRPC.Service.Scanner.Scanner;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class AvailabilityTest
    {
        [SetUp]
        public void SetUp ()
        {
            TestMod.Load (true);
        }

        [TearDown]
        public void TearDown ()
        {
            CallContext.GameScene = GameScene.All;
        }

        [TestCase (typeof(AvailabilityBase), GameScene.Flight)]
        [TestCase (typeof(AvailabilityDerived), GameScene.Flight)]
        [TestCase (typeof(AvailabilityEditorDerived), GameScene.Editor)]
        [TestCase (typeof(AvailabilityUnsetDerived), GameScene.Flight)]
        [TestCase (typeof(TestFlightDerivedClass3), GameScene.Flight)]
        [TestCase (typeof(TestDerivedClass3), GameScene.Editor)]
        [TestCase (typeof(AvailabilityBelowAnUnexposedBase), GameScene.All)]
        public void ClassGameScene (Type type, GameScene gameScene)
        {
            Assert.AreEqual (gameScene, global::KRPC.Service.Services.Instance.GetObjectClass (type).GameScene);
        }

        [TestCase (typeof(AvailabilityBase), true)]
        [TestCase (typeof(AvailabilityDerived), true)]
        [TestCase (typeof(AvailabilityEditorDerived), true)]
        [TestCase (typeof(AvailabilityBelowAnUnexposedBase), true)]
        [TestCase (typeof(TestModDerivedClass), true)]
        [TestCase (typeof(TestDerivedClass3), false)]
        public void ClassRequiredMods (Type type, bool required)
        {
            Assert.AreEqual (required, global::KRPC.Service.Services.Instance.GetObjectClass (type).RequiredMods != null);
        }

        [TestCase ("AvailabilityBase_get_Label", typeof(AvailabilityDerived), GameScene.Flight, true)]
        [TestCase ("AvailabilityBase_get_Label", typeof(AvailabilityDerived), GameScene.SpaceCenter, false)]
        [TestCase ("AvailabilityBase_get_Label", typeof(AvailabilityEditorDerived), GameScene.EditorVAB, true)]
        [TestCase ("AvailabilityBase_get_Label", typeof(AvailabilityEditorDerived), GameScene.Flight, false)]
        [TestCase ("AvailabilityBase_get_Label", typeof(AvailabilityUnexposedEditorDerived), GameScene.EditorVAB, true)]
        [TestCase ("AvailabilityBase_get_Label", typeof(AvailabilityUnexposedEditorDerived), GameScene.Flight, false)]
        [TestCase ("AvailabilityBase_get_Label", typeof(AvailabilityBase), GameScene.EditorVAB, false)]
        [TestCase ("AvailabilityBase_get_Setting", typeof(AvailabilityDerived), GameScene.Flight, true)]
        [TestCase ("AvailabilityBase_get_Setting", typeof(AvailabilityDerived), GameScene.EditorVAB, false)]
        [TestCase ("AvailabilityBase_set_Setting", typeof(AvailabilityDerived), GameScene.Flight, true)]
        [TestCase ("AvailabilityBase_set_Setting", typeof(AvailabilityDerived), GameScene.EditorVAB, true)]
        [TestCase ("AvailabilityBase_get_Reading", typeof(AvailabilityDerived), GameScene.EditorVAB, true)]
        [TestCase ("AvailabilityBase_get_Reading", typeof(AvailabilityDerived), GameScene.SpaceCenter, false)]
        [TestCase ("AvailabilityBase_set_Reading", typeof(AvailabilityDerived), GameScene.SpaceCenter, true)]
        [TestCase ("AvailabilityBase_set_Reading", typeof(AvailabilityDerived), GameScene.EditorVAB, false)]
        [TestCase ("AvailabilityDerived_Own", typeof(AvailabilityDerived), GameScene.Flight, true)]
        [TestCase ("AvailabilityDerived_Own", typeof(AvailabilityDerived), GameScene.SpaceCenter, false)]
        [TestCase ("AvailabilityBase_ExtensionOnAvailabilityBase", typeof(AvailabilityEditorDerived), GameScene.EditorVAB, true)]
        [TestCase ("AvailabilityBase_ExtensionOnAvailabilityBase", typeof(AvailabilityEditorDerived), GameScene.Flight, false)]
        [TestCase ("AvailabilityBase_ExtensionOnAvailabilityBase", typeof(AvailabilityUnsetDerived), GameScene.Flight, true)]
        public void MemberGameSceneOfTheInstance (string procedure, Type type, GameScene gameScene, bool available)
        {
            CallContext.GameScene = gameScene;
            var instance = Activator.CreateInstance (type);
            ObjectStore.Instance.AddInstance (instance);
            var call = new ProcedureCall ("TestServiceAvailability", procedure);
            call.Arguments.Add (new Argument (0, instance));
            if (procedure.Contains ("_set_"))
                call.Arguments.Add (new Argument (1, 1));
            var result = new ProcedureCallContinuation (call).Run ();
            Assert.AreEqual (!available, result.HasError, result.HasError ? result.Error.Description : string.Empty);
            if (!available)
                StringAssert.Contains ("Procedure not available in game scene", result.Error.Description);
        }

        // The availability check takes the missing instance, not the object argument
        [Test]
        public void MemberCalledWithoutTheInstance ()
        {
            CallContext.GameScene = GameScene.Flight;
            var other = new AvailabilityEditorDerived ();
            ObjectStore.Instance.AddInstance (other);
            var call = new ProcedureCall ("TestServiceAvailability", "AvailabilityBase_Other");
            call.Arguments.Add (new Argument (1, other));
            var result = new ProcedureCallContinuation (call).Run ();
            Assert.IsTrue (result.HasError);
            StringAssert.DoesNotContain ("Procedure not available in game scene", result.Error.Description);
        }

        [TestCase (typeof(AvailabilityBase), true)]
        [TestCase (typeof(AvailabilityUnexposedBaseHolder.Base), true)]
        [TestCase (typeof(AvailabilityExtensions), true)]
        [TestCase (typeof(TestServiceMod), true)]
        [TestCase (typeof(AvailabilityUnexposedSubclass), false)]
        [TestCase (typeof(AvailabilityUnexposedBase), false)]
        public void RequiresModOnAClassHasEffect (Type type, bool effect)
        {
            Assert.AreEqual (effect, ScannerType.RequiresModHasEffect (type, ScannerType.BasesOfClasses ()));
        }

        [Test]
        public void IsRPC ()
        {
            Assert.IsTrue (ScannerType.IsRPC (typeof(AvailabilityBase).GetProperty ("Label")));
            Assert.IsTrue (ScannerType.IsRPC (typeof(AvailabilityDerived).GetMethod ("Own")));
            Assert.IsFalse (ScannerType.IsRPC (typeof(AvailabilityHelpers).GetMethod ("NotAnRPC")));
            Assert.IsTrue (ScannerType.IsRPC (typeof(AvailabilityBase).GetProperty ("Label").GetGetMethod ()));
            Assert.IsFalse (ScannerType.IsRPC (
                typeof(AvailabilityHelpers).GetProperty ("NotAnRPCProperty").GetGetMethod ()));
        }
    }
}
