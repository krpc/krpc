using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.Test.Service
{
    /// <summary>
    /// Extension members that are not valid. The class is internal, so the scanner skips
    /// it. Each member is validated on its own.
    /// </summary>
    internal static class InvalidExtensions
    {
        [KRPCMethod]
        public static void OwnMethod (this TestBaseClass3 obj)
        {
        }

        // Named as the extension members of two classes derived from AvailabilityBase
        [KRPCMethod]
        public static int SiblingExtension (this AvailabilityBase obj)
        {
            return 1;
        }

        [KRPCMethod]
        public static string MethodWithoutThis (TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCMethod]
        public static string MethodExtendingAValueType (this string value)
        {
            return value;
        }

        [KRPCMethod]
        public static string MethodExtendingAStruct (this TestService.TestStruct value)
        {
            return value.StringField;
        }

        [KRPCMethod]
        public static string lowerCaseMethod (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        /// <summary>
        /// Clashes with the TestClass method of the same name.
        /// </summary>
        [KRPCMethod]
        public static string FloatToString (this TestService.TestClass obj, float x)
        {
            return obj.Value + x;
        }

        [KRPCProperty]
        public static string PropertyWithoutAnAccessorPrefix (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCProperty]
        public static string GetPropertyWithTooManyParameters (this TestService.TestClass obj, int x)
        {
            return obj.Value + x;
        }

        [KRPCProperty]
        public static void GetPropertyWithNoReturnValue (this TestService.TestClass obj)
        {
        }

        [KRPCProperty]
        public static string SetPropertyWithAReturnValue (this TestService.TestClass obj, string value)
        {
            return obj.Value + value;
        }

        [KRPCProperty]
        public static void SetPropertyWithNoValue (this TestService.TestClass obj)
        {
        }

        [KRPCProperty (SetterId = 6)]
        public static string GetPropertyWithASetterId (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCProperty (Nullable = true)]
        public static void SetPropertyWithANullableFlag (this TestService.TestClass obj, string value)
        {
        }

        [KRPCProperty]
        [KRPCNullable]
        public static void SetPropertyMarkedNullable (this TestService.TestClass obj, string value)
        {
        }

        [KRPCProperty]
        public static string GetPropertyWithAMismatchedSetter (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCProperty]
        public static void SetPropertyWithAMismatchedSetter (this TestService.TestClass obj, [KRPCNullable] string value)
        {
        }

        [KRPCProperty (GetterGameScene = GameScene.All)]
        public static string GetPropertyWithAGetterGameScene (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCProperty (SetterGameScene = GameScene.All)]
        public static string GetPropertyWithASetterGameScene (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCMethod (Id = 7)]
        public static string FirstMethodSharingAnId (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCMethod (Id = 7)]
        public static string SecondMethodSharingAnId (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCMethod]
        public static string MethodWithParametersSharingAName (this TestService.TestClass obj, int value, int VALUE)
        {
            return obj.Value;
        }

        [KRPCMethod]
        public static string MethodWithAnInvalidParameterName (this TestService.TestClass obj, int some_value)
        {
            return obj.Value;
        }

        /// <summary>
        /// Clashes case-insensitively with the TestClass method FloatToString.
        /// </summary>
        [KRPCMethod]
        public static string FLOATTOSTRING (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        /// <summary>
        /// A getter for the property ClashingExtensions declares in full.
        /// </summary>
        [KRPCProperty]
        public static string GetSplitProperty (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        /// <summary>
        /// Clashes with the extension method of the same name in ClashingExtensions.
        /// </summary>
        [KRPCMethod]
        public static string ExtensionDeclaredTwice (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        /// <summary>
        /// Adds a setter to a property that TestClass declares read-only.
        /// </summary>
        [KRPCProperty]
        public static void SetClassPropertyAvailableInInheritedGameScene (
            this TestService.TestClass obj, string value)
        {
        }
    }

    /// <summary>
    /// Extension members that clash with those in InvalidExtensions.
    /// </summary>
    internal static class ClashingExtensions
    {
        [KRPCProperty]
        public static string GetSplitProperty (this TestService.TestClass obj)
        {
            return obj.Value;
        }

        [KRPCProperty]
        public static void SetSplitProperty (this TestService.TestClass obj, string value)
        {
        }

        [KRPCMethod]
        public static string ExtensionDeclaredTwice (this TestService.TestClass obj)
        {
            return obj.Value;
        }
    }
}
