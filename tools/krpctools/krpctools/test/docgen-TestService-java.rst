.. default-domain:: java
.. highlight:: java

.. package:: krpc.client.services.TestService


.. type:: public class TestService

   Service documentation string.

   .. method:: int getAccessorGameScenesProperty()

   .. method:: void setAccessorGameScenesProperty(int value)

      A property whose getter is available in fewer game scenes than its setter.

      :Game Scenes: getter: Flight; setter: All

   .. method:: String addMultipleValues(float x, int y, long z)



      :param float x:
      :param int y:
      :param long z:
   

   .. method:: java.util.Map<String,TestClass> addToObjectDictionary(java.util.Map<String,TestClass> d, String key)



      :param java.util.Map<String,TestClass> d:
      :param String key:
   

   .. method:: java.util.List<TestClass> addToObjectList(java.util.List<TestClass> l, String value)



      :param java.util.List<TestClass> l:
      :param String value:
   

   .. method:: java.util.Set<TestClass> addToObjectSet(java.util.Set<TestClass> h, String value)



      :param java.util.Set<TestClass> h:
      :param String value:
   

   .. method:: int blockingProcedure(int n, int sum)



      :param int n:
      :param int sum:
   
      :Multi-Tick: May take more than one game update to complete.

   .. method:: String boolToString(boolean value)



      :param boolean value:
   

   .. method:: byte[] bytesDefault(byte[] x)



      :param byte[] x:
   

   .. method:: String bytesToHexString(byte[] value)



      :param byte[] value:
   

   .. method:: int count()

      A procedure whose C++ helpers are named as the procedures declared after it.

   

   .. method:: int countCall()

      A procedure named after the C++ call helper of Count.

   

   .. method:: int countCallTemplate()

      A procedure named after the C++ call template helper of Count.

   

   .. method:: int counter(String id, int divisor)



      :param String id:
      :param int divisor:
   

   .. method:: TestStruct counterStruct(String id)

      Returns a struct whose IntField counts the number of times it has been called,
      so that a stream on it changes on every update.

      :param String id:
   

   .. method:: Circle createCircle(String name, double radius)

      A new circle.

      :param String name:
      :param double radius:
   

   .. method:: DeprecatedClass createDeprecatedClass()

      .. warning:: Deprecated. Use :meth:`TestService.createTestObject(String)` instead.

      Create an instance of a deprecated class documentation string.

   

   .. method:: Object createObject(String name)

      A new object of the class named Object.

      :param String name: The name of the object.
      :returns: The object.
   

   .. method:: TestClass createTestObject(String value)



      :param String value:
   

   .. method:: Triangle createTriangle(String name)

      A new triangle.

      :param String name:
   

   .. method:: int getDeprecatedAccessorsProperty()

   .. method:: void setDeprecatedAccessorsProperty(int value)

      .. warning:: Deprecated (getter). Use :meth:`TestService.getStringProperty()` instead.

      .. warning:: Deprecated (setter). Set :meth:`TestService.getStringProperty()` instead.

      A deprecated property whose setter gives its own reason.

   

   .. method:: String deprecatedProcedure(float value)

      .. warning:: Deprecated. Use :meth:`TestService.floatToString(float)` instead.

      Deprecated procedure documentation string.

      :param float value:
   

   .. method:: String deprecatedProcedureNoMessage(float value)

      .. warning:: Deprecated.

      Deprecated procedure with no reason documentation string.

      :param float value:
   

   .. method:: String getDeprecatedProperty()

   .. method:: void setDeprecatedProperty(String value)

      .. warning:: Deprecated. Use :meth:`TestService.getStringProperty()` instead.

      Deprecated property documentation string.

   

   .. method:: int getDeprecatedSetterProperty()

   .. method:: void setDeprecatedSetterProperty(int value)

      .. warning:: Deprecated (setter). Use :meth:`TestService.getStringProperty()` instead.

      A property whose setter alone is deprecated.

   

   .. method:: DeprecatedStruct deprecatedStructProcedure()

      .. warning:: Deprecated. Use :type:`TestStruct` instead.

      Procedure returning a deprecated struct documentation string.

   

   .. method:: String describeShape(Shape shape)

      The description of a shape.

      :param Shape shape:
   

   .. method:: java.util.Map<Integer,Boolean> dictionaryDefault(java.util.Map<Integer,Boolean> x)



      :param java.util.Map<Integer,Boolean> x:
   

   .. method:: java.util.List<Double> doubleSpecialDefaults(double nan, double infinity, double negativeInfinity, double maximum, double lowest)

      Procedure whose defaults are the special values of double.

      :param double nan:
      :param double infinity:
      :param double negativeInfinity:
      :param double maximum:
      :param double lowest:
   

   .. method:: String doubleToString(double value)



      :param double value:
   

   .. method:: String dumpExpressionTree(KRPC.Expression expression)

      The expression tree of a function, as text.

      :param KRPC.Expression expression:
   

   .. method:: TestBranch echoBranch(TestBranch value)



      :param TestBranch value:
   

   .. method:: java.util.Map<String,TestClass> echoDictionaryOfNullableObjects(java.util.Map<String,TestClass> d)



      :param java.util.Map<String,TestClass> d:
   

   .. method:: TestGrid echoGrid(TestGrid value)



      :param TestGrid value:
   

   .. method:: java.util.List<Integer> echoListOfNullableInts(java.util.List<Integer> l)



      :param java.util.List<Integer> l:
   

   .. method:: java.util.List<TestClass> echoListOfNullableObjects(java.util.List<TestClass> l)



      :param java.util.List<TestClass> l:
   

   .. method:: java.util.List<java.util.List<TestClass>> echoNestedListOfNullableObjects(java.util.List<java.util.List<TestClass>> l)



      :param java.util.List<java.util.List<TestClass>> l:
   

   .. method:: TestNestedNullableStruct echoNestedNullableStruct(TestNestedNullableStruct value)



      :param TestNestedNullableStruct value:
   

   .. method:: Boolean echoNullableBool(Boolean value)



      :param Boolean value:
   

   .. method:: byte[] echoNullableBytes(byte[] value)



      :param byte[] value:
   

   .. method:: java.util.Map<String,Integer> echoNullableDictionary(java.util.Map<String,Integer> d)



      :param java.util.Map<String,Integer> d:
   

   .. method:: Double echoNullableDouble(Double value)



      :param Double value:
   

   .. method:: TestEnum echoNullableEnum(TestEnum x)



      :param TestEnum x:
   

   .. method:: TestFlags echoNullableFlags(TestFlags x)



      :param TestFlags x:
   

   .. method:: Float echoNullableFloat(Float value)



      :param Float value:
   

   .. method:: Integer echoNullableInt(Integer value)

      Returns the given value.

      :param Integer value: The value, or ``null``.
      :returns: The value.
   

   .. method:: java.util.List<Integer> echoNullableList(java.util.List<Integer> l)



      :param java.util.List<Integer> l:
   

   .. method:: Long echoNullableLong(Long value)



      :param Long value:
   

   .. method:: java.util.Set<Integer> echoNullableSet(java.util.Set<Integer> h)



      :param java.util.Set<Integer> h:
   

   .. method:: String echoNullableString(String value)



      :param String value:
   

   .. method:: org.javatuples.Pair<Integer,Long> echoNullableTuple(org.javatuples.Pair<Integer,Long> t)



      :param org.javatuples.Pair<Integer,Long> t:
   

   .. method:: Integer echoNullableUInt(Integer value)



      :param Integer value:
   

   .. method:: Long echoNullableULong(Long value)



      :param Long value:
   

   .. method:: Shape echoShape(Shape shape)

      Returns the shape it is given, as a shape.

      :param Shape shape:
   

   .. method:: java.util.List<Shape> echoShapes(java.util.List<Shape> shapes)

      Returns the shapes it is given, as shapes.

      :param java.util.List<Shape> shapes:
   

   .. method:: java.util.Set<String> echoStringSet(java.util.Set<String> h)



      :param java.util.Set<String> h:
   

   .. method:: TestClass echoTestObject(TestClass value)



      :param TestClass value:
   

   .. method:: TestTree echoTree(TestTree value)



      :param TestTree value:
   

   .. method:: org.javatuples.Pair<Integer,TestClass> echoTupleWithANullableObject(org.javatuples.Pair<Integer,TestClass> t)



      :param org.javatuples.Pair<Integer,TestClass> t:
   

   .. method:: java.util.List<String> emptyListDefault(java.util.List<String> x)



      :param java.util.List<String> x:
   

   .. method:: TestEnum enumDefault(TestEnum x)



      :param TestEnum x:
   

   .. method:: TestEnum enumEcho(TestEnum x)



      :param TestEnum x:
   

   .. method:: java.util.List<TestEnum> enumListDefault(java.util.List<TestEnum> x)



      :param java.util.List<TestEnum> x:
   

   .. method:: String enumToString(TestEnum x)



      :param TestEnum x:
   

   .. method:: TestFlags flagsDefault(TestFlags x)



      :param TestFlags x:
   

   .. method:: TestFlags flagsEcho(TestFlags x)



      :param TestFlags x:
   

   .. method:: java.util.List<TestFlags> flagsListEcho(java.util.List<TestFlags> x)



      :param java.util.List<TestFlags> x:
   

   .. method:: TestFlagsStruct flagsStructEcho(TestFlagsStruct x)



      :param TestFlagsStruct x:
   

   .. method:: int flagsToInt(TestFlags x)



      :param TestFlags x:
   

   .. method:: java.util.List<Float> floatSpecialDefaults(float nan, float infinity, float negativeInfinity, float maximum, float lowest, float fraction, float whole)

      Procedure whose defaults are the special values of float, plus a finite fraction
      that no float can hold exactly and a whole number.

      :param float nan:
      :param float infinity:
      :param float negativeInfinity:
      :param float maximum:
      :param float lowest:
      :param float fraction:
      :param float whole:
   

   .. method:: String floatToString(float value)

      Procedure documentation string.

      :param float value:
   

   .. method:: byte[] hexStringToBytes(String value)



      :param String value:
   

   .. method:: java.util.Map<String,Integer> incrementDictionary(java.util.Map<String,Integer> d)



      :param java.util.Map<String,Integer> d:
   

   .. method:: java.util.List<Integer> incrementList(java.util.List<Integer> l)



      :param java.util.List<Integer> l:
   

   .. method:: java.util.List<TestStruct> incrementListOfStructs(java.util.List<TestStruct> l)



      :param java.util.List<TestStruct> l:
   

   .. method:: java.util.Map<String,java.util.List<Integer>> incrementNestedCollection(java.util.Map<String,java.util.List<Integer>> d)



      :param java.util.Map<String,java.util.List<Integer>> d:
   

   .. method:: java.util.Set<Integer> incrementSet(java.util.Set<Integer> h)



      :param java.util.Set<Integer> h:
   

   .. method:: org.javatuples.Pair<Integer,Long> incrementTuple(org.javatuples.Pair<Integer,Long> t)



      :param org.javatuples.Pair<Integer,Long> t:
   

   .. method:: java.util.List<Integer> int32SpecialDefaults(int maximum, int minimum)

      Procedure whose defaults are the extremes of int.

      :param int maximum:
      :param int minimum:
   

   .. method:: String int32ToString(int value)



      :param int value:
   

   .. method:: java.util.List<Long> int64SpecialDefaults(long maximum, long minimum)

      Procedure whose defaults are the extremes of long.

      :param long maximum:
      :param long minimum:
   

   .. method:: String int64ToString(long value)



      :param long value:
   

   .. method:: TestFlags intToFlags(int x)



      :param int x:
   

   .. method:: SparseEnum intToSparseEnum(int x)



      :param int x:
   

   .. method:: String joinWithAtSign(String firstValue, String from)

      Returns *firstValue* and *from* joined by an at
      sign, e.g. ``name@host``. The parameter names are:

      * a name in camel case, and
      * a name that is a keyword in some languages.

      :param String firstValue: The string before the at sign.
      :param String from: The string after the at sign.
      :returns: The strings joined.
   

   .. method:: int getLevel()

   .. method:: void setLevel(int value)

      A property whose C++ helpers are named as the procedures declared after it.

   

   .. method:: int levelCall()

      A procedure named after the C++ call helper of the getter of Level.

   

   .. method:: java.util.List<Integer> listDefault(java.util.List<Integer> x)



      :param java.util.List<Integer> x:
   

   .. method:: TestNestedStruct nestedStructEcho(TestNestedStruct x)



      :param TestNestedStruct x:
   

   .. method:: TestClass notNullableObject(TestClass value)



      :param TestClass value:
   

   .. method:: int getNotStreamableGetterProperty()

   .. method:: void setNotStreamableGetterProperty(int value)

      A property whose getter alone a stream cannot call.

   
      :Streamable: Not when getting it

   .. method:: int notStreamableProcedure()

      A procedure that a stream cannot call.

   
      :Streamable: No

   .. method:: String nullDefault(TestClass obj)



      :param TestClass obj:
   

   .. method:: TestClass getNullableObject()

   .. method:: void setNullableObject(TestClass value)



   

   .. method:: TestNullableStruct nullableStructEcho(TestNullableStruct x)



      :param TestNullableStruct x:
   

   .. method:: TestClass getObjectProperty()

   .. method:: void setObjectProperty(TestClass value)

      A property holding an object.

      :returns: The object, or ``null``.
   

   .. method:: krpc.client.Event onTimer(int milliseconds, int repeats)



      :param int milliseconds:
      :param int repeats:
   
      :Streamable: No

   .. method:: String optionalArguments(String x, String y, String z, TestClass obj)



      :param String x:
      :param String y:
      :param String z:
      :param TestClass obj:
   

   .. method:: PartlyDeprecatedStruct partlyDeprecatedStructProcedure()

      Procedure returning a partly deprecated struct documentation string.

   

   .. method:: krpc.client.Event removeEventAfter(int milliseconds)



      :param int milliseconds:
   
      :Streamable: No

   .. method:: void removeTestObject(TestClass value)



      :param TestClass value:
   

   .. method:: void resetCustomExceptionLater()



   

   .. method:: void resetInvalidOperationExceptionLater()



   

   .. method:: TestClass returnNullWhenNotAllowed()



   

   .. method:: int scalarDefault(int x)



      :param int x:
   

   .. method:: int service()

      A procedure named Service, as the C# client names the class of a service.

   

   .. method:: java.util.Set<Integer> setDefault(java.util.Set<Integer> x)



      :param java.util.Set<Integer> x:
   

   .. method:: int setLevelCall()

      A procedure named after the C++ call helper of the setter of Level.

   

   .. method:: int getSetterOperationProperty()

   .. method:: void setSetterOperationProperty(int value)

      A property whose setter is an operation.

   
      :Multi-Tick: Setting it may take more than one game update to complete.

   .. method:: void someGameScenesProcedure()

      A procedure available in some game scenes.

      :Game Scenes: Space Center, Flight

   .. method:: int sparseEnumToInt(SparseEnum x)



      :param SparseEnum x:
   

   .. method:: String stringDefault(String x)



      :param String x:
   

   .. method:: String getStringProperty()

   .. method:: void setStringProperty(String value)

      Property documentation string.

   

   .. method:: void setStringPropertyPrivateGet(String value)



   

   .. method:: String getStringPropertyPrivateSet()




   

   .. method:: boolean stringToBool(String value)



      :param String value:
   

   .. method:: double stringToDouble(String value)



      :param String value:
   

   .. method:: TestEnum stringToEnum(String value)



      :param String value:
   

   .. method:: float stringToFloat(String value)



      :param String value:
   

   .. method:: int stringToInt32(String value)



      :param String value:
   

   .. method:: long stringToInt64(String value)



      :param String value:
   

   .. method:: int stringToUInt32(String value)



      :param String value:
   

   .. method:: long stringToUInt64(String value)



      :param String value:
   

   .. method:: TestStruct structDefault(TestStruct x)



      :param TestStruct x:
   

   .. method:: TestStruct structEcho(TestStruct x)



      :param TestStruct x:
   

   .. method:: TestStruct structEchoNullable(TestStruct x)



      :param TestStruct x:
   

   .. method:: org.javatuples.Pair<TestClass,TestClass> swapObjectTuple(org.javatuples.Pair<TestClass,TestClass> t)



      :param org.javatuples.Pair<TestClass,TestClass> t:
   

   .. method:: int throwArgumentException()



   

   .. method:: int throwArgumentNullException(String foo)



      :param String foo:
   

   .. method:: int throwArgumentOutOfRangeException(int foo)



      :param int foo:
   

   .. method:: int throwCustomException()

      Throws a :type:`CustomException`.

   

      .. note::

         Links to each kind of member: :type:`TestService`, :type:`TestClass`,
         :type:`TestEnum`, :type:`TestStruct`, :type:`KRPC.InvalidOperationException`,
         :meth:`TestService.floatToString(float)`, :meth:`TestService.getStringProperty()`,
         :meth:`TestService.setStringPropertyPrivateGet(String)`, :meth:`TestClass.floatToString(float)`,
         :meth:`TestClass.staticMethod(String, String)`, :meth:`TestClass.getIntProperty()`,
         :meth:`TestClass.setStringPropertyPrivateGet(String)`, :field:`TestEnum.VALUE_A` and
         :meth:`TestStruct.getIntField()`.

   .. method:: int throwCustomExceptionAfterYielding(int yields)

      Throws a :type:`CustomException` after waiting the given number of updates.

      :param int yields:
   
      :Multi-Tick: May take more than one game update to complete.

   .. method:: int throwCustomExceptionLater()



   

   .. method:: int throwInvalidOperationException()



   

   .. method:: int throwInvalidOperationExceptionLater()



   

   .. method:: int throwMappedException(String name)

      Throws the system exception of the given name, which the server maps to the KRPC
      exception of that name.

      :param String name:
   

   .. method:: org.javatuples.Pair<Integer,Boolean> tupleDefault(org.javatuples.Pair<Integer,Boolean> x)



      :param org.javatuples.Pair<Integer,Boolean> x:
   

   .. method:: String uint32ToString(int value)



      :param int value:
   

   .. method:: String uint64ToString(long value)



      :param long value:
   

   .. method:: java.util.List<Integer> uint32SpecialDefaults(int maximum)

      Procedure whose default is the largest uint.

      :param int maximum:
   

   .. method:: java.util.List<Long> uint64SpecialDefaults(long maximum)

      Procedure whose default is the largest ulong.

      :param long maximum:
   



