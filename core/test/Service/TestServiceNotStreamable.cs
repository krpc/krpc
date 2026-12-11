using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.Test.Service
{
    // Each place a KRPCNotStreamable attribute can go
    [KRPCService (GameScene = GameScene.All)]
    public static class TestServiceNotStreamable
    {
        [KRPCProcedure]
        public static int Streamable ()
        {
            return 1;
        }

        [KRPCProcedure]
        [KRPCNotStreamable]
        public static int NotStreamable ()
        {
            return 2;
        }

        [KRPCProperty]
        [KRPCNotStreamable]
        public static int Property { get; set; }

        [KRPCProperty]
        public static int GetterProperty {
            [KRPCNotStreamable]
            get;
            set;
        }

        [KRPCProperty]
        public static int SetterProperty {
            get;
            [KRPCNotStreamable]
            set;
        }

        [KRPCProperty]
        [KRPCNotStreamable]
        public static int PropertyWithSetterMethod {
            get { return 3; }
        }

        [KRPCPropertySetter (nameof (PropertyWithSetterMethod))]
        public static Operation SetPropertyWithSetterMethod (int value)
        {
            return Operation.Of ();
        }

        [KRPCProperty]
        public static int SetterMethodProperty {
            get { return 4; }
        }

        [KRPCPropertySetter (nameof (SetterMethodProperty))]
        [KRPCNotStreamable]
        public static Operation SetSetterMethodProperty (int value)
        {
            return Operation.Of ();
        }

        [KRPCProcedure]
        public static NotStreamableClass CreateClass ()
        {
            return new NotStreamableClass ();
        }
    }

    [KRPCClass (Service = "TestServiceNotStreamable")]
    public class NotStreamableClass
    {
        [KRPCMethod]
        [KRPCNotStreamable]
        public int Method ()
        {
            return 5;
        }

        [KRPCMethod]
        [KRPCNotStreamable]
        public static int StaticMethod ()
        {
            return 6;
        }

        [KRPCProperty]
        [KRPCNotStreamable]
        public int Property { get; set; }
    }

    public static class NotStreamableExtensions
    {
        [KRPCMethod]
        [KRPCNotStreamable]
        public static int ExtensionMethod (this NotStreamableClass obj)
        {
            return 7;
        }

        [KRPCProperty]
        [KRPCNotStreamable]
        public static int GetExtensionProperty (this NotStreamableClass obj)
        {
            return 8;
        }

        [KRPCProperty]
        public static void SetExtensionProperty (this NotStreamableClass obj, int value)
        {
        }
    }

    // KRPCNotStreamable attributes with no effect, which the scanner reports in a public type.
    // Not public, so the scan of this assembly leaves them out, and the tests check them directly.
    static class NotStreamableHelpers
    {
        [KRPCNotStreamable]
        public static void NotAnRPC ()
        {
        }

        public static int NotAnRPCProperty {
            [KRPCNotStreamable]
            get { return 0; }
        }
    }
}
