using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace TestServer
{
    /// <summary>
    /// Service documentation string.
    /// </summary>
    [KRPCService]
    public static class TestService
    {
        /// <summary>
        /// Procedure documentation string.
        /// </summary>
        [KRPCProcedure]
        public static string FloatToString (float value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static string DoubleToString (double value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static string Int32ToString (int value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static string Int64ToString (long value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static string UInt32ToString (uint value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static string UInt64ToString (ulong value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static string BoolToString (bool value)
        {
            return value.ToString ();
        }

        [KRPCProcedure]
        public static int StringToInt32 (string value)
        {
            return Convert.ToInt32 (value, CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static long StringToInt64 (string value)
        {
            return Convert.ToInt64 (value, CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static uint StringToUInt32 (string value)
        {
            return Convert.ToUInt32 (value, CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static ulong StringToUInt64 (string value)
        {
            return Convert.ToUInt64 (value, CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static double StringToDouble (string value)
        {
            return Convert.ToDouble (value, CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static float StringToFloat (string value)
        {
            return Convert.ToSingle (value, CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static bool StringToBool (string value)
        {
            return Convert.ToBoolean (value, CultureInfo.InvariantCulture);
        }

        [KRPCProcedure]
        public static byte[] HexStringToBytes (string value)
        {
            if (value == null)
                throw new ArgumentNullException (nameof (value));
            var result = new byte [value.Length / 2];
            for (int i = 0; i < result.Length; i++)
                result [i] = Convert.ToByte (value.Substring (2 * i, 2), 16);
            return result;
        }

        [KRPCProcedure]
        public static string BytesToHexString (byte[] value)
        {
            return BitConverter.ToString (value).Replace ("-", string.Empty).ToLowerInvariant ();
        }

        [KRPCProcedure]
        public static string AddMultipleValues (float x, int y, long z)
        {
            return (x + y + z).ToString (CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Property documentation string.
        /// </summary>
        [KRPCProperty]
        public static string StringProperty { get; set; }

        [KRPCProperty]
        public static string StringPropertyPrivateGet { private get; set; }

        static string stringPropertyPrivateSet = "foo";

        [KRPCProperty]
        public static string StringPropertyPrivateSet {
            get { return stringPropertyPrivateSet; }
            private set { stringPropertyPrivateSet = value; }
        }

        [KRPCProcedure]
        public static TestClass CreateTestObject (string value)
        {
            return new TestClass (value);
        }

        [KRPCProcedure (Nullable = true)]
        public static TestClass EchoTestObject ([KRPCNullable] TestClass value)
        {
            return value;
        }

        /// <summary>
        /// A property holding an object.
        /// </summary>
        /// <returns>The object, or <c>null</c>.</returns>
        [KRPCProperty (Nullable = true)]
        public static TestClass ObjectProperty { get; set; }

        // Removes the object from the object store, as the server does for a game object that
        // is destroyed
        [KRPCProcedure]
        public static void RemoveTestObject (TestClass value)
        {
            KRPC.Service.ObjectStore.Instance.RemoveInstance (value);
        }

        [KRPCProcedure]
        public static TestClass ReturnNullWhenNotAllowed ()
        {
            return null;
        }

        [KRPCProcedure]
        public static TestClass NotNullableObject (TestClass value)
        {
            return value;
        }

        [KRPCProcedure (Nullable = true)]
        public static string EchoNullableString ([KRPCNullable] string value)
        {
            return value;
        }

        [KRPCProcedure (Nullable = true)]
        public static IList<int> EchoNullableList ([KRPCNullable] IList<int> l)
        {
            return l;
        }

        /// <summary>
        /// Returns the given value.
        /// </summary>
        /// <param name="value">The value, or <c>null</c>.</param>
        /// <returns>The value.</returns>
        [KRPCProcedure]
        public static int? EchoNullableInt (int? value)
        {
            return value;
        }

        [KRPCProcedure]
        public static float? EchoNullableFloat (float? value)
        {
            return value;
        }

        [KRPCProcedure]
        public static bool? EchoNullableBool (bool? value)
        {
            return value;
        }

        [KRPCProcedure]
        public static double? EchoNullableDouble (double? value)
        {
            return value;
        }

        [KRPCProcedure]
        public static long? EchoNullableLong (long? value)
        {
            return value;
        }

        [KRPCProcedure]
        public static uint? EchoNullableUInt (uint? value)
        {
            return value;
        }

        [KRPCProcedure]
        public static ulong? EchoNullableULong (ulong? value)
        {
            return value;
        }

        [KRPCProcedure (Nullable = true)]
        public static byte[] EchoNullableBytes ([KRPCNullable] byte[] value)
        {
            return value;
        }

        [KRPCProcedure (Nullable = true)]
        public static HashSet<int> EchoNullableSet ([KRPCNullable] HashSet<int> h)
        {
            return h;
        }

        [KRPCProcedure (Nullable = true)]
        public static IDictionary<string,int> EchoNullableDictionary ([KRPCNullable] IDictionary<string,int> d)
        {
            return d;
        }

        [KRPCProcedure (Nullable = true)]
        public static Tuple<int,long> EchoNullableTuple ([KRPCNullable] Tuple<int,long> t)
        {
            return t;
        }

        static TestClass nullableObject;

        // Nullable for reads, but the setter rejects null: the value may be null yet cannot be
        // cleared by writing null.
        [KRPCProperty (Nullable = true)]
        public static TestClass NullableObject {
            get { return nullableObject; }
            set {
                if (ReferenceEquals (value, null))
                    throw new ArgumentNullException (nameof (value));
                nullableObject = value;
            }
        }

        /// <summary>
        /// Class documentation string.
        /// </summary>
        [KRPCClass]
        public sealed class TestClass : Equatable<TestClass>
        {
            internal string instanceValue;

            public TestClass (string value)
            {
                instanceValue = value;
            }

            public sealed override bool Equals (TestClass other)
            {
                return !ReferenceEquals (other, null) && instanceValue == other.instanceValue;
            }

            public sealed override int GetHashCode ()
            {
                return instanceValue.GetHashCode ();
            }

            /// <summary>
            /// Method documentation string.
            /// </summary>
            [KRPCMethod]
            public string GetValue ()
            {
                return "value=" + instanceValue;
            }

            [KRPCMethod]
            public string FloatToString (float x)
            {
                return instanceValue + x.ToString (CultureInfo.InvariantCulture);
            }

            [KRPCMethod]
            public string ObjectToString ([KRPCNullable] TestClass other)
            {
                return instanceValue + (ReferenceEquals (other, null) ? "null" : other.instanceValue);
            }

            [KRPCMethod (Nullable = true)]
            public TestClass EchoNullableObject ([KRPCNullable] TestClass value)
            {
                return value;
            }

            /// <summary>
            /// Property documentation string.
            /// </summary>
            [KRPCProperty]
            public int IntProperty { get; set; }

            /// <summary>
            /// A property of the object, holding another object.
            /// </summary>
            /// <returns>The other object, or <c>null</c>.</returns>
            [KRPCProperty (Nullable = true)]
            public TestClass ObjectProperty { get; set; }

            [KRPCProperty]
            public string StringPropertyPrivateGet {
                set { instanceValue = value; }
            }

            [KRPCProperty]
            public string StringPropertyPrivateSet {
                get { return instanceValue; }
            }

            [KRPCMethod]
            public string OptionalArguments (string x, string y = "foo", string z = "bar", TestClass obj = null)
            {
                return x + y + z + (obj == null ? "null" : obj.instanceValue);
            }

            /// <summary>
            /// Returns static followed by <paramref name="a"/> and <paramref name="b"/>.
            /// </summary>
            /// <param name="a">The first string.</param>
            /// <param name="b">The second string.</param>
            /// <returns>The strings joined.</returns>
            [KRPCMethod]
            public static string StaticMethod (string a = "", string b = "")
            {
                return "static" + a + b;
            }

            [KRPCMethod (Nullable = true)]
            public static TestClass StaticNullableObject ([KRPCNullable] TestClass value)
            {
                return value;
            }

            [KRPCMethod]
            public static string StaticOptionalArguments (string x, string y = "foo", string z = "bar", TestClass obj = null)
            {
                return x + y + z + (obj == null ? "null" : obj.instanceValue);
            }
        }

        /// <summary>
        /// Returns <paramref name="firstValue"/> and <paramref name="from"/> joined by an at
        /// sign, e.g. <c>name@host</c>. The parameter names are:
        /// <list type="bullet">
        /// <item><description>a name in camel case, and</description></item>
        /// <item><description>a name that is a keyword in some languages.</description></item>
        /// </list>
        /// </summary>
        /// <param name="firstValue">The string before the at sign.</param>
        /// <param name="from">The string after the at sign.</param>
        /// <returns>The strings joined.</returns>
        [KRPCProcedure]
        public static string JoinWithAtSign (string firstValue, string from)
        {
            return firstValue + "@" + from;
        }

        [KRPCProcedure]
        public static string OptionalArguments (string x, string y = "foo", string z = "bar", TestClass obj = null)
        {
            return x + y + z + (obj == null ? "null" : obj.instanceValue);
        }

        /// <summary>
        /// Enum documentation string.
        /// </summary>
        [KRPCEnum]
        [Serializable]
        public enum TestEnum
        {
            /// <summary>
            /// Enum ValueA documentation string.
            /// </summary>
            ValueA,
            /// <summary>
            /// Enum ValueB documentation string.
            /// </summary>
            ValueB,
            /// <summary>
            /// Enum ValueC documentation string, in <unit>m/s^2</unit>, equal to
            /// <math>\frac{1}{2} \rho v^2</math>.
            /// </summary>
            ValueC
        }

        [KRPCProcedure]
        public static TestEnum EnumEcho (TestEnum x)
        {
            return x;
        }

        [KRPCProcedure]
        public static TestEnum EnumDefault (TestEnum x = TestEnum.ValueC)
        {
            return x;
        }

        [KRPCProcedure]
        public static string EnumToString (TestEnum x)
        {
            return x.ToString ();
        }

        [KRPCProcedure]
        public static TestEnum StringToEnum (string value)
        {
            return (TestEnum)Enum.Parse (typeof(TestEnum), value);
        }

        [KRPCProcedure]
        public static TestEnum? EchoNullableEnum (TestEnum? x)
        {
            return x;
        }

        /// <summary>
        /// Flags documentation string.
        /// </summary>
        [KRPCEnum]
        [Serializable]
        [Flags]
        public enum TestFlags
        {
            /// <summary>
            /// Flags None documentation string.
            /// </summary>
            None = 0,
            /// <summary>
            /// Flags ValueA documentation string.
            /// </summary>
            ValueA = 1,
            /// <summary>
            /// Flags ValueB documentation string.
            /// </summary>
            ValueB = 2,
            /// <summary>
            /// Flags ValueC documentation string.
            /// </summary>
            ValueC = 4,
            /// <summary>
            /// Flags ValueAB documentation string.
            /// </summary>
            ValueAB = ValueA | ValueB
        }

        [KRPCProcedure]
        public static TestFlags FlagsEcho (TestFlags x)
        {
            return x;
        }

        [KRPCProcedure]
        public static TestFlags FlagsDefault (TestFlags x = TestFlags.ValueA | TestFlags.ValueC)
        {
            return x;
        }

        [KRPCProcedure]
        public static int FlagsToInt (TestFlags x)
        {
            return (int)x;
        }

        [KRPCProcedure]
        public static TestFlags IntToFlags (int x)
        {
            return (TestFlags)x;
        }

        [KRPCProcedure]
        public static TestFlags? EchoNullableFlags (TestFlags? x)
        {
            return x;
        }

        [KRPCProcedure]
        public static IList<TestFlags> FlagsListEcho (IList<TestFlags> x)
        {
            return x;
        }

        /// <summary>
        /// Flags struct documentation string.
        /// </summary>
        [KRPCStruct]
        public struct TestFlagsStruct
        {
            [KRPCProperty]
            public TestFlags FlagsField { get; set; }
        }

        [KRPCProcedure]
        public static TestFlagsStruct FlagsStructEcho (TestFlagsStruct x)
        {
            return x;
        }

        /// <summary>
        /// Enum with sparse, unordered and negative values.
        /// </summary>
        [KRPCEnum]
        [Serializable]
        public enum SparseEnum
        {
            ValueA = 2,
            ValueB = -1,
            ValueC = 100
        }

        [KRPCProcedure]
        public static int SparseEnumToInt (SparseEnum x)
        {
            return (int)x;
        }

        [KRPCProcedure]
        public static SparseEnum IntToSparseEnum (int x)
        {
            return (SparseEnum)x;
        }

        /// <summary>
        /// Struct documentation string.
        /// </summary>
        [KRPCStruct]
        public struct TestStruct
        {
            /// <summary>
            /// Struct IntField documentation string.
            /// </summary>
            [KRPCProperty]
            public int IntField { get; set; }

            [KRPCProperty]
            public string StringField { get; set; }

            [KRPCProperty]
            public TestEnum EnumField { get; set; }

            [KRPCProperty]
            public IList<int> ListField { get; set; }
        }

        /// <summary>
        /// Nested struct documentation string.
        /// </summary>
        [KRPCStruct]
        public struct TestNestedStruct
        {
            [KRPCProperty]
            public TestStruct StructField { get; set; }

            [KRPCProperty]
            public TestClass ObjectField { get; set; }

            [KRPCProperty]
            public string StringField { get; set; }
        }

        /// <summary>
        /// Nullable struct documentation string.
        /// </summary>
        [KRPCStruct]
        public struct TestNullableStruct
        {
            [KRPCProperty]
            public int IntField { get; set; }

            [KRPCProperty]
            public int? NullableIntField { get; set; }

            [KRPCProperty]
            public TestEnum? NullableEnumField { get; set; }

            [KRPCProperty (Nullable = true)]
            public string NullableStringField { get; set; }

            [KRPCProperty (Nullable = true)]
            public TestClass NullableObjectField { get; set; }
        }

        /// <summary>
        /// Nested nullable struct documentation string.
        /// </summary>
        [KRPCStruct]
        public struct TestNestedNullableStruct
        {
            [KRPCProperty]
            [KRPCNullable (Position.Element)]
            public IList<TestClass> ListField { get; set; }

            [KRPCProperty]
            public string StringField { get; set; }
        }

        [KRPCProcedure]
        public static TestNestedNullableStruct EchoNestedNullableStruct (
            TestNestedNullableStruct value)
        {
            return value;
        }

        [KRPCProcedure]
        public static IList<int?> EchoListOfNullableInts (IList<int?> l)
        {
            return l;
        }

        [KRPCProcedure]
        [KRPCNullable (Position.Element)]
        public static IList<TestClass> EchoListOfNullableObjects (
            [KRPCNullable (Position.Element)] IList<TestClass> l)
        {
            return l;
        }

        [KRPCProcedure]
        [KRPCNullable (Position.Value)]
        public static IDictionary<string,TestClass> EchoDictionaryOfNullableObjects (
            [KRPCNullable (Position.Value)] IDictionary<string,TestClass> d)
        {
            return d;
        }

        [KRPCProcedure]
        [KRPCNullable (Position.Item2)]
        public static Tuple<int,TestClass> EchoTupleWithANullableObject (
            [KRPCNullable (Position.Item2)] Tuple<int,TestClass> t)
        {
            return t;
        }

        [KRPCProcedure]
        [KRPCNullable (Position.Element, Position.Element)]
        public static IList<IList<TestClass>> EchoNestedListOfNullableObjects (
            [KRPCNullable (Position.Element, Position.Element)] IList<IList<TestClass>> l)
        {
            return l;
        }

        [KRPCProcedure]
        public static TestStruct StructEcho (TestStruct x)
        {
            return x;
        }

        [KRPCProcedure]
        public static TestNullableStruct NullableStructEcho (TestNullableStruct x)
        {
            return x;
        }

        [KRPCProcedure]
        public static TestNestedStruct NestedStructEcho (TestNestedStruct x)
        {
            return x;
        }

        /// <summary>
        /// A node of a tree, which holds its children.
        /// </summary>
        [KRPCStruct]
        public struct TestTree
        {
            [KRPCProperty]
            public int Value { get; set; }

            [KRPCProperty]
            public IList<TestTree> Children { get; set; }
        }

        /// <summary>
        /// A grid of cells, each of which is a grid.
        /// </summary>
        [KRPCStruct]
        public struct TestGrid
        {
            [KRPCProperty]
            public string Name { get; set; }

            [KRPCProperty]
            public IList<IList<TestGrid>> Cells { get; set; }
        }

        /// <summary>
        /// A branch, which holds its leaves.
        /// </summary>
        [KRPCStruct]
        public struct TestBranch
        {
            [KRPCProperty]
            public string Name { get; set; }

            [KRPCProperty]
            public IList<TestLeaf> Leaves { get; set; }
        }

        /// <summary>
        /// A leaf, which holds a branch.
        /// </summary>
        [KRPCStruct]
        public struct TestLeaf
        {
            [KRPCProperty]
            public int Value { get; set; }

            [KRPCProperty]
            public TestBranch Branch { get; set; }
        }

        [KRPCProcedure]
        public static TestTree EchoTree (TestTree value)
        {
            return value;
        }

        [KRPCProcedure]
        public static TestGrid EchoGrid (TestGrid value)
        {
            return value;
        }

        [KRPCProcedure]
        public static TestBranch EchoBranch (TestBranch value)
        {
            return value;
        }

        [KRPCProcedure]
        public static IList<TestStruct> IncrementListOfStructs (IList<TestStruct> l)
        {
            if (l == null)
                throw new ArgumentNullException (nameof (l));
            return l.Select (x => new TestStruct {
                IntField = x.IntField + 1,
                StringField = x.StringField,
                EnumField = x.EnumField,
                ListField = x.ListField
            }).ToList ();
        }

        public static class CreateStructDefault
        {
            public static object Create ()
            {
                return new TestStruct {
                    IntField = 42,
                    StringField = "alpha",
                    EnumField = TestEnum.ValueB,
                    ListField = new List<int> { 1, 2, 3 }
                };
            }
        }

        [KRPCProcedure]
        public static TestStruct StructDefault (
            [KRPCDefaultValue (typeof(CreateStructDefault))] TestStruct x)
        {
            return x;
        }

        [KRPCProcedure]
        public static TestStruct? StructEchoNullable (TestStruct? x)
        {
            return x;
        }

        /// <summary>
        /// Returns a struct whose IntField counts the number of times it has been called,
        /// so that a stream on it changes on every update.
        /// </summary>
        [KRPCProcedure]
        public static TestStruct CounterStruct (string id = "")
        {
            return new TestStruct {
                IntField = Counter (id),
                StringField = id,
                EnumField = TestEnum.ValueA,
                ListField = new List<int> ()
            };
        }

        /// <summary>
        /// A procedure available in some game scenes.
        /// </summary>
        [KRPCProcedure (GameScene = GameScene.SpaceCenter | GameScene.Flight)]
        public static void SomeGameScenesProcedure ()
        {
        }

        static int accessorGameScenesProperty;

        /// <summary>
        /// A property whose getter is available in fewer game scenes than its setter.
        /// </summary>
        [KRPCProperty (GetterGameScene = GameScene.Flight)]
        public static int AccessorGameScenesProperty {
            get { return accessorGameScenesProperty; }
            set { accessorGameScenesProperty = value; }
        }

        static int setterOperationProperty;

        /// <summary>
        /// A property whose setter is an operation.
        /// </summary>
        [KRPCProperty]
        public static int SetterOperationProperty {
            get { return setterOperationProperty; }
        }

        [KRPCPropertySetter (nameof (SetterOperationProperty))]
        public static Operation SetSetterOperationProperty (int value)
        {
            return Operation.Of (SetAfterAnUpdate (value));
        }

        static IEnumerable<Step> SetAfterAnUpdate (int value)
        {
            yield return Step.Next;
            setterOperationProperty = value;
        }

        /// <summary>
        /// A procedure that a stream cannot call.
        /// </summary>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static int NotStreamableProcedure ()
        {
            return 42;
        }

        /// <summary>
        /// A property whose getter alone a stream cannot call.
        /// </summary>
        [KRPCProperty]
        public static int NotStreamableGetterProperty {
            [KRPCNotStreamable]
            get;
            set;
        }

        /// <summary>
        /// A property whose setter alone is deprecated.
        /// </summary>
        [KRPCProperty]
        public static int DeprecatedSetterProperty {
            get;
            [Obsolete ("Use <see cref='StringProperty'/> instead.")]
            set;
        }

        /// <summary>
        /// A deprecated property whose setter gives its own reason.
        /// </summary>
        [KRPCProperty]
        [Obsolete ("Use <see cref='StringProperty'/> instead.")]
        public static int DeprecatedAccessorsProperty {
            get;
            [Obsolete ("Set <see cref='StringProperty'/> instead.")]
            set;
        }

        [KRPCProcedure]
        public static Operation<int> BlockingProcedure (int n, int sum = 0)
        {
            return Operation.Of<int> (Sum (n, sum));
        }

        static IEnumerable<Step> Sum (int n, int sum)
        {
            for (; n > 0; n--) {
                sum += n;
                yield return Step.Next;
            }
            yield return Step.Return (sum);
        }

        [KRPCProcedure]
        public static IList<int> IncrementList (IList<int> l)
        {
            if (l == null)
                throw new ArgumentNullException (nameof (l));
            return l.Select (x => x + 1).ToList ();
        }

        [KRPCProcedure]
        public static IDictionary<string,int> IncrementDictionary (IDictionary<string,int> d)
        {
            if (d == null)
                throw new ArgumentNullException (nameof (d));
            var result = new Dictionary<string,int> ();
            foreach (var entry in d)
                result [entry.Key] = entry.Value + 1;
            return result;
        }

        [KRPCProcedure]
        public static HashSet<int> IncrementSet (HashSet<int> h)
        {
            if (h == null)
                throw new ArgumentNullException (nameof (h));
            var result = new HashSet<int> ();
            foreach (var item in h)
                result.Add (item + 1);
            return result;
        }

        [KRPCProcedure]
        public static HashSet<string> EchoStringSet (HashSet<string> h)
        {
            if (h == null)
                throw new ArgumentNullException (nameof (h));
            return h;
        }

        [KRPCProcedure]
        public static Tuple<int,long> IncrementTuple (Tuple<int,long> t)
        {
            if (t == null)
                throw new ArgumentNullException (nameof (t));
            return Tuple.Create (t.Item1 + 1, t.Item2 + 1);
        }

        [KRPCProcedure]
        public static IDictionary<string,IList<int>> IncrementNestedCollection (IDictionary<string,IList<int>> d)
        {
            if (d == null)
                throw new ArgumentNullException (nameof (d));
            IDictionary<string,IList<int>> result = new Dictionary<string,IList<int>> ();
            foreach (var entry in d)
                result [entry.Key] = entry.Value.Select (x => x + 1).ToList ();
            return result;
        }

        public static class CreateTupleDefault
        {
            public static object Create ()
            {
                return new Tuple<int,bool> (1, false);
            }
        }

        [KRPCProcedure]
        public static Tuple<int,bool> TupleDefault (
            [KRPCDefaultValue (typeof(CreateTupleDefault))] Tuple<int,bool> x)
        {
            return x;
        }

        public static class CreateListDefault
        {
            public static object Create ()
            {
                return new List<int> { 1, 2, 3 };
            }
        }

        [KRPCProcedure]
        public static IList<int> ListDefault (
            [KRPCDefaultValue (typeof(CreateListDefault))] IList<int> x)
        {
            return x;
        }

        public static class CreateSetDefault
        {
            public static object Create ()
            {
                return new HashSet<int> { 1, 2, 3 };
            }
        }

        [KRPCProcedure]
        public static HashSet<int> SetDefault (
            [KRPCDefaultValue (typeof(CreateSetDefault))] HashSet<int> x)
        {
            return x;
        }

        public static class CreateDictionaryDefault
        {
            public static object Create ()
            {
                return new Dictionary<int,bool> {
                    { 1, false },
                    { 2, true }
                };
            }
        }

        [KRPCProcedure]
        public static IDictionary<int,bool> DictionaryDefault (
            [KRPCDefaultValue (typeof(CreateDictionaryDefault))] IDictionary<int,bool> x)
        {
            return x;
        }

        public static class CreateEnumListDefault
        {
            public static object Create ()
            {
                return new List<TestEnum> { TestEnum.ValueB, TestEnum.ValueC };
            }
        }

        [KRPCProcedure]
        public static IList<TestEnum> EnumListDefault (
            [KRPCDefaultValue (typeof(CreateEnumListDefault))] IList<TestEnum> x)
        {
            return x;
        }

        public static class CreateEmptyListDefault
        {
            public static object Create ()
            {
                return new List<string> ();
            }
        }

        [KRPCProcedure]
        public static IList<string> EmptyListDefault (
            [KRPCDefaultValue (typeof(CreateEmptyListDefault))] IList<string> x)
        {
            return x;
        }

        [KRPCProcedure]
        public static IList<TestClass> AddToObjectList (IList<TestClass> l, string value)
        {
            if (l == null)
                throw new ArgumentNullException (nameof (l));
            l.Add (new TestClass (value));
            return l;
        }

        [KRPCProcedure]
        public static HashSet<TestClass> AddToObjectSet (HashSet<TestClass> h, string value)
        {
            if (h == null)
                throw new ArgumentNullException (nameof (h));
            h.Add (new TestClass (value));
            return h;
        }

        [KRPCProcedure]
        public static IDictionary<string,TestClass> AddToObjectDictionary (IDictionary<string,TestClass> d, string key)
        {
            if (d == null)
                throw new ArgumentNullException (nameof (d));
            d [key] = new TestClass (key);
            return d;
        }

        [KRPCProcedure]
        public static Tuple<TestClass,TestClass> SwapObjectTuple (Tuple<TestClass,TestClass> t)
        {
            if (t == null)
                throw new ArgumentNullException (nameof (t));
            return Tuple.Create (t.Item2, t.Item1);
        }

        [KRPCProcedure]
        public static int ScalarDefault (int x = 42)
        {
            return x;
        }

        [KRPCProcedure]
        public static string StringDefault (string x = "foo")
        {
            return x;
        }

        public static class CreateBytesDefault
        {
            public static object Create ()
            {
                return new byte[] { 0xca, 0xfe };
            }
        }

        [KRPCProcedure]
        public static byte[] BytesDefault (
            [KRPCDefaultValue (typeof(CreateBytesDefault))] byte[] x)
        {
            return x;
        }

        [KRPCProcedure]
        public static string NullDefault (TestClass obj = null)
        {
            return obj == null ? "null" : obj.instanceValue;
        }

        static IDictionary<Guid, IDictionary<string, int>> counters = new Dictionary<Guid, IDictionary<string, int>> ();

        [KRPCProcedure]
        public static int Counter (string id = "", int divisor = 1)
        {
            var client = CallContext.Client.Guid;
            if (!counters.ContainsKey (client))
                counters [client] = new Dictionary<string, int> ();
            if (!counters [client].ContainsKey (id))
                counters [client][id] = 0;
            counters [client][id]++;
            return counters [client][id] / divisor;
        }

        [KRPCProcedure]
        public static int ThrowInvalidOperationException()
        {
            throw new InvalidOperationException("Invalid operation");
        }

        static int invalidOperationExceptionCount;

        [KRPCProcedure]
        public static void ResetInvalidOperationExceptionLater()
        {
            invalidOperationExceptionCount = 0;
        }

        [KRPCProcedure]
        public static int ThrowInvalidOperationExceptionLater()
        {
            if (invalidOperationExceptionCount > 100)
                throw new InvalidOperationException("Invalid operation");
            invalidOperationExceptionCount++;
            return 0;
        }

        [KRPCProcedure]
        public static int ThrowArgumentException ()
        {
            throw new ArgumentException ("Invalid argument");
        }

        [KRPCProcedure]
        public static int ThrowArgumentNullException (string foo)
        {
            throw new ArgumentNullException (nameof (foo));
        }

        [KRPCProcedure]
        public static int ThrowArgumentOutOfRangeException (int foo)
        {
            throw new ArgumentOutOfRangeException (nameof (foo));
        }

        /// <summary>
        /// Throws the system exception of the given name, which the server maps to the KRPC
        /// exception of that name.
        /// </summary>
        [KRPCProcedure]
        public static int ThrowMappedException (string name)
        {
            switch (name) {
            case "NullReferenceException":
                throw new NullReferenceException ("Null reference");
            case "KeyNotFoundException":
                throw new KeyNotFoundException ("Key not found");
            case "IndexOutOfRangeException":
                throw new IndexOutOfRangeException ("Index out of range");
            case "DivideByZeroException":
                throw new DivideByZeroException ("Divide by zero");
            case "NotSupportedException":
                throw new NotSupportedException ("Not supported");
            case "TimeoutException":
                throw new TimeoutException ("Timeout");
            case "OverflowException":
                throw new OverflowException ("Overflow");
            default:
                throw new ArgumentException ("No mapped exception " + name);
            }
        }

        [KRPCException]
        public sealed class CustomException : System.Exception
        {
            public CustomException ()
            {
            }

            public CustomException (string message)
            : base (message)
            {
            }

            public CustomException (string message, System.Exception innerException)
            : base(message, innerException)
            {
            }
        }

        /// <summary>
        /// Throws a <see cref="CustomException"/>.
        /// </summary>
        /// <remarks>
        /// Links to each kind of member: <see cref="TestService"/>, <see cref="TestClass"/>,
        /// <see cref="TestEnum"/>, <see cref="TestStruct"/>, <see cref="InvalidOperationException"/>,
        /// <see cref="FloatToString"/>, <see cref="StringProperty"/>,
        /// <see cref="StringPropertyPrivateGet"/>, <see cref="TestClass.FloatToString"/>,
        /// <see cref="TestClass.StaticMethod"/>, <see cref="TestClass.IntProperty"/>,
        /// <see cref="TestClass.StringPropertyPrivateGet"/>, <see cref="TestEnum.ValueA"/> and
        /// <see cref="TestStruct.IntField"/>.
        /// </remarks>
        [KRPCProcedure]
        public static int ThrowCustomException ()
        {
            throw new CustomException ("A custom kRPC exception");
        }

        /// <summary>
        /// Throws a <see cref="CustomException"/> after waiting the given number of updates.
        /// </summary>
        [KRPCProcedure]
        public static Operation<int> ThrowCustomExceptionAfterYielding (int yields)
        {
            return Operation.Of<int> (ThrowAfter (yields));
        }

        static IEnumerable<Step> ThrowAfter (int updates)
        {
            for (; updates > 0; updates--)
                yield return Step.Next;
            throw new CustomException ("A custom kRPC exception");
        }

        static int customExceptionCount;

        [KRPCProcedure]
        public static void ResetCustomExceptionLater()
        {
            customExceptionCount = 0;
        }

        [KRPCProcedure]
        public static int ThrowCustomExceptionLater()
        {
            if (customExceptionCount > 100)
                throw new CustomException("A custom kRPC exception");
            customExceptionCount++;
            return 0;
        }

        /// <summary>
        /// The expression tree of a function, as text.
        /// </summary>
        [KRPCProcedure]
        public static string DumpExpressionTree (KRPC.Service.KRPC.Expression expression)
        {
            // A shared node prints once per use, so the node limit bounds the output
            expression.Check ();
            return KRPC.Service.KRPC.ExpressionTreePrinter.Print (expression);
        }

        [KRPCProcedure]
        public static KRPC.Service.Event OnTimer (uint milliseconds, uint repeats = 1) {
            // The timer thread counts the intervals, and the event fires for them on the
            // update thread
            int elapsed = 0;
            uint fired = 0;
            var timer = new System.Timers.Timer (milliseconds);
            timer.Elapsed += (s, e) => {
                if (Interlocked.Increment (ref elapsed) == repeats)
                    timer.Enabled = false;
            };
            var evnt = new KRPC.Service.Event (
                (KRPC.Service.Event e) => {
                    if (fired == Volatile.Read (ref elapsed))
                        return false;
                    fired++;
                    if (fired == repeats)
                        e.Remove ();
                    return true;
                });
            timer.Start();
            return evnt;
        }

        [KRPCProcedure]
        public static KRPC.Service.Event RemoveEventAfter (uint milliseconds) {
            // An event that ends without firing
            int elapsed = 0;
            var timer = new System.Timers.Timer (milliseconds);
            timer.Elapsed += (s, e) => {
                Volatile.Write (ref elapsed, 1);
                timer.Enabled = false;
            };
            var evnt = new KRPC.Service.Event (
                (KRPC.Service.Event e) => {
                    if (Volatile.Read (ref elapsed) == 1)
                        e.Remove ();
                    return false;
                });
            timer.Start();
            return evnt;
        }

        /// <summary>
        /// Deprecated procedure documentation string.
        /// </summary>
        [KRPCProcedure]
        [Obsolete ("Use <see cref='FloatToString'/> instead.")]
        public static string DeprecatedProcedure (float value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Deprecated procedure with no reason documentation string.
        /// </summary>
        [KRPCProcedure]
        [Obsolete]
        public static string DeprecatedProcedureNoMessage (float value)
        {
            return value.ToString (CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Deprecated property documentation string.
        /// </summary>
        [KRPCProperty]
        [Obsolete ("Use <see cref='StringProperty'/> instead.")]
        public static string DeprecatedProperty { get; set; } = "value";

        /// <summary>
        /// Deprecated class documentation string.
        /// </summary>
        [KRPCClass]
        [Obsolete ("Use <see cref='TestClass'/> instead.")]
        public sealed class DeprecatedClass : Equatable<DeprecatedClass>
        {
            public sealed override bool Equals (DeprecatedClass other)
            {
                return !ReferenceEquals (other, null);
            }

            public sealed override int GetHashCode ()
            {
                return 0;
            }

            /// <summary>
            /// Deprecated method documentation string.
            /// </summary>
            [KRPCMethod]
            [Obsolete ("Use <see cref='TestClass.GetValue'/> instead.")]
            public string DeprecatedMethod ()
            {
                return "value";
            }

            /// <summary>
            /// Method with no deprecation of its own documentation string.
            /// </summary>
            [KRPCMethod]
            public string InheritedMethod ()
            {
                return "value";
            }

            /// <summary>
            /// Static method with no deprecation of its own documentation string.
            /// </summary>
            [KRPCMethod]
            public static string InheritedStaticMethod ()
            {
                return "value";
            }

            /// <summary>
            /// Property with no deprecation of its own documentation string.
            /// </summary>
            [KRPCProperty]
            public string InheritedProperty { get; set; } = "value";
        }

        /// <summary>
        /// Create an instance of a deprecated class documentation string.
        /// </summary>
        [KRPCProcedure]
        [Obsolete ("Use <see cref='CreateTestObject'/> instead.")]
        public static DeprecatedClass CreateDeprecatedClass ()
        {
            return new DeprecatedClass ();
        }

        /// <summary>
        /// Deprecated enum documentation string.
        /// </summary>
        [KRPCEnum]
        [Serializable]
        [Obsolete ("Use <see cref='TestEnum'/> instead.")]
        public enum DeprecatedEnum
        {
            /// <summary>
            /// Deprecated enum ValueA documentation string.
            /// </summary>
            ValueA,
            /// <summary>
            /// Deprecated enum ValueB documentation string.
            /// </summary>
            [Obsolete ("Use <see cref='ValueA'/> instead.")]
            ValueB
        }

        /// <summary>
        /// Partly deprecated enum documentation string.
        /// </summary>
        [KRPCEnum]
        [Serializable]
        public enum PartlyDeprecatedEnum
        {
            /// <summary>
            /// Partly deprecated enum ValueA documentation string.
            /// </summary>
            ValueA,
            /// <summary>
            /// Partly deprecated enum ValueB documentation string.
            /// </summary>
            [Obsolete ("Use <see cref='ValueA'/> instead.")]
            ValueB
        }

        /// <summary>
        /// Deprecated struct documentation string.
        /// </summary>
        [KRPCStruct]
        [Obsolete ("Use <see cref='TestStruct'/> instead.")]
        public struct DeprecatedStruct
        {
            /// <summary>
            /// Deprecated struct Value documentation string.
            /// </summary>
            [KRPCProperty]
            public int Value { get; set; }

            /// <summary>
            /// Deprecated struct OldValue documentation string.
            /// </summary>
            [KRPCProperty]
            [Obsolete ("Use <see cref='Value'/> instead.")]
            public int OldValue { get; set; }
        }

        /// <summary>
        /// Partly deprecated struct documentation string.
        /// </summary>
        [KRPCStruct]
        public struct PartlyDeprecatedStruct
        {
            /// <summary>
            /// Partly deprecated struct Value documentation string.
            /// </summary>
            [KRPCProperty]
            public int Value { get; set; }

            /// <summary>
            /// Partly deprecated struct OldValue documentation string.
            /// </summary>
            [KRPCProperty]
            [Obsolete ("Use <see cref='Value'/> instead.")]
            public int OldValue { get; set; }
        }

        /// <summary>
        /// Procedure returning a deprecated struct documentation string.
        /// </summary>
        [KRPCProcedure]
        [Obsolete ("Use <see cref='TestStruct'/> instead.")]
        public static DeprecatedStruct DeprecatedStructProcedure ()
        {
            return new DeprecatedStruct ();
        }

        /// <summary>
        /// Procedure returning a partly deprecated struct documentation string.
        /// </summary>
        [KRPCProcedure]
        public static PartlyDeprecatedStruct PartlyDeprecatedStructProcedure ()
        {
            return new PartlyDeprecatedStruct ();
        }

        /// <summary>
        /// Deprecated exception documentation string.
        /// </summary>
        [KRPCException]
        [Obsolete ("Use <see cref='CustomException'/> instead.")]
        public sealed class DeprecatedException : System.Exception
        {
            public DeprecatedException ()
            {
            }

            public DeprecatedException (string message)
            : base (message)
            {
            }

            public DeprecatedException (string message, System.Exception innerException)
            : base (message, innerException)
            {
            }
        }

        // The special values of the numeric types as default arguments. Each is a compile-time
        // constant, so they are plain optional parameters and not KRPCDefaultValue factories.
        // Every generated client has to spell them in a way its language accepts, which the
        // client builds check by compiling the generated stubs.

        /// <summary>
        /// Procedure whose defaults are the special values of double.
        /// </summary>
        [KRPCProcedure]
        public static IList<double> DoubleSpecialDefaults (
            double nan = double.NaN,
            double infinity = double.PositiveInfinity,
            double negativeInfinity = double.NegativeInfinity,
            double maximum = double.MaxValue,
            double lowest = double.MinValue)
        {
            return new List<double> { nan, infinity, negativeInfinity, maximum, lowest };
        }

        /// <summary>
        /// Procedure whose defaults are the special values of float, plus a finite fraction
        /// that no float can hold exactly and a whole number.
        /// </summary>
        [KRPCProcedure]
        public static IList<float> FloatSpecialDefaults (
            float nan = float.NaN,
            float infinity = float.PositiveInfinity,
            float negativeInfinity = float.NegativeInfinity,
            float maximum = float.MaxValue,
            float lowest = float.MinValue,
            float fraction = 0.1f,
            float whole = 10f)
        {
            return new List<float> {
                nan, infinity, negativeInfinity, maximum, lowest, fraction, whole
            };
        }

        /// <summary>
        /// Procedure whose defaults are the extremes of int.
        /// </summary>
        [KRPCProcedure]
        public static IList<int> Int32SpecialDefaults (
            int maximum = int.MaxValue, int minimum = int.MinValue)
        {
            return new List<int> { maximum, minimum };
        }

        /// <summary>
        /// Procedure whose defaults are the extremes of long.
        /// </summary>
        [KRPCProcedure]
        public static IList<long> Int64SpecialDefaults (
            long maximum = long.MaxValue, long minimum = long.MinValue)
        {
            return new List<long> { maximum, minimum };
        }

        /// <summary>
        /// Procedure whose default is the largest uint.
        /// </summary>
        [KRPCProcedure]
        public static IList<uint> Uint32SpecialDefaults (uint maximum = uint.MaxValue)
        {
            return new List<uint> { maximum };
        }

        /// <summary>
        /// Procedure whose default is the largest ulong.
        /// </summary>
        [KRPCProcedure]
        public static IList<ulong> Uint64SpecialDefaults (ulong maximum = ulong.MaxValue)
        {
            return new List<ulong> { maximum };
        }

        /// <summary>
        /// A procedure named Service, as the C# client names the class of a service.
        /// </summary>
        [KRPCProcedure]
        public static int Service ()
        {
            return 0;
        }

        /// <summary>
        /// A procedure whose C++ helpers are named as the procedures declared after it.
        /// </summary>
        [KRPCProcedure]
        public static int Count ()
        {
            return 0;
        }

        /// <summary>
        /// A procedure named after the C++ call helper of Count.
        /// </summary>
        [KRPCProcedure]
        public static int CountCall ()
        {
            return 0;
        }

        /// <summary>
        /// A procedure named after the C++ call template helper of Count.
        /// </summary>
        [KRPCProcedure]
        public static int CountCallTemplate ()
        {
            return 0;
        }

        /// <summary>
        /// A property whose C++ helpers are named as the procedures declared after it.
        /// </summary>
        [KRPCProperty]
        public static int Level { get; set; }

        /// <summary>
        /// A procedure named after the C++ call helper of the getter of Level.
        /// </summary>
        [KRPCProcedure]
        public static int LevelCall ()
        {
            return 0;
        }

        /// <summary>
        /// A procedure named after the C++ call helper of the setter of Level.
        /// </summary>
        [KRPCProcedure]
        public static int SetLevelCall ()
        {
            return 0;
        }

        /// <summary>
        /// A new object of the class named Object.
        /// </summary>
        /// <param name="name">The name of the object.</param>
        /// <returns>The object.</returns>
        [KRPCProcedure]
        public static Object CreateObject (string name)
        {
            return new Object (name);
        }

        /// <summary>
        /// A class named Object.
        /// </summary>
        [KRPCClass]
        public sealed class Object : Equatable<Object>
        {
            /// <summary>
            /// Create an object.
            /// </summary>
            public Object (string name)
            {
                Name = name;
            }

            /// <summary>
            /// The name of the object.
            /// </summary>
            [KRPCProperty]
            public string Name { get; private set; }

            public override bool Equals (Object other)
            {
                return !ReferenceEquals (other, null) && Name == other.Name;
            }

            public override int GetHashCode ()
            {
                return Name.GetHashCode ();
            }
        }

        /// <summary>
        /// A new circle.
        /// </summary>
        [KRPCProcedure]
        public static Circle CreateCircle (string name, double radius)
        {
            return new Circle (name, radius);
        }

        /// <summary>
        /// A new triangle.
        /// </summary>
        [KRPCProcedure]
        public static Triangle CreateTriangle (string name)
        {
            return new Triangle (name);
        }

        /// <summary>
        /// The description of a shape.
        /// </summary>
        [KRPCProcedure]
        public static string DescribeShape (Shape shape)
        {
            return shape.Describe ();
        }

        /// <summary>
        /// Returns the shape it is given, as a shape.
        /// </summary>
        [KRPCProcedure]
        public static Shape EchoShape (Shape shape)
        {
            return shape;
        }

        /// <summary>
        /// Returns the shapes it is given, as shapes.
        /// </summary>
        [KRPCProcedure]
        public static IList<Shape> EchoShapes (IList<Shape> shapes)
        {
            return shapes;
        }

        /// <summary>
        /// A base class, for the inheritance requirements.
        /// </summary>
        [KRPCClass]
        public abstract class Shape : Equatable<Shape>
        {
            readonly Guid id = Guid.NewGuid ();

            /// <summary>
            /// Create a shape.
            /// </summary>
            protected Shape (string name)
            {
                Name = name;
            }

            /// <summary>
            /// The name of the shape.
            /// </summary>
            [KRPCProperty]
            public string Name { get; set; }

            /// <summary>
            /// A description of the shape.
            /// </summary>
            [KRPCMethod]
            public string Describe ()
            {
                return Kind + " " + Name;
            }

            /// <summary>
            /// A method named after the C++ call helper of <see cref="Circle.Area"/>.
            /// </summary>
            [KRPCMethod]
            public double AreaCall ()
            {
                return 0;
            }

            /// <summary>
            /// The kind of shape, which varies the description by class.
            /// </summary>
            protected abstract string Kind { get; }

            /// <summary>
            /// The kind of a shape.
            /// </summary>
            /// <param name="shape">The shape.</param>
            [KRPCMethod]
            public static string KindOf (Shape shape)
            {
                return shape.Kind;
            }

            public override bool Equals (Shape other)
            {
                return !ReferenceEquals (other, null) && id == other.id;
            }

            public override int GetHashCode ()
            {
                return id.GetHashCode ();
            }
        }

        /// <summary>
        /// A class derived from <see cref="Shape"/>.
        /// </summary>
        [KRPCClass]
        public sealed class Circle : Shape
        {
            /// <summary>
            /// Create a circle.
            /// </summary>
            public Circle (string name, double radius) : base (name)
            {
                Radius = radius;
            }

            /// <summary>
            /// The radius of the circle.
            /// </summary>
            [KRPCProperty]
            public double Radius { get; set; }

            /// <summary>
            /// The area of the circle, whose C++ stream helper is named apart from the method of
            /// the base class.
            /// </summary>
            [KRPCMethod]
            public double Area ()
            {
                return System.Math.PI * Radius * Radius;
            }

            /// <summary>
            /// The description of the circle, named as the C++ call helper of the method of
            /// the base class, which is named apart from it.
            /// </summary>
            [KRPCMethod]
            public string DescribeCall ()
            {
                return Describe ();
            }

            /// <summary>
            /// A new circle with a radius of one.
            /// </summary>
            /// <param name="name">The name of the circle.</param>
            [KRPCMethod]
            public static Circle Unit (string name)
            {
                return new Circle (name, 1);
            }

            /// <summary>
            /// The kind of shape.
            /// </summary>
            protected override string Kind {
                get { return "circle"; }
            }
        }

        /// <summary>
        /// A second class derived from <see cref="Shape"/>.
        /// </summary>
        [KRPCClass]
        public sealed class Triangle : Shape
        {
            /// <summary>
            /// Create a triangle.
            /// </summary>
            public Triangle (string name) : base (name)
            {
            }

            /// <summary>
            /// The kind of shape.
            /// </summary>
            protected override string Kind {
                get { return "triangle"; }
            }
        }
    }
}