.. type:: public class Bound_

   A class named after the class a class with static methods nests.

   .. method:: static int make(Connection connection)

      A static method, which gives the class its nested class of static methods.

   



.. type:: public class ByteString

   A class named ByteString.



.. type:: public class Circle

   A class derived from :type:`Shape`.

   | Base class: :type:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :type:`Shape`: :meth:`areaCall <Shape.areaCall()>`, :meth:`describe <Shape.describe()>`, :meth:`getName <Shape.getName()>`, :meth:`setName <Shape.setName(String)>`

   .. method:: double area()

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.

   

   .. method:: String describeCall()

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.

   

   .. method:: double getRadius()

   .. method:: void setRadius(double value)

      The radius of the circle.

   

   .. method:: static Circle unit(Connection connection, String name)

      A new circle with a radius of one.

      :param String name: The name of the circle.
   



.. type:: public class ClassBase

   A class named ClassBase.



.. type:: public class Client

   A class named Client.



.. type:: public class ClientService

   A class named after the alias of the service in the generated JavaScript.



.. type:: public class Connection

   A class named Connection.



.. type:: public class DeprecatedClass

   .. warning:: Deprecated. Use :type:`TestClass` instead.

   Deprecated class documentation string.

   .. method:: String deprecatedMethod()

      .. warning:: Deprecated. Use :meth:`TestClass.getValue()` instead.

      Deprecated method documentation string.

   

   .. method:: String inheritedMethod()

      Method with no deprecation of its own documentation string.

   

   .. method:: String getInheritedProperty()

   .. method:: void setInheritedProperty(String value)

      Property with no deprecation of its own documentation string.

   

   .. method:: static String inheritedStaticMethod(Connection connection)

      Static method with no deprecation of its own documentation string.

   



