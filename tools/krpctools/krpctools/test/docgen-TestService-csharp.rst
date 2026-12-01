.. default-domain:: cs
.. highlight:: csharp

.. namespace:: KRPC.Client.Services.TestService


.. class:: TestService

   Service documentation string.

   .. function:: string AddMultipleValues(float x, int y, long z)



      :parameters:





      :Game Scenes: All

   .. function:: System.Collections.Generic.IDictionary<string,TestClass> AddToObjectDictionary(System.Collections.Generic.IDictionary<string,TestClass> d, string key)



      :parameters:




      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<TestClass> AddToObjectList(System.Collections.Generic.IList<TestClass> l, string value)



      :parameters:




      :Game Scenes: All

   .. function:: System.Collections.Generic.ISet<TestClass> AddToObjectSet(System.Collections.Generic.ISet<TestClass> h, string value)



      :parameters:




      :Game Scenes: All

   .. function:: int BlockingProcedure(int n, int sum = 0)



      :parameters:




      :Game Scenes: All

   .. function:: string BoolToString(bool value)



      :parameters:



      :Game Scenes: All

   .. function:: byte[] BytesDefault(byte[] x = null)



      :parameters:

       * **x** -- If null, defaults to ``new byte[] { 0xca, 0xfe }``.

      :Game Scenes: All

   .. function:: string BytesToHexString(byte[] value)



      :parameters:



      :Game Scenes: All

   .. function:: int Count()

      A procedure whose C++ helpers are named as the procedures declared after it.


      :Game Scenes: All

   .. function:: int CountCall()

      A procedure named after the C++ call helper of Count.


      :Game Scenes: All

   .. function:: int CountCallTemplate()

      A procedure named after the C++ call template helper of Count.


      :Game Scenes: All

   .. function:: int CountStream()

      A procedure named after the C++ stream helper of Count.


      :Game Scenes: All

   .. function:: int Counter(string id = "", int divisor = 1)



      :parameters:




      :Game Scenes: All

   .. function:: TestStruct CounterStruct(string id = "")

      Returns a struct whose IntField counts the number of times it has been called,
      so that a stream on it changes on every update.

      :parameters:



      :Game Scenes: All

   .. function:: Circle CreateCircle(string name, double radius)

      A new circle.

      :parameters:




      :Game Scenes: All

   .. function:: DeprecatedClass CreateDeprecatedClass()

      .. warning:: Deprecated. Use :meth:`TestService.CreateTestObject <TestService.TestService.CreateTestObject>` instead.

      Create an instance of a deprecated class documentation string.


      :Game Scenes: All

   .. function:: Object CreateObject(string name)

      A new object of the class named Object.

      :parameters:

       * **name** -- The name of the object.

      :returns: The object.
      :Game Scenes: All

   .. function:: TestClass CreateTestObject(string value)



      :parameters:



      :Game Scenes: All

   .. function:: Triangle CreateTriangle(string name)

      A new triangle.

      :parameters:



      :Game Scenes: All

   .. function:: string DeprecatedProcedure(float value)

      .. warning:: Deprecated. Use :meth:`TestService.FloatToString <TestService.TestService.FloatToString>` instead.

      Deprecated procedure documentation string.

      :parameters:



      :Game Scenes: All

   .. function:: string DeprecatedProcedureNoMessage(float value)

      .. warning:: Deprecated.

      Deprecated procedure with no reason documentation string.

      :parameters:



      :Game Scenes: All

   .. property:: string DeprecatedProperty { get; set; }

      .. warning:: Deprecated. Use :prop:`TestService.StringProperty <TestService.TestService.StringProperty>` instead.

      Deprecated property documentation string.

      :Game Scenes: All

   .. function:: DeprecatedStruct DeprecatedStructProcedure()

      .. warning:: Deprecated. Use :type:`TestStruct` instead.

      Procedure returning a deprecated struct documentation string.


      :Game Scenes: All

   .. function:: string DescribeShape(Shape shape)

      The description of a shape.

      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IDictionary<int,bool> DictionaryDefault(System.Collections.Generic.IDictionary<int,bool> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.Dictionary<int,bool> { { 1, false }, { 2, true } }``.

      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<double> DoubleSpecialDefaults(double nan = double.NaN, double infinity = double.PositiveInfinity, double negativeInfinity = double.NegativeInfinity, double maximum = double.MaxValue, double lowest = double.MinValue)

      Procedure whose defaults are the special values of double.

      :parameters:







      :Game Scenes: All

   .. function:: string DoubleToString(double value)



      :parameters:



      :Game Scenes: All

   .. function:: string DumpExpressionTree(KRPC.Expression expression)

      The expression tree of a function, as text.

      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IDictionary<string,TestClass> EchoDictionaryOfNullableObjects(System.Collections.Generic.IDictionary<string,TestClass> d)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<int?> EchoListOfNullableInts(System.Collections.Generic.IList<int?> l)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<TestClass> EchoListOfNullableObjects(System.Collections.Generic.IList<TestClass> l)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<System.Collections.Generic.IList<TestClass>> EchoNestedListOfNullableObjects(System.Collections.Generic.IList<System.Collections.Generic.IList<TestClass>> l)



      :parameters:



      :Game Scenes: All

   .. function:: TestNestedNullableStruct EchoNestedNullableStruct(TestNestedNullableStruct value)



      :parameters:



      :Game Scenes: All

   .. function:: bool? EchoNullableBool(bool? value)



      :parameters:



      :Game Scenes: All

   .. function:: byte[] EchoNullableBytes(byte[] value)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IDictionary<string,int> EchoNullableDictionary(System.Collections.Generic.IDictionary<string,int> d)



      :parameters:



      :Game Scenes: All

   .. function:: double? EchoNullableDouble(double? value)



      :parameters:



      :Game Scenes: All

   .. function:: TestEnum? EchoNullableEnum(TestEnum? x)



      :parameters:



      :Game Scenes: All

   .. function:: TestFlags? EchoNullableFlags(TestFlags? x)



      :parameters:



      :Game Scenes: All

   .. function:: float? EchoNullableFloat(float? value)



      :parameters:



      :Game Scenes: All

   .. function:: int? EchoNullableInt(int? value)

      Returns the given value.

      :parameters:

       * **value** -- The value, or ``null``.

      :returns: The value.
      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<int> EchoNullableList(System.Collections.Generic.IList<int> l)



      :parameters:



      :Game Scenes: All

   .. function:: long? EchoNullableLong(long? value)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.ISet<int> EchoNullableSet(System.Collections.Generic.ISet<int> h)



      :parameters:



      :Game Scenes: All

   .. function:: string EchoNullableString(string value)



      :parameters:



      :Game Scenes: All

   .. function:: System.Tuple<int,long> EchoNullableTuple(System.Tuple<int,long> t)



      :parameters:



      :Game Scenes: All

   .. function:: uint? EchoNullableUInt(uint? value)



      :parameters:



      :Game Scenes: All

   .. function:: ulong? EchoNullableULong(ulong? value)



      :parameters:



      :Game Scenes: All

   .. function:: Shape EchoShape(Shape shape)

      Returns the shape it is given, as a shape.

      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<Shape> EchoShapes(System.Collections.Generic.IList<Shape> shapes)

      Returns the shapes it is given, as shapes.

      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.ISet<string> EchoStringSet(System.Collections.Generic.ISet<string> h)



      :parameters:



      :Game Scenes: All

   .. function:: TestClass EchoTestObject(TestClass value)



      :parameters:



      :Game Scenes: All

   .. function:: System.Tuple<int,TestClass> EchoTupleWithANullableObject(System.Tuple<int,TestClass> t)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<string> EmptyListDefault(System.Collections.Generic.IList<string> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.List<string> { }``.

      :Game Scenes: All

   .. function:: TestEnum EnumDefault(TestEnum x = TestEnum.ValueC)



      :parameters:



      :Game Scenes: All

   .. function:: TestEnum EnumEcho(TestEnum x)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<TestEnum> EnumListDefault(System.Collections.Generic.IList<TestEnum> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.List<TestEnum> { TestEnum.ValueB, TestEnum.ValueC }``.

      :Game Scenes: All

   .. function:: string EnumToString(TestEnum x)



      :parameters:



      :Game Scenes: All

   .. function:: TestFlags FlagsDefault(TestFlags x = TestFlags.ValueA | TestFlags.ValueC)



      :parameters:



      :Game Scenes: All

   .. function:: TestFlags FlagsEcho(TestFlags x)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<TestFlags> FlagsListEcho(System.Collections.Generic.IList<TestFlags> x)



      :parameters:



      :Game Scenes: All

   .. function:: TestFlagsStruct FlagsStructEcho(TestFlagsStruct x)



      :parameters:



      :Game Scenes: All

   .. function:: int FlagsToInt(TestFlags x)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<float> FloatSpecialDefaults(float nan = float.NaN, float infinity = float.PositiveInfinity, float negativeInfinity = float.NegativeInfinity, float maximum = float.MaxValue, float lowest = float.MinValue, float fraction = 0.1f, float whole = 10.0f)

      Procedure whose defaults are the special values of float, plus a finite fraction
      that no float can hold exactly and a whole number.

      :parameters:









      :Game Scenes: All

   .. function:: string FloatToString(float value)

      Procedure documentation string.

      :parameters:



      :Game Scenes: All

   .. function:: byte[] HexStringToBytes(string value)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IDictionary<string,int> IncrementDictionary(System.Collections.Generic.IDictionary<string,int> d)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<int> IncrementList(System.Collections.Generic.IList<int> l)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<TestStruct> IncrementListOfStructs(System.Collections.Generic.IList<TestStruct> l)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IDictionary<string,System.Collections.Generic.IList<int>> IncrementNestedCollection(System.Collections.Generic.IDictionary<string,System.Collections.Generic.IList<int>> d)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.ISet<int> IncrementSet(System.Collections.Generic.ISet<int> h)



      :parameters:



      :Game Scenes: All

   .. function:: System.Tuple<int,long> IncrementTuple(System.Tuple<int,long> t)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<int> Int32SpecialDefaults(int maximum = int.MaxValue, int minimum = int.MinValue)

      Procedure whose defaults are the extremes of int.

      :parameters:




      :Game Scenes: All

   .. function:: string Int32ToString(int value)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<long> Int64SpecialDefaults(long maximum = long.MaxValue, long minimum = long.MinValue)

      Procedure whose defaults are the extremes of long.

      :parameters:




      :Game Scenes: All

   .. function:: string Int64ToString(long value)



      :parameters:



      :Game Scenes: All

   .. function:: TestFlags IntToFlags(int x)



      :parameters:



      :Game Scenes: All

   .. function:: SparseEnum IntToSparseEnum(int x)



      :parameters:



      :Game Scenes: All

   .. function:: string JoinWithAtSign(string firstValue, string from)

      Returns *firstValue* and *from* joined by an at
      sign, e.g. ``name@host``. The parameter names are:

      * a name in camel case, and
      * a name that is a keyword in some languages.

      :parameters:

       * **firstValue** -- The string before the at sign.
       * **from** -- The string after the at sign.

      :returns: The strings joined.
      :Game Scenes: All

   .. property:: int Level { get; set; }

      A property whose C++ helpers are named as the procedures declared after it.

      :Game Scenes: All

   .. function:: int LevelStream()

      A procedure named after the C++ stream helper of the getter of Level.


      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<int> ListDefault(System.Collections.Generic.IList<int> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.List<int> { 1, 2, 3 }``.

      :Game Scenes: All

   .. function:: TestNestedStruct NestedStructEcho(TestNestedStruct x)



      :parameters:



      :Game Scenes: All

   .. function:: TestClass NotNullableObject(TestClass value)



      :parameters:



      :Game Scenes: All

   .. function:: string NullDefault(TestClass obj = null)



      :parameters:



      :Game Scenes: All

   .. property:: TestClass NullableObject { get; set; }



      :Game Scenes: All

   .. function:: TestNullableStruct NullableStructEcho(TestNullableStruct x)



      :parameters:



      :Game Scenes: All

   .. property:: TestClass ObjectProperty { get; set; }

      A property holding an object.

      :returns: The object, or ``null``.
      :Game Scenes: All

   .. function:: KRPC.Client.Event OnTimer(uint milliseconds, uint repeats = 1)



      :parameters:




      :Game Scenes: All

   .. function:: string OptionalArguments(string x, string y = "foo", string z = "bar", TestClass obj = null)



      :parameters:






      :Game Scenes: All

   .. function:: PartlyDeprecatedStruct PartlyDeprecatedStructProcedure()

      Procedure returning a partly deprecated struct documentation string.


      :Game Scenes: All

   .. function:: KRPC.Client.Event RemoveEventAfter(uint milliseconds)



      :parameters:



      :Game Scenes: All

   .. function:: void RemoveTestObject(TestClass value)



      :parameters:



      :Game Scenes: All

   .. function:: void ResetCustomExceptionLater()




      :Game Scenes: All

   .. function:: void ResetInvalidOperationExceptionLater()




      :Game Scenes: All

   .. function:: TestClass ReturnNullWhenNotAllowed()




      :Game Scenes: All

   .. function:: int ScalarDefault(int x = 42)



      :parameters:



      :Game Scenes: All

   .. function:: int Service_()

      A procedure named Service, as the C# client names the class of a service.


      :Game Scenes: All

   .. function:: System.Collections.Generic.ISet<int> SetDefault(System.Collections.Generic.ISet<int> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.HashSet<int> { 1, 2, 3 }``.

      :Game Scenes: All

   .. function:: int SetLevelCall()

      A procedure named after the C++ call helper of the setter of Level.


      :Game Scenes: All

   .. function:: int SparseEnumToInt(SparseEnum x)



      :parameters:



      :Game Scenes: All

   .. function:: string StringDefault(string x = "foo")



      :parameters:



      :Game Scenes: All

   .. property:: string StringProperty { get; set; }

      Property documentation string.

      :Game Scenes: All

   .. property:: string StringPropertyPrivateGet { set; }



      :Game Scenes: All

   .. property:: string StringPropertyPrivateSet { get; }



      :Game Scenes: All

   .. function:: bool StringToBool(string value)



      :parameters:



      :Game Scenes: All

   .. function:: double StringToDouble(string value)



      :parameters:



      :Game Scenes: All

   .. function:: TestEnum StringToEnum(string value)



      :parameters:



      :Game Scenes: All

   .. function:: float StringToFloat(string value)



      :parameters:



      :Game Scenes: All

   .. function:: int StringToInt32(string value)



      :parameters:



      :Game Scenes: All

   .. function:: long StringToInt64(string value)



      :parameters:



      :Game Scenes: All

   .. function:: uint StringToUInt32(string value)



      :parameters:



      :Game Scenes: All

   .. function:: ulong StringToUInt64(string value)



      :parameters:



      :Game Scenes: All

   .. function:: TestStruct StructDefault(TestStruct? x = null)



      :parameters:

       * **x** -- If null, defaults to ``new TestStruct(42, "alpha", TestEnum.ValueB, new System.Collections.Generic.List<int> { 1, 2, 3 })``.

      :Game Scenes: All

   .. function:: TestStruct StructEcho(TestStruct x)



      :parameters:



      :Game Scenes: All

   .. function:: TestStruct? StructEchoNullable(TestStruct? x)



      :parameters:



      :Game Scenes: All

   .. function:: System.Tuple<TestClass,TestClass> SwapObjectTuple(System.Tuple<TestClass,TestClass> t)



      :parameters:



      :Game Scenes: All

   .. function:: int ThrowArgumentException()




      :Game Scenes: All

   .. function:: int ThrowArgumentNullException(string foo)



      :parameters:



      :Game Scenes: All

   .. function:: int ThrowArgumentOutOfRangeException(int foo)



      :parameters:



      :Game Scenes: All

   .. function:: int ThrowCustomException()

      Throws a :type:`CustomException`.


      :Game Scenes: All


      .. note::

         Links to each kind of member: :type:`TestService <TestService.TestService>`, :type:`TestClass`,
         :type:`TestEnum`, :type:`TestStruct`, :type:`KRPC.InvalidOperationException`,
         :meth:`TestService.FloatToString <TestService.TestService.FloatToString>`, :prop:`TestService.StringProperty <TestService.TestService.StringProperty>`,
         :prop:`TestService.StringPropertyPrivateGet <TestService.TestService.StringPropertyPrivateGet>`, :meth:`TestClass.FloatToString`,
         :meth:`TestClass.StaticMethod`, :prop:`TestClass.IntProperty`,
         :prop:`TestClass.StringPropertyPrivateGet`, :value:`TestEnum.ValueA` and
         :prop:`TestStruct.IntField`.

   .. function:: int ThrowCustomExceptionAfterYielding(int yields)

      Throws a :type:`CustomException` after yielding the given number of times.

      :parameters:



      :Game Scenes: All

   .. function:: int ThrowCustomExceptionLater()




      :Game Scenes: All

   .. function:: int ThrowInvalidOperationException()




      :Game Scenes: All

   .. function:: int ThrowInvalidOperationExceptionLater()




      :Game Scenes: All

   .. function:: int ThrowMappedException(string name)

      Throws the system exception of the given name, which the server maps to the KRPC
      exception of that name.

      :parameters:



      :Game Scenes: All

   .. function:: System.Tuple<int,bool> TupleDefault(System.Tuple<int,bool> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Tuple<int,bool>(1, false)``.

      :Game Scenes: All

   .. function:: string UInt32ToString(uint value)



      :parameters:



      :Game Scenes: All

   .. function:: string UInt64ToString(ulong value)



      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<uint> Uint32SpecialDefaults(uint maximum = uint.MaxValue)

      Procedure whose default is the largest uint.

      :parameters:



      :Game Scenes: All

   .. function:: System.Collections.Generic.IList<ulong> Uint64SpecialDefaults(ulong maximum = ulong.MaxValue)

      Procedure whose default is the largest ulong.

      :parameters:



      :Game Scenes: All



.. class:: Bound_

   A class named after the class a class with static methods nests.

   .. function:: static int Make(IConnection connection)

      A static method, which gives the class its nested class of static methods.


      :Game Scenes: All



.. class:: ByteString

   A class named ByteString.



.. class:: Circle

   A class derived from :type:`Shape`.

   .. function:: double Area()

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.


      :Game Scenes: All

   .. function:: double AreaStream()

      A method named after the C++ stream helper of :meth:`Circle.Area`.


      :Game Scenes: All

   .. function:: string Describe()

      A description of the shape.


      :Game Scenes: All

   .. function:: string DescribeStream()

      The description of the circle, named as the C++ stream helper of the method of
      the base class, which is named apart from it.


      :Game Scenes: All

   .. property:: string Name { get; set; }

      The name of the shape.

      :Game Scenes: All

   .. property:: double Radius { get; set; }

      The radius of the circle.

      :Game Scenes: All

   .. function:: static Circle Unit(IConnection connection, string name)

      A new circle with a radius of one.

      :parameters:

       * **name** -- The name of the circle.

      :Game Scenes: All



.. class:: ClassBase

   A class named ClassBase.



.. class:: Client

   A class named Client.



.. class:: ClientService

   A class named after the alias of the service in the generated JavaScript.



.. class:: Connection

   A class named Connection.



.. class:: DeprecatedClass

   .. warning:: Deprecated. Use :type:`TestClass` instead.

   Deprecated class documentation string.

   .. function:: string DeprecatedMethod()

      .. warning:: Deprecated. Use :meth:`TestClass.GetValue` instead.

      Deprecated method documentation string.


      :Game Scenes: All

   .. function:: string InheritedMethod()

      Method with no deprecation of its own documentation string.


      :Game Scenes: All

   .. property:: string InheritedProperty { get; set; }

      Property with no deprecation of its own documentation string.

      :Game Scenes: All

   .. function:: static string InheritedStaticMethod(IConnection connection)

      Static method with no deprecation of its own documentation string.


      :Game Scenes: All



.. class:: DocEnum

   A class named DocEnum.



.. class:: Encoder

   A class named Encoder.



.. class:: Event

   A class named Event.



.. class:: Exception

   A class named Exception.



.. class:: ExtensionMethods_

   A class named after the class that reaches a service in the generated C# code.



.. class:: IConnection

   A class named IConnection.



.. class:: IEquatable

   A class named IEquatable.



.. class:: List

   A class named List.



.. class:: NamedTuple

   A class named NamedTuple.



.. class:: Names

   A class whose members are named after names in the generated code.

   .. function:: static int Bind_(IConnection connection)

      A static method named after the method that binds the static methods of a class
      to a connection.


      :Game Scenes: All

   .. function:: int Bound_()

      A method named after the class that holds the bound static methods of a class.


      :Game Scenes: All

   .. function:: int ClassOf()

      A method named after a method of a Penlight class.


      :Game Scenes: All

   .. function:: static int Create(IConnection connection)

      A static method whose C++ stream helper is named as the static method declared after it.


      :Game Scenes: All

   .. function:: static int CreateStream(IConnection connection)

      A static method named after the C++ stream helper of Create.


      :Game Scenes: All

   .. function:: int Float()

      A method named after a Python builtin.


      :Game Scenes: All

   .. function:: int HashCode()

      A method named after a method of java.lang.Object.


      :Game Scenes: All

   .. function:: int InstanceParameters(int client, int connection, int instance, int returnValue, int returnValueIsNull, int NULL, int krpc, int java, int com, int org, int nameof, int self, int cls, int invoke, int procedureCall)

      A method with parameters named after names in the generated code.

      :parameters:

















      :Game Scenes: All

   .. function:: int Krpc()

      A method named after the Python client package.


      :Game Scenes: All

   .. function:: static NamesStruct MakeStruct(IConnection connection, int bound)

      A structure with the given value in its field named Bound.

      :parameters:

       * **bound** -- The value.

      :Game Scenes: All

   .. function:: static int Parameters(IConnection connection, int client, int connection, int instance, int returnValue, int returnValueIsNull, int NULL, int krpc, int java, int com, int org, int nameof, int self, int cls, int invoke, int procedureCall)

      A static method with parameters named after names in the generated code.

      :parameters:

















      :Game Scenes: All

   .. property:: int Property { get; set; }

      A property named after a Python builtin.

      :Game Scenes: All

   .. function:: int SetSizeCall()

      A method named after the C++ call helper of the setter of Size.


      :Game Scenes: All

   .. property:: int Size { get; set; }

      A property whose C++ helpers are named as the methods declared after it.

      :Game Scenes: All

   .. function:: int SizeStream()

      A method named after the C++ stream helper of the getter of Size.


      :Game Scenes: All

   .. function:: string ToString_(int value)

      A method named after a method of java.lang.Object.

      :parameters:



      :Game Scenes: All

   .. function:: int Total()

      A method whose C++ helpers are named as the methods declared after it.


      :Game Scenes: All

   .. function:: int TotalCall()

      A method named after the C++ call helper of Total.


      :Game Scenes: All

   .. function:: int TotalCallTemplate()

      A method named after the C++ call template helper of Total.


      :Game Scenes: All

   .. function:: int TotalStream()

      A method named after the C++ stream helper of Total.


      :Game Scenes: All

   .. function:: static int Uint64T(IConnection connection)

      A method named after a C++ integer type.


      :Game Scenes: All

   .. property:: int Value { get; set; }

      A property declared after the property named Property.

      :Game Scenes: All

   .. function:: double WithDefaults(double x = double.NaN, int y = int.MaxValue)

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :parameters:




      :Game Scenes: All



.. class:: None

   A class named after a keyword of Python.



.. class:: Object

   A class named Object.

   .. property:: string Name { get; }

      The name of the object.

      :Game Scenes: All



.. class:: Optional

   A class named Optional.



.. class:: Override

   A class named Override.



.. class:: RPCException

   A class named RPCException.



.. class:: RemoteObject

   A class named RemoteObject.



.. class:: Serializable

   A class named Serializable.



.. class:: Server

   A class named after the namespace of server forms in the generated JavaScript.



.. class:: Service_

   A class named after the class a generated module or namespace declares for its service.



.. class:: Shape

   A base class, for the inheritance requirements.

   .. function:: double AreaStream()

      A method named after the C++ stream helper of :meth:`Circle.Area`.


      :Game Scenes: All

   .. function:: string Describe()

      A description of the shape.


      :Game Scenes: All

   .. function:: static string KindOf(IConnection connection, Shape shape)

      The kind of a shape.

      :parameters:

       * **shape** -- The shape.

      :Game Scenes: All

   .. property:: string Name { get; set; }

      The name of the shape.

      :Game Scenes: All



.. class:: Stream

   A class named Stream.



.. class:: String

   A class named String.



.. class:: TestClass

   Class documentation string.

   .. function:: TestClass EchoNullableObject(TestClass value)



      :parameters:



      :Game Scenes: All

   .. function:: string FloatToString(float x)



      :parameters:



      :Game Scenes: All

   .. function:: string GetValue()

      Method documentation string.


      :Game Scenes: All

   .. property:: int IntProperty { get; set; }

      Property documentation string.

      :Game Scenes: All

   .. property:: TestClass ObjectProperty { get; set; }

      A property of the object, holding another object.

      :returns: The other object, or ``null``.
      :Game Scenes: All

   .. function:: string ObjectToString(TestClass other)



      :parameters:



      :Game Scenes: All

   .. function:: string OptionalArguments(string x, string y = "foo", string z = "bar", TestClass obj = null)



      :parameters:






      :Game Scenes: All

   .. function:: static string StaticMethod(IConnection connection, string a = "", string b = "")

      Returns static followed by *a* and *b*.

      :parameters:

       * **a** -- The first string.
       * **b** -- The second string.

      :returns: The strings joined.
      :Game Scenes: All

   .. function:: static TestClass StaticNullableObject(IConnection connection, TestClass value)



      :parameters:



      :Game Scenes: All

   .. function:: static string StaticOptionalArguments(IConnection connection, string x, string y = "foo", string z = "bar", TestClass obj = null)



      :parameters:






      :Game Scenes: All

   .. property:: string StringPropertyPrivateGet { set; }



      :Game Scenes: All

   .. property:: string StringPropertyPrivateSet { get; }



      :Game Scenes: All



.. class:: TestServiceConnection

   A class named after the connection type of the generated Python module.



.. class:: Triangle

   A second class derived from :type:`Shape`.

   .. function:: double AreaStream()

      A method named after the C++ stream helper of :meth:`Circle.Area`.


      :Game Scenes: All

   .. function:: string Describe()

      A description of the shape.


      :Game Scenes: All

   .. property:: string Name { get; set; }

      The name of the shape.

      :Game Scenes: All



.. class:: Tuple

   A class named Tuple.



.. class:: TypeSpecs

   A class named TypeSpecs.



.. class:: UInt64

   A class named UInt64.



.. enum:: DeprecatedEnum

   .. warning:: Deprecated. Use :type:`TestEnum` instead.

   Deprecated enum documentation string.


   .. enumerator:: ValueA

      Deprecated enum ValueA documentation string.


   .. enumerator:: ValueB

      .. warning:: Deprecated. Use :value:`DeprecatedEnum.ValueA` instead.

      Deprecated enum ValueB documentation string.



.. enum:: NamesEnum

   An enumeration whose values are named after names in the generated code.


   .. enumerator:: Mro

      A value named after the method of a Python class that Enum reserves.


   .. enumerator:: ToString_

      A value named after a member of a JavaScript object.



.. enum:: PartlyDeprecatedEnum

   Partly deprecated enum documentation string.


   .. enumerator:: ValueA

      Partly deprecated enum ValueA documentation string.


   .. enumerator:: ValueB

      .. warning:: Deprecated. Use :value:`PartlyDeprecatedEnum.ValueA` instead.

      Partly deprecated enum ValueB documentation string.



.. enum:: SparseEnum

   Enum with sparse, unordered and negative values.


   .. enumerator:: ValueA




   .. enumerator:: ValueB




   .. enumerator:: ValueC





.. enum:: TestEnum

   Enum documentation string.


   .. enumerator:: ValueA

      Enum ValueA documentation string.


   .. enumerator:: ValueB

      Enum ValueB documentation string.


   .. enumerator:: ValueC

      Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
      :math:`\frac{1}{2} \rho v^{2}`.



.. enum:: TestFlags

   Flags documentation string.

   A flags enumeration. :std:ref:`csharp-client-flags` shows how to combine its values.


   .. enumerator:: None

      Flags None documentation string.


   .. enumerator:: ValueA

      Flags ValueA documentation string.


   .. enumerator:: ValueAB

      Flags ValueAB documentation string.


   .. enumerator:: ValueB

      Flags ValueB documentation string.


   .. enumerator:: ValueC

      Flags ValueC documentation string.



.. struct:: DeprecatedStruct

   .. warning:: Deprecated. Use :type:`TestStruct` instead.

   Deprecated struct documentation string.

   .. function:: DeprecatedStruct(int value, int oldValue)

      Construct a DeprecatedStruct from the values of its fields.


   .. property:: int Value { get; }

      Deprecated struct Value documentation string.

   .. property:: int OldValue { get; }

      .. warning:: Deprecated. Use :prop:`DeprecatedStruct.Value` instead.

      Deprecated struct OldValue documentation string.


.. struct:: NamesStruct

   A structure whose fields are named after names in the generated code.

   .. function:: NamesStruct(int other, int result, int java, int krpc, int class_, int bound_)

      Construct a NamesStruct from the values of its fields.


   .. property:: int Other { get; }

      A value.

   .. property:: int Result { get; }

      A value.

   .. property:: int Java { get; }

      A value.

   .. property:: int Krpc { get; }

      A value.

   .. property:: int Class { get; }

      A value.

   .. property:: int Bound_ { get; }

      A value named after the class of static methods bound to a connection.


.. struct:: PartlyDeprecatedStruct

   Partly deprecated struct documentation string.

   .. function:: PartlyDeprecatedStruct(int value, int oldValue)

      Construct a PartlyDeprecatedStruct from the values of its fields.


   .. property:: int Value { get; }

      Partly deprecated struct Value documentation string.

   .. property:: int OldValue { get; }

      .. warning:: Deprecated. Use :prop:`PartlyDeprecatedStruct.Value` instead.

      Partly deprecated struct OldValue documentation string.


.. struct:: TestFlagsStruct

   Flags struct documentation string.

   .. function:: TestFlagsStruct(TestFlags flagsField)

      Construct a TestFlagsStruct from the values of its fields.


   .. property:: TestFlags FlagsField { get; }




.. struct:: TestNestedNullableStruct

   Nested nullable struct documentation string.

   .. function:: TestNestedNullableStruct(System.Collections.Generic.IList<TestClass> listField, string stringField)

      Construct a TestNestedNullableStruct from the values of its fields.


   .. property:: System.Collections.Generic.IList<TestClass> ListField { get; }



   .. property:: string StringField { get; }




.. struct:: TestNestedStruct

   Nested struct documentation string.

   .. function:: TestNestedStruct(TestStruct structField, TestClass objectField, string stringField)

      Construct a TestNestedStruct from the values of its fields.


   .. property:: TestStruct StructField { get; }



   .. property:: TestClass ObjectField { get; }



   .. property:: string StringField { get; }




.. struct:: TestNullableStruct

   Nullable struct documentation string.

   .. function:: TestNullableStruct(int intField, int? nullableIntField, TestEnum? nullableEnumField, string nullableStringField, TestClass nullableObjectField)

      Construct a TestNullableStruct from the values of its fields.


   .. property:: int IntField { get; }



   .. property:: int? NullableIntField { get; }



   .. property:: TestEnum? NullableEnumField { get; }



   .. property:: string NullableStringField { get; }



   .. property:: TestClass NullableObjectField { get; }




.. struct:: TestStruct

   Struct documentation string.

   .. function:: TestStruct(int intField, string stringField, TestEnum enumField, System.Collections.Generic.IList<int> listField)

      Construct a TestStruct from the values of its fields.


   .. property:: int IntField { get; }

      Struct IntField documentation string.

   .. property:: string StringField { get; }



   .. property:: TestEnum EnumField { get; }



   .. property:: System.Collections.Generic.IList<int> ListField { get; }




.. class:: CustomException



   A subclass of :type:`KRPC.Client.ServerException`.



.. class:: DeprecatedException

   .. warning:: Deprecated. Use :type:`CustomException` instead.

   Deprecated exception documentation string.

   A subclass of :type:`KRPC.Client.ServerException`.



.. class:: RuntimeError

   An exception named RuntimeError.

   A subclass of :type:`KRPC.Client.ServerException`.
