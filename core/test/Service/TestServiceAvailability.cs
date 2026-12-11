using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.Test.Service
{
    // Classes whose members resolve their game scenes and required mods through the class
    // hierarchy. AvailabilityBase is Flight only and requires TestMod. The derived classes set
    // neither, and take them from the first class or service up the hierarchy that does.

    [KRPCService (Id = 2001)]
    public static class TestServiceAvailability
    {
    }

    [KRPCService (Id = 2002, GameScene = GameScene.Editor)]
    public static class TestServiceAvailabilityEditor
    {
    }

    [KRPCService (Id = 2003)]
    public static class TestServiceAvailabilityUnset
    {
    }

    [KRPCClass (Service = "TestServiceAvailability", GameScene = GameScene.Flight)]
    [KRPCRequiresMod (typeof (TestMod))]
    public class AvailabilityBase
    {
        [KRPCProperty]
        public int Label { get; set; }

        // A getter that takes the class's scenes, and a setter available in every scene
        [KRPCProperty (SetterGameScene = GameScene.All)]
        public int Setting { get; set; }

        // A getter available in the editor in place of the property's scenes, and a setter that
        // takes the property's
        [KRPCProperty (GameScene = GameScene.SpaceCenter, GetterGameScene = GameScene.Editor)]
        public int Reading { get; set; }

        [KRPCMethod]
        public void Other (AvailabilityBase other)
        {
        }
    }

    // In the base class's service, so it takes the base class's settings
    [KRPCClass (Service = "TestServiceAvailability")]
    public class AvailabilityDerived : AvailabilityBase
    {
        [KRPCMethod]
        public void Own ()
        {
        }
    }

    // In a service that sets its game scenes, which come before the base class's
    [KRPCClass (Service = "TestServiceAvailabilityEditor")]
    public class AvailabilityEditorDerived : AvailabilityBase
    {
    }

    // Not a KRPCClass, so a member called on it takes the scenes of AvailabilityEditorDerived
    public class AvailabilityUnexposedEditorDerived : AvailabilityEditorDerived
    {
    }

    // In a service that sets nothing, so the walk continues to the base class
    [KRPCClass (Service = "TestServiceAvailabilityUnset")]
    public class AvailabilityUnsetDerived : AvailabilityBase
    {
    }

    public static class AvailabilityExtensions
    {
        [KRPCMethod]
        public static int ExtensionOnAvailabilityBase (this AvailabilityBase obj)
        {
            return 1;
        }

        // Members of two classes derived from one base, which share a name and do not clash
        [KRPCMethod]
        public static int SiblingExtension (this AvailabilityDerived obj)
        {
            return 2;
        }

        [KRPCMethod]
        public static int SiblingExtension (this AvailabilityUnsetDerived obj)
        {
            return 3;
        }
    }

    // KRPCRequiresMod attributes the scanner never reads, which the scanner reports. Not public, so
    // the scan of this assembly leaves them out, and the tests check them directly.

    [KRPCRequiresMod (typeof (TestMod))]
    class AvailabilityUnexposedSubclass : AvailabilityDerived
    {
    }

    static class AvailabilityHelpers
    {
        [KRPCRequiresMod (typeof (TestMod))]
        public static void NotAnRPC ()
        {
        }

        public static int NotAnRPCProperty {
            [KRPCRequiresMod (typeof (TestMod))]
            get { return 0; }
        }
    }

    [KRPCRequiresMod (typeof (TestMod))]
    class AvailabilityUnexposedBase
    {
    }

    [KRPCClass (Service = "TestServiceAvailability")]
    public class AvailabilityBelowAnUnexposedBase : AvailabilityUnexposedBaseHolder.Base
    {
    }

    public static class AvailabilityUnexposedBaseHolder
    {
        [KRPCRequiresMod (typeof (TestMod))]
        public class Base
        {
        }
    }
}