.. type:: public class DocEnum

   A class named DocEnum.



.. type:: public class Encoder

   A class named Encoder.



.. type:: public class Event

   A class named Event.



.. type:: public class Exception

   A class named Exception.



.. type:: public class ExtensionMethods

   A class named after the class that reaches a service in the generated C# code.



.. type:: public class IConnection

   A class named IConnection.



.. type:: public class IEquatable

   A class named IEquatable.



.. type:: public class List

   A class named List.



.. type:: public class NamedTuple

   A class named NamedTuple.



.. type:: public class Names

   A class whose members are named after names in the generated code.

   .. method:: static int bind_(Connection connection)

      A static method named after the method that binds the static methods of a class
      to a connection.

   

   .. method:: int bound()

      A method named after the class that holds the bound static methods of a class.

   

   .. method:: int classOf()

      A method named after a method of a Penlight class.

   

   .. method:: static int create(Connection connection)

      A static method whose C++ call helper is named as the static method declared after it.

   

   .. method:: static int createCall(Connection connection)

      A static method named after the C++ call helper of Create.

   

   .. method:: int float_()

      A method named after a Python builtin.

   

   .. method:: int hashCode_()

      A method named after a method of java.lang.Object.

   

   .. method:: int instanceParameters(int client, int connection, int instance, int returnValue, int returnValueIsNull, int NULL, int krpc, int java, int com, int org, int nameof, int self, int cls, int invoke, int procedureCall)

      A method with parameters named after names in the generated code.

      :param int client:
      :param int connection:
      :param int instance:
      :param int returnValue:
      :param int returnValueIsNull:
      :param int NULL:
      :param int krpc:
      :param int java:
      :param int com:
      :param int org:
      :param int nameof:
      :param int self:
      :param int cls:
      :param int invoke:
      :param int procedureCall:
   

   .. method:: int krpc_()

      A method named after the Python client package.

   

   .. method:: static NamesStruct makeStruct(Connection connection, int bound)

      A structure with the given value in its field named Bound.

      :param int bound: The value.
   

   .. method:: static int parameters(Connection connection, int client, int connection, int instance, int returnValue, int returnValueIsNull, int NULL, int krpc, int java, int com, int org, int nameof, int self, int cls, int invoke, int procedureCall)

      A static method with parameters named after names in the generated code.

      :param int client:
      :param int connection:
      :param int instance:
      :param int returnValue:
      :param int returnValueIsNull:
      :param int NULL:
      :param int krpc:
      :param int java:
      :param int com:
      :param int org:
      :param int nameof:
      :param int self:
      :param int cls:
      :param int invoke:
      :param int procedureCall:
   

   .. method:: int getProperty()

   .. method:: void setProperty(int value)

      A property named after a Python builtin.

   

   .. method:: int setSizeCall()

      A method named after the C++ call helper of the setter of Size.

   

   .. method:: int getSize()

   .. method:: void setSize(int value)

      A property whose C++ helpers are named as the methods declared after it.

   

   .. method:: int sizeCall()

      A method named after the C++ call helper of the getter of Size.

   

   .. method:: String toString_(int value)

      A method named after a method of java.lang.Object.

      :param int value:
   

   .. method:: int total()

      A method whose C++ helpers are named as the methods declared after it.

   

   .. method:: int totalCall()

      A method named after the C++ call helper of Total.

   

   .. method:: int totalCallTemplate()

      A method named after the C++ call template helper of Total.

   

   .. method:: static int uint64T(Connection connection)

      A method named after a C++ integer type.

   

   .. method:: int getValue()

   .. method:: void setValue(int value)

      A property declared after the property named Property.

   

   .. method:: double withDefaults(double x, int y)

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :param double x:
      :param int y:
   



