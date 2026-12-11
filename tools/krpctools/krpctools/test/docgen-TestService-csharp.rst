.. default-domain:: cs
.. highlight:: csharp

.. namespace:: KRPC.Client.Services.TestService


.. class:: TestService

   Service documentation string.

   .. property:: int AccessorGameScenesProperty { get; set; }

      A property whose getter is available in fewer game scenes than its setter.

      :Game Scenes: getter: Flight; setter: All

   .. function:: string AddMultipleValues(float x, int y, long z)



      :parameters:





   

   .. function:: System.Collections.Generic.IDictionary<string,TestClass> AddToObjectDictionary(System.Collections.Generic.IDictionary<string,TestClass> d, string key)



      :parameters:




   

   .. function:: System.Collections.Generic.IList<TestClass> AddToObjectList(System.Collections.Generic.IList<TestClass> l, string value)



      :parameters:




   

   .. function:: System.Collections.Generic.ISet<TestClass> AddToObjectSet(System.Collections.Generic.ISet<TestClass> h, string value)



      :parameters:




   

   .. function:: int BlockingProcedure(int n, int sum = 0)



      :parameters:




   
      :Multi-Tick: May take more than one game update to complete.

   .. function:: string BoolToString(bool value)



      :parameters:



   

   .. function:: byte[] BytesDefault(byte[] x = null)



      :parameters:

       * **x** -- If null, defaults to ``new byte[] { 0xca, 0xfe }``.

   

   .. function:: string BytesToHexString(byte[] value)



      :parameters:



   

   .. function:: int Count()

      A procedure whose C++ helpers are named as the procedures declared after it.


   

   .. function:: int CountCall()

      A procedure named after the C++ call helper of Count.


   

   .. function:: int CountCallTemplate()

      A procedure named after the C++ call template helper of Count.


   

   .. function:: int Counter(string id = "", int divisor = 1)



      :parameters:




   

   .. function:: TestStruct CounterStruct(string id = "")

      Returns a struct whose IntField counts the number of times it has been called,
      so that a stream on it changes on every update.

      :parameters:



   

   .. function:: Circle CreateCircle(string name, double radius)

      A new circle.

      :parameters:




   

   .. function:: DeprecatedClass CreateDeprecatedClass()

      .. warning:: Deprecated. Use :meth:`TestService.CreateTestObject <TestService.TestService.CreateTestObject>` instead.

      Create an instance of a deprecated class documentation string.


   

   .. function:: Object CreateObject(string name)

      A new object of the class named Object.

      :parameters:

       * **name** -- The name of the object.

      :returns: The object.
   

   .. function:: TestClass CreateTestObject(string value)



      :parameters:



   

   .. function:: Triangle CreateTriangle(string name)

      A new triangle.

      :parameters:



   

   .. property:: int DeprecatedAccessorsProperty { get; set; }

      .. warning:: Deprecated (getter). Use :prop:`TestService.StringProperty <TestService.TestService.StringProperty>` instead.

      .. warning:: Deprecated (setter). Set :prop:`TestService.StringProperty <TestService.TestService.StringProperty>` instead.

      A deprecated property whose setter gives its own reason.

   

   .. function:: string DeprecatedProcedure(float value)

      .. warning:: Deprecated. Use :meth:`TestService.FloatToString <TestService.TestService.FloatToString>` instead.

      Deprecated procedure documentation string.

      :parameters:



   

   .. function:: string DeprecatedProcedureNoMessage(float value)

      .. warning:: Deprecated.

      Deprecated procedure with no reason documentation string.

      :parameters:



   

   .. property:: string DeprecatedProperty { get; set; }

      .. warning:: Deprecated. Use :prop:`TestService.StringProperty <TestService.TestService.StringProperty>` instead.

      Deprecated property documentation string.

   

   .. property:: int DeprecatedSetterProperty { get; set; }

      .. warning:: Deprecated (setter). Use :prop:`TestService.StringProperty <TestService.TestService.StringProperty>` instead.

      A property whose setter alone is deprecated.

   

   .. function:: DeprecatedStruct DeprecatedStructProcedure()

      .. warning:: Deprecated. Use :type:`TestStruct` instead.

      Procedure returning a deprecated struct documentation string.


   

   .. function:: string DescribeShape(Shape shape)

      The description of a shape.

      :parameters:



   

   .. function:: System.Collections.Generic.IDictionary<int,bool> DictionaryDefault(System.Collections.Generic.IDictionary<int,bool> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.Dictionary<int,bool> { { 1, false }, { 2, true } }``.

   

   .. function:: System.Collections.Generic.IList<double> DoubleSpecialDefaults(double nan = double.NaN, double infinity = double.PositiveInfinity, double negativeInfinity = double.NegativeInfinity, double maximum = double.MaxValue, double lowest = double.MinValue)

      Procedure whose defaults are the special values of double.

      :parameters:







   

   .. function:: string DoubleToString(double value)



      :parameters:



   

   .. function:: string DumpExpressionTree(KRPC.Expression expression)

      The expression tree of a function, as text.

      :parameters:



   

   .. function:: TestBranch EchoBranch(TestBranch value)



      :parameters:



   

   .. function:: System.Collections.Generic.IDictionary<string,TestClass> EchoDictionaryOfNullableObjects(System.Collections.Generic.IDictionary<string,TestClass> d)



      :parameters:



   

   .. function:: TestGrid EchoGrid(TestGrid value)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<int?> EchoListOfNullableInts(System.Collections.Generic.IList<int?> l)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<TestClass> EchoListOfNullableObjects(System.Collections.Generic.IList<TestClass> l)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<System.Collections.Generic.IList<TestClass>> EchoNestedListOfNullableObjects(System.Collections.Generic.IList<System.Collections.Generic.IList<TestClass>> l)



      :parameters:



   

   .. function:: TestNestedNullableStruct EchoNestedNullableStruct(TestNestedNullableStruct value)



      :parameters:



   

   .. function:: bool? EchoNullableBool(bool? value)



      :parameters:



   

   .. function:: byte[] EchoNullableBytes(byte[] value)



      :parameters:



   

   .. function:: System.Collections.Generic.IDictionary<string,int> EchoNullableDictionary(System.Collections.Generic.IDictionary<string,int> d)



      :parameters:



   

   .. function:: double? EchoNullableDouble(double? value)



      :parameters:



   

   .. function:: TestEnum? EchoNullableEnum(TestEnum? x)



      :parameters:



   

   .. function:: TestFlags? EchoNullableFlags(TestFlags? x)



      :parameters:



   

   .. function:: float? EchoNullableFloat(float? value)



      :parameters:



   

   .. function:: int? EchoNullableInt(int? value)

      Returns the given value.

      :parameters:

       * **value** -- The value, or ``null``.

      :returns: The value.
   

   .. function:: System.Collections.Generic.IList<int> EchoNullableList(System.Collections.Generic.IList<int> l)



      :parameters:



   

   .. function:: long? EchoNullableLong(long? value)



      :parameters:



   

   .. function:: System.Collections.Generic.ISet<int> EchoNullableSet(System.Collections.Generic.ISet<int> h)



      :parameters:



   

   .. function:: string EchoNullableString(string value)



      :parameters:



   

   .. function:: System.Tuple<int,long> EchoNullableTuple(System.Tuple<int,long> t)



      :parameters:



   

   .. function:: uint? EchoNullableUInt(uint? value)



      :parameters:



   

   .. function:: ulong? EchoNullableULong(ulong? value)



      :parameters:



   

   .. function:: Shape EchoShape(Shape shape)

      Returns the shape it is given, as a shape.

      :parameters:



   

   .. function:: System.Collections.Generic.IList<Shape> EchoShapes(System.Collections.Generic.IList<Shape> shapes)

      Returns the shapes it is given, as shapes.

      :parameters:



   

   .. function:: System.Collections.Generic.ISet<string> EchoStringSet(System.Collections.Generic.ISet<string> h)



      :parameters:



   

   .. function:: TestClass EchoTestObject(TestClass value)



      :parameters:



   

   .. function:: TestTree EchoTree(TestTree value)



      :parameters:



   

   .. function:: System.Tuple<int,TestClass> EchoTupleWithANullableObject(System.Tuple<int,TestClass> t)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<string> EmptyListDefault(System.Collections.Generic.IList<string> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.List<string> { }``.

   

   .. function:: TestEnum EnumDefault(TestEnum x = TestEnum.ValueC)



      :parameters:



   

   .. function:: TestEnum EnumEcho(TestEnum x)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<TestEnum> EnumListDefault(System.Collections.Generic.IList<TestEnum> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.List<TestEnum> { TestEnum.ValueB, TestEnum.ValueC }``.

   

   .. function:: string EnumToString(TestEnum x)



      :parameters:



   

   .. function:: TestFlags FlagsDefault(TestFlags x = TestFlags.ValueA | TestFlags.ValueC)



      :parameters:



   

   .. function:: TestFlags FlagsEcho(TestFlags x)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<TestFlags> FlagsListEcho(System.Collections.Generic.IList<TestFlags> x)



      :parameters:



   

   .. function:: TestFlagsStruct FlagsStructEcho(TestFlagsStruct x)



      :parameters:



   

   .. function:: int FlagsToInt(TestFlags x)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<float> FloatSpecialDefaults(float nan = float.NaN, float infinity = float.PositiveInfinity, float negativeInfinity = float.NegativeInfinity, float maximum = float.MaxValue, float lowest = float.MinValue, float fraction = 0.1f, float whole = 10.0f)

      Procedure whose defaults are the special values of float, plus a finite fraction
      that no float can hold exactly and a whole number.

      :parameters:









   

   .. function:: string FloatToString(float value)

      Procedure documentation string.

      :parameters:



   

   .. function:: byte[] HexStringToBytes(string value)



      :parameters:



   

   .. function:: System.Collections.Generic.IDictionary<string,int> IncrementDictionary(System.Collections.Generic.IDictionary<string,int> d)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<int> IncrementList(System.Collections.Generic.IList<int> l)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<TestStruct> IncrementListOfStructs(System.Collections.Generic.IList<TestStruct> l)



      :parameters:



   

   .. function:: System.Collections.Generic.IDictionary<string,System.Collections.Generic.IList<int>> IncrementNestedCollection(System.Collections.Generic.IDictionary<string,System.Collections.Generic.IList<int>> d)



      :parameters:



   

   .. function:: System.Collections.Generic.ISet<int> IncrementSet(System.Collections.Generic.ISet<int> h)



      :parameters:



   

   .. function:: System.Tuple<int,long> IncrementTuple(System.Tuple<int,long> t)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<int> Int32SpecialDefaults(int maximum = int.MaxValue, int minimum = int.MinValue)

      Procedure whose defaults are the extremes of int.

      :parameters:




   

   .. function:: string Int32ToString(int value)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<long> Int64SpecialDefaults(long maximum = long.MaxValue, long minimum = long.MinValue)

      Procedure whose defaults are the extremes of long.

      :parameters:




   

   .. function:: string Int64ToString(long value)



      :parameters:



   

   .. function:: TestFlags IntToFlags(int x)



      :parameters:



   

   .. function:: SparseEnum IntToSparseEnum(int x)



      :parameters:



   

   .. function:: string JoinWithAtSign(string firstValue, string from)

      Returns *firstValue* and *from* joined by an at
      sign, e.g. ``name@host``. The parameter names are:

      * a name in camel case, and
      * a name that is a keyword in some languages.

      :parameters:

       * **firstValue** -- The string before the at sign.
       * **from** -- The string after the at sign.

      :returns: The strings joined.
   

   .. property:: int Level { get; set; }

      A property whose C++ helpers are named as the procedures declared after it.

   

   .. function:: int LevelCall()

      A procedure named after the C++ call helper of the getter of Level.


   

   .. function:: System.Collections.Generic.IList<int> ListDefault(System.Collections.Generic.IList<int> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.List<int> { 1, 2, 3 }``.

   

   .. function:: TestNestedStruct NestedStructEcho(TestNestedStruct x)



      :parameters:



   

   .. function:: TestClass NotNullableObject(TestClass value)



      :parameters:



   

   .. property:: int NotStreamableGetterProperty { get; set; }

      A property whose getter alone a stream cannot call.

   
      :Streamable: Not when getting it

   .. function:: int NotStreamableProcedure()

      A procedure that a stream cannot call.


   
      :Streamable: No

   .. function:: string NullDefault(TestClass obj = null)



      :parameters:



   

   .. property:: TestClass NullableObject { get; set; }



   

   .. function:: TestNullableStruct NullableStructEcho(TestNullableStruct x)



      :parameters:



   

   .. property:: TestClass ObjectProperty { get; set; }

      A property holding an object.

      :returns: The object, or ``null``.
   

   .. function:: KRPC.Client.Event OnTimer(uint milliseconds, uint repeats = 1)



      :parameters:




   
      :Streamable: No

   .. function:: string OptionalArguments(string x, string y = "foo", string z = "bar", TestClass obj = null)



      :parameters:






   

   .. function:: PartlyDeprecatedStruct PartlyDeprecatedStructProcedure()

      Procedure returning a partly deprecated struct documentation string.


   

   .. function:: KRPC.Client.Event RemoveEventAfter(uint milliseconds)



      :parameters:



   
      :Streamable: No

   .. function:: void RemoveTestObject(TestClass value)



      :parameters:



   

   .. function:: void ResetCustomExceptionLater()




   

   .. function:: void ResetInvalidOperationExceptionLater()




   

   .. function:: TestClass ReturnNullWhenNotAllowed()




   

   .. function:: int ScalarDefault(int x = 42)



      :parameters:



   

   .. function:: int Service_()

      A procedure named Service, as the C# client names the class of a service.


   

   .. function:: System.Collections.Generic.ISet<int> SetDefault(System.Collections.Generic.ISet<int> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Collections.Generic.HashSet<int> { 1, 2, 3 }``.

   

   .. function:: int SetLevelCall()

      A procedure named after the C++ call helper of the setter of Level.


   

   .. property:: int SetterOperationProperty { get; set; }

      A property whose setter is an operation.

   
      :Multi-Tick: Setting it may take more than one game update to complete.

   .. function:: void SomeGameScenesProcedure()

      A procedure available in some game scenes.


      :Game Scenes: Space Center, Flight

   .. function:: int SparseEnumToInt(SparseEnum x)



      :parameters:



   

   .. function:: string StringDefault(string x = "foo")



      :parameters:



   

   .. property:: string StringProperty { get; set; }

      Property documentation string.

   

   .. property:: string StringPropertyPrivateGet { set; }



   

   .. property:: string StringPropertyPrivateSet { get; }



   

   .. function:: bool StringToBool(string value)



      :parameters:



   

   .. function:: double StringToDouble(string value)



      :parameters:



   

   .. function:: TestEnum StringToEnum(string value)



      :parameters:



   

   .. function:: float StringToFloat(string value)



      :parameters:



   

   .. function:: int StringToInt32(string value)



      :parameters:



   

   .. function:: long StringToInt64(string value)



      :parameters:



   

   .. function:: uint StringToUInt32(string value)



      :parameters:



   

   .. function:: ulong StringToUInt64(string value)



      :parameters:



   

   .. function:: TestStruct StructDefault(TestStruct? x = null)



      :parameters:

       * **x** -- If null, defaults to ``new TestStruct(42, "alpha", TestEnum.ValueB, new System.Collections.Generic.List<int> { 1, 2, 3 })``.

   

   .. function:: TestStruct StructEcho(TestStruct x)



      :parameters:



   

   .. function:: TestStruct? StructEchoNullable(TestStruct? x)



      :parameters:



   

   .. function:: System.Tuple<TestClass,TestClass> SwapObjectTuple(System.Tuple<TestClass,TestClass> t)



      :parameters:



   

   .. function:: int ThrowArgumentException()




   

   .. function:: int ThrowArgumentNullException(string foo)



      :parameters:



   

   .. function:: int ThrowArgumentOutOfRangeException(int foo)



      :parameters:



   

   .. function:: int ThrowCustomException()

      Throws a :type:`CustomException`.


   

      .. note::

         Links to each kind of member: :type:`TestService <TestService.TestService>`, :type:`TestClass`,
         :type:`TestEnum`, :type:`TestStruct`, :type:`KRPC.InvalidOperationException`,
         :meth:`TestService.FloatToString <TestService.TestService.FloatToString>`, :prop:`TestService.StringProperty <TestService.TestService.StringProperty>`,
         :prop:`TestService.StringPropertyPrivateGet <TestService.TestService.StringPropertyPrivateGet>`, :meth:`TestClass.FloatToString`,
         :meth:`TestClass.StaticMethod`, :prop:`TestClass.IntProperty`,
         :prop:`TestClass.StringPropertyPrivateGet`, :value:`TestEnum.ValueA` and
         :prop:`TestStruct.IntField`.

   .. function:: int ThrowCustomExceptionAfterYielding(int yields)

      Throws a :type:`CustomException` after waiting the given number of updates.

      :parameters:



   
      :Multi-Tick: May take more than one game update to complete.

   .. function:: int ThrowCustomExceptionLater()




   

   .. function:: int ThrowInvalidOperationException()




   

   .. function:: int ThrowInvalidOperationExceptionLater()




   

   .. function:: int ThrowMappedException(string name)

      Throws the system exception of the given name, which the server maps to the KRPC
      exception of that name.

      :parameters:



   

   .. function:: System.Tuple<int,bool> TupleDefault(System.Tuple<int,bool> x = null)



      :parameters:

       * **x** -- If null, defaults to ``new System.Tuple<int,bool>(1, false)``.

   

   .. function:: string UInt32ToString(uint value)



      :parameters:



   

   .. function:: string UInt64ToString(ulong value)



      :parameters:



   

   .. function:: System.Collections.Generic.IList<uint> Uint32SpecialDefaults(uint maximum = uint.MaxValue)

      Procedure whose default is the largest uint.

      :parameters:



   

   .. function:: System.Collections.Generic.IList<ulong> Uint64SpecialDefaults(ulong maximum = ulong.MaxValue)

      Procedure whose default is the largest ulong.

      :parameters:



   



.. class:: Bound_

   A class named after the class a class with static methods nests.

   .. function:: static int Make(IConnection connection)

      A static method, which gives the class its nested class of static methods.


   



.. class:: ByteString

   A class named ByteString.



.. class:: Circle

   A class derived from :type:`Shape`.

   | Base class: :type:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :type:`Shape`: :meth:`AreaCall <Shape.AreaCall>`, :meth:`Describe <Shape.Describe>`, :prop:`Name <Shape.Name>`

   .. function:: double Area()

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.


   

   .. function:: string DescribeCall()

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.


   

   .. property:: double Radius { get; set; }

      The radius of the circle.

   

   .. function:: static Circle Unit(IConnection connection, string name)

      A new circle with a radius of one.

      :parameters:

       * **name** -- The name of the circle.

   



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


   

   .. function:: string InheritedMethod()

      Method with no deprecation of its own documentation string.


   

   .. property:: string InheritedProperty { get; set; }

      Property with no deprecation of its own documentation string.

   

   .. function:: static string InheritedStaticMethod(IConnection connection)

      Static method with no deprecation of its own documentation string.


   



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


   

   .. function:: int Bound_()

      A method named after the class that holds the bound static methods of a class.


   

   .. function:: int ClassOf()

      A method named after a method of a Penlight class.


   

   .. function:: static int Create(IConnection connection)

      A static method whose C++ call helper is named as the static method declared after it.


   

   .. function:: static int CreateCall(IConnection connection)

      A static method named after the C++ call helper of Create.


   

   .. function:: int Float()

      A method named after a Python builtin.


   

   .. function:: int HashCode()

      A method named after a method of java.lang.Object.


   

   .. function:: int InstanceParameters(int client, int connection, int instance, int returnValue, int returnValueIsNull, int NULL, int krpc, int java, int com, int org, int nameof, int self, int cls, int invoke, int procedureCall)

      A method with parameters named after names in the generated code.

      :parameters:

















   

   .. function:: int Krpc()

      A method named after the Python client package.


   

   .. function:: static NamesStruct MakeStruct(IConnection connection, int bound)

      A structure with the given value in its field named Bound.

      :parameters:

       * **bound** -- The value.

   

   .. function:: static int Parameters(IConnection connection, int client, int connection, int instance, int returnValue, int returnValueIsNull, int NULL, int krpc, int java, int com, int org, int nameof, int self, int cls, int invoke, int procedureCall)

      A static method with parameters named after names in the generated code.

      :parameters:

















   

   .. property:: int Property { get; set; }

      A property named after a Python builtin.

   

   .. function:: int SetSizeCall()

      A method named after the C++ call helper of the setter of Size.


   

   .. property:: int Size { get; set; }

      A property whose C++ helpers are named as the methods declared after it.

   

   .. function:: int SizeCall()

      A method named after the C++ call helper of the getter of Size.


   

   .. function:: string ToString_(int value)

      A method named after a method of java.lang.Object.

      :parameters:



   

   .. function:: int Total()

      A method whose C++ helpers are named as the methods declared after it.


   

   .. function:: int TotalCall()

      A method named after the C++ call helper of Total.


   

   .. function:: int TotalCallTemplate()

      A method named after the C++ call template helper of Total.


   

   .. function:: static int Uint64T(IConnection connection)

      A method named after a C++ integer type.


   

   .. property:: int Value { get; set; }

      A property declared after the property named Property.

   

   .. function:: double WithDefaults(double x = double.NaN, int y = int.MaxValue)

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :parameters:




   



.. class:: None

   A class named after a keyword of Python.



.. class:: Object

   A class named Object.

   .. property:: string Name { get; }

      The name of the object.

   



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

   | Derived classes: :type:`Circle`, :type:`Triangle`

   .. function:: double AreaCall()

      A method named after the C++ call helper of :meth:`Circle.Area`.


   

   .. function:: string Describe()

      A description of the shape.


   

   .. function:: static string KindOf(IConnection connection, Shape shape)

      The kind of a shape.

      :parameters:

       * **shape** -- The shape.

   

   .. property:: string Name { get; set; }

      The name of the shape.

   



.. class:: Stream

   A class named Stream.



.. class:: String

   A class named String.



.. class:: TestClass

   Class documentation string.

   .. function:: TestClass EchoNullableObject(TestClass value)



      :parameters:



   

   .. function:: string FloatToString(float x)



      :parameters:



   

   .. function:: string GetValue()

      Method documentation string.


   

   .. property:: int IntProperty { get; set; }

      Property documentation string.

   

   .. property:: TestClass ObjectProperty { get; set; }

      A property of the object, holding another object.

      :returns: The other object, or ``null``.
   

   .. function:: string ObjectToString(TestClass other)



      :parameters:



   

   .. function:: string OptionalArguments(string x, string y = "foo", string z = "bar", TestClass obj = null)



      :parameters:






   

   .. function:: static string StaticMethod(IConnection connection, string a = "", string b = "")

      Returns static followed by *a* and *b*.

      :parameters:

       * **a** -- The first string.
       * **b** -- The second string.

      :returns: The strings joined.
   

   .. function:: static TestClass StaticNullableObject(IConnection connection, TestClass value)



      :parameters:



   

   .. function:: static string StaticOptionalArguments(IConnection connection, string x, string y = "foo", string z = "bar", TestClass obj = null)



      :parameters:






   

   .. property:: string StringPropertyPrivateGet { set; }



   

   .. property:: string StringPropertyPrivateSet { get; }



   



.. class:: TestServiceConnection

   A class named after the connection type of the generated Python module.



.. class:: Triangle

   A second class derived from :type:`Shape`.

   | Base class: :type:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :type:`Shape`: :meth:`AreaCall <Shape.AreaCall>`, :meth:`Describe <Shape.Describe>`, :prop:`Name <Shape.Name>`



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


.. struct:: TestBranch

   A branch, which holds its leaves.

   .. function:: TestBranch(string name, System.Collections.Generic.IList<TestLeaf> leaves)

      Construct a TestBranch from the values of its fields.


   .. property:: string Name { get; }



   .. property:: System.Collections.Generic.IList<TestLeaf> Leaves { get; }




.. struct:: TestFlagsStruct

   Flags struct documentation string.

   .. function:: TestFlagsStruct(TestFlags flagsField)

      Construct a TestFlagsStruct from the values of its fields.


   .. property:: TestFlags FlagsField { get; }




.. struct:: TestGrid

   A grid of cells, each of which is a grid.

   .. function:: TestGrid(string name, System.Collections.Generic.IList<System.Collections.Generic.IList<TestGrid>> cells)

      Construct a TestGrid from the values of its fields.


   .. property:: string Name { get; }



   .. property:: System.Collections.Generic.IList<System.Collections.Generic.IList<TestGrid>> Cells { get; }




.. struct:: TestLeaf

   A leaf, which holds a branch.

   .. function:: TestLeaf(int value, TestBranch branch)

      Construct a TestLeaf from the values of its fields.


   .. property:: int Value { get; }



   .. property:: TestBranch Branch { get; }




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




.. struct:: TestTree

   A node of a tree, which holds its children.

   .. function:: TestTree(int value, System.Collections.Generic.IList<TestTree> children)

      Construct a TestTree from the values of its fields.


   .. property:: int Value { get; }



   .. property:: System.Collections.Generic.IList<TestTree> Children { get; }




.. class:: CustomException



   A subclass of :type:`KRPC.Client.ServerException`.



.. class:: DeprecatedException

   .. warning:: Deprecated. Use :type:`CustomException` instead.

   Deprecated exception documentation string.

   A subclass of :type:`KRPC.Client.ServerException`.



.. class:: RuntimeError

   An exception named RuntimeError.

   A subclass of :type:`KRPC.Client.ServerException`.