.. type:: public class None

   A class named after a keyword of Python.



.. type:: public class Object

   A class named Object.

   .. method:: String getName()


      The name of the object.

   



.. type:: public class Optional

   A class named Optional.



.. type:: public class Override

   A class named Override.



.. type:: public class RPCException

   A class named RPCException.



.. type:: public class RemoteObject

   A class named RemoteObject.



.. type:: public class Serializable

   A class named Serializable.



.. type:: public class Server

   A class named after the namespace of server forms in the generated JavaScript.



.. type:: public class Service

   A class named after the class a generated module or namespace declares for its service.



.. type:: public class Shape

   A base class, for the inheritance requirements.

   | Derived classes: :type:`Circle`, :type:`Triangle`

   .. method:: double areaCall()

      A method named after the C++ call helper of :meth:`Circle.area()`.

   

   .. method:: String describe()

      A description of the shape.

   

   .. method:: static String kindOf(Connection connection, Shape shape)

      The kind of a shape.

      :param Shape shape: The shape.
   

   .. method:: String getName()

   .. method:: void setName(String value)

      The name of the shape.

   



.. type:: public class Stream

   A class named Stream.



.. type:: public class String

   A class named String.



.. type:: public class TestClass

   Class documentation string.

   .. method:: TestClass echoNullableObject(TestClass value)



      :param TestClass value:
   

   .. method:: String floatToString(float x)



      :param float x:
   

   .. method:: String getValue()

      Method documentation string.

   

   .. method:: int getIntProperty()

   .. method:: void setIntProperty(int value)

      Property documentation string.

   

   .. method:: TestClass getObjectProperty()

   .. method:: void setObjectProperty(TestClass value)

      A property of the object, holding another object.

      :returns: The other object, or ``null``.
   

   .. method:: String objectToString(TestClass other)



      :param TestClass other:
   

   .. method:: String optionalArguments(String x, String y, String z, TestClass obj)



      :param String x:
      :param String y:
      :param String z:
      :param TestClass obj:
   

   .. method:: static String staticMethod(Connection connection, String a, String b)

      Returns static followed by *a* and *b*.

      :param String a: The first string.
      :param String b: The second string.
      :returns: The strings joined.
   

   .. method:: static TestClass staticNullableObject(Connection connection, TestClass value)



      :param TestClass value:
   

   .. method:: static String staticOptionalArguments(Connection connection, String x, String y, String z, TestClass obj)



      :param String x:
      :param String y:
      :param String z:
      :param TestClass obj:
   

   .. method:: void setStringPropertyPrivateGet(String value)



   

   .. method:: String getStringPropertyPrivateSet()




   



.. type:: public class TestServiceConnection

   A class named after the connection type of the generated Python module.



.. type:: public class Triangle

   A second class derived from :type:`Shape`.

   | Base class: :type:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :type:`Shape`: :meth:`areaCall <Shape.areaCall()>`, :meth:`describe <Shape.describe()>`, :meth:`getName <Shape.getName()>`, :meth:`setName <Shape.setName(String)>`



.. type:: public class Tuple

   A class named Tuple.



.. type:: public class TypeSpecs

   A class named TypeSpecs.



.. type:: public class UInt64

   A class named UInt64.



.. type:: public enum DeprecatedEnum

   .. warning:: Deprecated. Use :type:`TestEnum` instead.

   Deprecated enum documentation string.


   .. field:: public DeprecatedEnum VALUE_A

      Deprecated enum ValueA documentation string.


   .. field:: public DeprecatedEnum VALUE_B

      .. warning:: Deprecated. Use :field:`DeprecatedEnum.VALUE_A` instead.

      Deprecated enum ValueB documentation string.



.. type:: public enum NamesEnum

   An enumeration whose values are named after names in the generated code.


   .. field:: public NamesEnum MRO

      A value named after the method of a Python class that Enum reserves.


   .. field:: public NamesEnum TO_STRING

      A value named after a member of a JavaScript object.



.. type:: public enum PartlyDeprecatedEnum

   Partly deprecated enum documentation string.


   .. field:: public PartlyDeprecatedEnum VALUE_A

      Partly deprecated enum ValueA documentation string.


   .. field:: public PartlyDeprecatedEnum VALUE_B

      .. warning:: Deprecated. Use :field:`PartlyDeprecatedEnum.VALUE_A` instead.

      Partly deprecated enum ValueB documentation string.



.. type:: public enum SparseEnum

   Enum with sparse, unordered and negative values.


   .. field:: public SparseEnum VALUE_A




   .. field:: public SparseEnum VALUE_B




   .. field:: public SparseEnum VALUE_C





.. type:: public enum TestEnum

   Enum documentation string.


   .. field:: public TestEnum VALUE_A

      Enum ValueA documentation string.


   .. field:: public TestEnum VALUE_B

      Enum ValueB documentation string.


   .. field:: public TestEnum VALUE_C

      Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
      :math:`\frac{1}{2} \rho v^{2}`.



.. type:: public static final class TestFlags

   Flags documentation string.

   A flags enumeration. :std:ref:`java-client-flags` shows how to combine its values.


   .. field:: public static final TestFlags NONE

      Flags None documentation string.


   .. field:: public static final TestFlags VALUE_A

      Flags ValueA documentation string.


   .. field:: public static final TestFlags VALUE_AB

      Flags ValueAB documentation string.


   .. field:: public static final TestFlags VALUE_B

      Flags ValueB documentation string.


   .. field:: public static final TestFlags VALUE_C

      Flags ValueC documentation string.



.. type:: public class DeprecatedStruct

   .. warning:: Deprecated. Use :type:`TestStruct` instead.

   Deprecated struct documentation string.

   .. constructor:: public DeprecatedStruct(int value, int oldValue)

      Construct a DeprecatedStruct from the values of its fields.


   .. method:: int getValue()

      Deprecated struct Value documentation string.

   .. method:: int getOldValue()

      .. warning:: Deprecated. Use :meth:`DeprecatedStruct.getValue()` instead.

      Deprecated struct OldValue documentation string.


.. type:: public class NamesStruct

   A structure whose fields are named after names in the generated code.

   .. constructor:: public NamesStruct(int other, int result, int java_, int krpc_, int class_, int bound)

      Construct a NamesStruct from the values of its fields.


   .. method:: int getOther()

      A value.

   .. method:: int getResult()

      A value.

   .. method:: int getJava()

      A value.

   .. method:: int getKrpc()

      A value.

   .. method:: int getClass_()

      A value.

   .. method:: int getBound()

      A value named after the class of static methods bound to a connection.


.. type:: public class PartlyDeprecatedStruct

   Partly deprecated struct documentation string.

   .. constructor:: public PartlyDeprecatedStruct(int value, int oldValue)

      Construct a PartlyDeprecatedStruct from the values of its fields.


   .. method:: int getValue()

      Partly deprecated struct Value documentation string.

   .. method:: int getOldValue()

      .. warning:: Deprecated. Use :meth:`PartlyDeprecatedStruct.getValue()` instead.

      Partly deprecated struct OldValue documentation string.


.. type:: public class TestBranch

   A branch, which holds its leaves.

   .. constructor:: public TestBranch(String name, java.util.List<TestLeaf> leaves)

      Construct a TestBranch from the values of its fields.


   .. method:: String getName()



   .. method:: java.util.List<TestLeaf> getLeaves()




.. type:: public class TestFlagsStruct

   Flags struct documentation string.

   .. constructor:: public TestFlagsStruct(TestFlags flagsField)

      Construct a TestFlagsStruct from the values of its fields.


   .. method:: TestFlags getFlagsField()




.. type:: public class TestGrid

   A grid of cells, each of which is a grid.

   .. constructor:: public TestGrid(String name, java.util.List<java.util.List<TestGrid>> cells)

      Construct a TestGrid from the values of its fields.


   .. method:: String getName()



   .. method:: java.util.List<java.util.List<TestGrid>> getCells()




.. type:: public class TestLeaf

   A leaf, which holds a branch.

   .. constructor:: public TestLeaf(int value, TestBranch branch)

      Construct a TestLeaf from the values of its fields.


   .. method:: int getValue()



   .. method:: TestBranch getBranch()




.. type:: public class TestNestedNullableStruct

   Nested nullable struct documentation string.

   .. constructor:: public TestNestedNullableStruct(java.util.List<TestClass> listField, String stringField)

      Construct a TestNestedNullableStruct from the values of its fields.


   .. method:: java.util.List<TestClass> getListField()



   .. method:: String getStringField()




.. type:: public class TestNestedStruct

   Nested struct documentation string.

   .. constructor:: public TestNestedStruct(TestStruct structField, TestClass objectField, String stringField)

      Construct a TestNestedStruct from the values of its fields.


   .. method:: TestStruct getStructField()



   .. method:: TestClass getObjectField()



   .. method:: String getStringField()




.. type:: public class TestNullableStruct

   Nullable struct documentation string.

   .. constructor:: public TestNullableStruct(int intField, Integer nullableIntField, TestEnum nullableEnumField, String nullableStringField, TestClass nullableObjectField)

      Construct a TestNullableStruct from the values of its fields.


   .. method:: int getIntField()



   .. method:: Integer getNullableIntField()



   .. method:: TestEnum getNullableEnumField()



   .. method:: String getNullableStringField()



   .. method:: TestClass getNullableObjectField()




.. type:: public class TestStruct

   Struct documentation string.

   .. constructor:: public TestStruct(int intField, String stringField, TestEnum enumField, java.util.List<Integer> listField)

      Construct a TestStruct from the values of its fields.


   .. method:: int getIntField()

      Struct IntField documentation string.

   .. method:: String getStringField()



   .. method:: TestEnum getEnumField()



   .. method:: java.util.List<Integer> getListField()




.. type:: public class TestTree

   A node of a tree, which holds its children.

   .. constructor:: public TestTree(int value, java.util.List<TestTree> children)

      Construct a TestTree from the values of its fields.


   .. method:: int getValue()



   .. method:: java.util.List<TestTree> getChildren()




.. type:: public class CustomException



   A subclass of :type:`krpc.client.ServerException`.



.. type:: public class DeprecatedException

   .. warning:: Deprecated. Use :type:`CustomException` instead.

   Deprecated exception documentation string.

   A subclass of :type:`krpc.client.ServerException`.



.. type:: public class RuntimeError

   An exception named RuntimeError.

   A subclass of :type:`krpc.client.ServerException`.
