.. default-domain:: js
.. highlight:: js

.. module:: TestService
   :no-index:


.. module:: TestService

Service documentation string.


.. function:: getAccessorGameScenesProperty()
              setAccessorGameScenesProperty(value)

   A property whose getter is available in fewer game scenes than its setter.

   :Property: Can be read or written
   :rtype: ``number``
   :Game Scenes: getter: Flight; setter: All





.. function:: addMultipleValues(x, y, z)



   :param x:
   :type x: ``number``
   :param y:
   :type y: ``number``
   :param z:
   :type z: ``number`` or ``bigint``
   :rtype: ``string``
   




.. function:: addToObjectDictionary(d, key)



   :param d:
   :type d: ``Map`` from ``string`` to :class:`TestService.TestClass`
   :param key:
   :type key: ``string``
   :rtype: ``Map`` from ``string`` to :class:`TestService.TestClass`
   




.. function:: addToObjectList(l, value)



   :param l:
   :type l: ``Array`` of :class:`TestService.TestClass`
   :param value:
   :type value: ``string``
   :rtype: ``Array`` of :class:`TestService.TestClass`
   




.. function:: addToObjectSet(h, value)



   :param h:
   :type h: ``Set`` of :class:`TestService.TestClass`
   :param value:
   :type value: ``string``
   :rtype: ``Set`` of :class:`TestService.TestClass`
   




.. function:: blockingProcedure(n[, sum])



   :param n:
   :type n: ``number``
   :param sum: Defaults to ``0``.
   :type sum: ``number``
   :rtype: ``number``
   
   :Multi-Tick: May take more than one game update to complete.




.. function:: boolToString(value)



   :param value:
   :type value: ``boolean``
   :rtype: ``string``
   




.. function:: bytesDefault([x])



   :param x: Defaults to ``new Uint8Array([202, 254])``.
   :type x: ``Uint8Array``
   :rtype: ``Uint8Array``
   




.. function:: bytesToHexString(value)



   :param value:
   :type value: ``Uint8Array``
   :rtype: ``string``
   




.. function:: count()

   A procedure whose C++ helpers are named as the procedures declared after it.

   :rtype: ``number``
   




.. function:: countCall()

   A procedure named after the C++ call helper of Count.

   :rtype: ``number``
   




.. function:: countCallTemplate()

   A procedure named after the C++ call template helper of Count.

   :rtype: ``number``
   




.. function:: counter([id[, divisor]])



   :param id: Defaults to ``""``.
   :type id: ``string``
   :param divisor: Defaults to ``1``.
   :type divisor: ``number``
   :rtype: ``number``
   




.. function:: counterStruct([id])

   Returns a struct whose IntField counts the number of times it has been called,
   so that a stream on it changes on every update.

   :param id: Defaults to ``""``.
   :type id: ``string``
   :rtype: :class:`TestService.TestStruct`
   




.. function:: createCircle(name, radius)

   A new circle.

   :param name:
   :type name: ``string``
   :param radius:
   :type radius: ``number``
   :rtype: :class:`TestService.Circle`
   




.. function:: createDeprecatedClass()

   .. warning:: Deprecated. Use :func:`TestService.createTestObject` instead.

   Create an instance of a deprecated class documentation string.

   :rtype: :class:`TestService.DeprecatedClass`
   




.. function:: createObject(name)

   A new object of the class named Object.

   :param name: The name of the object.
   :type name: ``string``
   :returns: The object.
   :rtype: :class:`TestService.Object`
   




.. function:: createTestObject(value)



   :param value:
   :type value: ``string``
   :rtype: :class:`TestService.TestClass`
   




.. function:: createTriangle(name)

   A new triangle.

   :param name:
   :type name: ``string``
   :rtype: :class:`TestService.Triangle`
   




.. function:: getDeprecatedAccessorsProperty()
              setDeprecatedAccessorsProperty(value)

   .. warning:: Deprecated (getter). Use :func:`TestService.getStringProperty` instead.

   .. warning:: Deprecated (setter). Set :func:`TestService.getStringProperty` instead.

   A deprecated property whose setter gives its own reason.

   :Property: Can be read or written
   :rtype: ``number``
   




.. function:: deprecatedProcedure(value)

   .. warning:: Deprecated. Use :func:`TestService.floatToString` instead.

   Deprecated procedure documentation string.

   :param value:
   :type value: ``number``
   :rtype: ``string``
   




.. function:: deprecatedProcedureNoMessage(value)

   .. warning:: Deprecated.

   Deprecated procedure with no reason documentation string.

   :param value:
   :type value: ``number``
   :rtype: ``string``
   




.. function:: getDeprecatedProperty()
              setDeprecatedProperty(value)

   .. warning:: Deprecated. Use :func:`TestService.getStringProperty` instead.

   Deprecated property documentation string.

   :Property: Can be read or written
   :rtype: ``string``
   




.. function:: getDeprecatedSetterProperty()
              setDeprecatedSetterProperty(value)

   .. warning:: Deprecated (setter). Use :func:`TestService.getStringProperty` instead.

   A property whose setter alone is deprecated.

   :Property: Can be read or written
   :rtype: ``number``
   




.. function:: deprecatedStructProcedure()

   .. warning:: Deprecated. Use :class:`TestService.TestStruct` instead.

   Procedure returning a deprecated struct documentation string.

   :rtype: :class:`TestService.DeprecatedStruct`
   




.. function:: describeShape(shape)

   The description of a shape.

   :param shape:
   :type shape: :class:`TestService.Shape`
   :rtype: ``string``
   




.. function:: dictionaryDefault([x])



   :param x: Defaults to ``new Map([[1, false], [2, true]])``.
   :type x: ``Map`` from ``number`` to ``boolean``
   :rtype: ``Map`` from ``number`` to ``boolean``
   




.. function:: doubleSpecialDefaults([nan[, infinity[, negativeInfinity[, maximum[, lowest]]]]])

   Procedure whose defaults are the special values of double.

   :param nan: Defaults to ``NaN``.
   :type nan: ``number``
   :param infinity: Defaults to ``Infinity``.
   :type infinity: ``number``
   :param negativeInfinity: Defaults to ``-Infinity``.
   :type negativeInfinity: ``number``
   :param maximum: Defaults to ``Number.MAX_VALUE``.
   :type maximum: ``number``
   :param lowest: Defaults to ``-Number.MAX_VALUE``.
   :type lowest: ``number``
   :rtype: ``Array`` of ``number``
   




.. function:: doubleToString(value)



   :param value:
   :type value: ``number``
   :rtype: ``string``
   




.. function:: dumpExpressionTree(expression)

   The expression tree of a function, as text.

   :param expression:
   :type expression: :class:`KRPC.Expression`
   :rtype: ``string``
   




.. function:: echoBranch(value)



   :param value:
   :type value: :class:`TestService.TestBranch`
   :rtype: :class:`TestService.TestBranch`
   




.. function:: echoDictionaryOfNullableObjects(d)



   :param d:
   :type d: ``Map`` from ``string`` to :class:`TestService.TestClass` or ``null``
   :rtype: ``Map`` from ``string`` to :class:`TestService.TestClass` or ``null``
   




.. function:: echoGrid(value)



   :param value:
   :type value: :class:`TestService.TestGrid`
   :rtype: :class:`TestService.TestGrid`
   




.. function:: echoListOfNullableInts(l)



   :param l:
   :type l: ``Array`` of ``number`` or ``null``
   :rtype: ``Array`` of ``number`` or ``null``
   




.. function:: echoListOfNullableObjects(l)



   :param l:
   :type l: ``Array`` of :class:`TestService.TestClass` or ``null``
   :rtype: ``Array`` of :class:`TestService.TestClass` or ``null``
   




.. function:: echoNestedListOfNullableObjects(l)



   :param l:
   :type l: ``Array`` of ``Array`` of :class:`TestService.TestClass` or ``null``
   :rtype: ``Array`` of ``Array`` of :class:`TestService.TestClass` or ``null``
   




.. function:: echoNestedNullableStruct(value)



   :param value:
   :type value: :class:`TestService.TestNestedNullableStruct`
   :rtype: :class:`TestService.TestNestedNullableStruct`
   




.. function:: echoNullableBool(value)



   :param value:
   :type value: ``boolean`` or ``null``
   :rtype: ``boolean`` or ``null``
   




.. function:: echoNullableBytes(value)



   :param value:
   :type value: ``Uint8Array`` or ``null``
   :rtype: ``Uint8Array`` or ``null``
   




.. function:: echoNullableDictionary(d)



   :param d:
   :type d: ``Map`` from ``string`` to ``number`` or ``null``
   :rtype: ``Map`` from ``string`` to ``number`` or ``null``
   




.. function:: echoNullableDouble(value)



   :param value:
   :type value: ``number`` or ``null``
   :rtype: ``number`` or ``null``
   




.. function:: echoNullableEnum(x)



   :param x:
   :type x: :class:`TestService.TestEnum` or ``null``
   :rtype: :class:`TestService.TestEnum` or ``null``
   




.. function:: echoNullableFlags(x)



   :param x:
   :type x: :class:`TestService.TestFlags` or ``null``
   :rtype: :class:`TestService.TestFlags` or ``null``
   




.. function:: echoNullableFloat(value)



   :param value:
   :type value: ``number`` or ``null``
   :rtype: ``number`` or ``null``
   




.. function:: echoNullableInt(value)

   Returns the given value.

   :param value: The value, or ``null``.
   :type value: ``number`` or ``null``
   :returns: The value.
   :rtype: ``number`` or ``null``
   




.. function:: echoNullableList(l)



   :param l:
   :type l: ``Array`` of ``number`` or ``null``
   :rtype: ``Array`` of ``number`` or ``null``
   




.. function:: echoNullableLong(value)



   :param value:
   :type value: ``number`` or ``bigint`` or ``null``
   :rtype: ``bigint`` or ``null``
   




.. function:: echoNullableSet(h)



   :param h:
   :type h: ``Set`` of ``number`` or ``null``
   :rtype: ``Set`` of ``number`` or ``null``
   




.. function:: echoNullableString(value)



   :param value:
   :type value: ``string`` or ``null``
   :rtype: ``string`` or ``null``
   




.. function:: echoNullableTuple(t)



   :param t:
   :type t: ``[number, number | bigint]`` or ``null``
   :rtype: ``[number, bigint]`` or ``null``
   




.. function:: echoNullableUInt(value)



   :param value:
   :type value: ``number`` or ``null``
   :rtype: ``number`` or ``null``
   




.. function:: echoNullableULong(value)



   :param value:
   :type value: ``number`` or ``bigint`` or ``null``
   :rtype: ``bigint`` or ``null``
   




.. function:: echoShape(shape)

   Returns the shape it is given, as a shape.

   :param shape:
   :type shape: :class:`TestService.Shape`
   :rtype: :class:`TestService.Shape`
   




.. function:: echoShapes(shapes)

   Returns the shapes it is given, as shapes.

   :param shapes:
   :type shapes: ``Array`` of :class:`TestService.Shape`
   :rtype: ``Array`` of :class:`TestService.Shape`
   




.. function:: echoStringSet(h)



   :param h:
   :type h: ``Set`` of ``string``
   :rtype: ``Set`` of ``string``
   




.. function:: echoTestObject(value)



   :param value:
   :type value: :class:`TestService.TestClass` or ``null``
   :rtype: :class:`TestService.TestClass` or ``null``
   




.. function:: echoTree(value)



   :param value:
   :type value: :class:`TestService.TestTree`
   :rtype: :class:`TestService.TestTree`
   




.. function:: echoTupleWithANullableObject(t)



   :param t:
   :type t: ``[number, TestService.TestClass | null]``
   :rtype: ``[number, TestService.TestClass | null]``
   




.. function:: emptyListDefault([x])



   :param x: Defaults to ``[]``.
   :type x: ``Array`` of ``string``
   :rtype: ``Array`` of ``string``
   




.. function:: enumDefault([x])



   :param x: Defaults to ``TestService.TestEnum.valueC``.
   :type x: :class:`TestService.TestEnum`
   :rtype: :class:`TestService.TestEnum`
   




.. function:: enumEcho(x)



   :param x:
   :type x: :class:`TestService.TestEnum`
   :rtype: :class:`TestService.TestEnum`
   




.. function:: enumListDefault([x])



   :param x: Defaults to ``[TestService.TestEnum.valueB, TestService.TestEnum.valueC]``.
   :type x: ``Array`` of :class:`TestService.TestEnum`
   :rtype: ``Array`` of :class:`TestService.TestEnum`
   




.. function:: enumToString(x)



   :param x:
   :type x: :class:`TestService.TestEnum`
   :rtype: ``string``
   




.. function:: flagsDefault([x])



   :param x: Defaults to ``TestService.TestFlags.valueA.union(TestService.TestFlags.valueC)``.
   :type x: :class:`TestService.TestFlags`
   :rtype: :class:`TestService.TestFlags`
   




.. function:: flagsEcho(x)



   :param x:
   :type x: :class:`TestService.TestFlags`
   :rtype: :class:`TestService.TestFlags`
   




.. function:: flagsListEcho(x)



   :param x:
   :type x: ``Array`` of :class:`TestService.TestFlags`
   :rtype: ``Array`` of :class:`TestService.TestFlags`
   




.. function:: flagsStructEcho(x)



   :param x:
   :type x: :class:`TestService.TestFlagsStruct`
   :rtype: :class:`TestService.TestFlagsStruct`
   




.. function:: flagsToInt(x)



   :param x:
   :type x: :class:`TestService.TestFlags`
   :rtype: ``number``
   




.. function:: floatSpecialDefaults([nan[, infinity[, negativeInfinity[, maximum[, lowest[, fraction[, whole]]]]]]])

   Procedure whose defaults are the special values of float, plus a finite fraction
   that no float can hold exactly and a whole number.

   :param nan: Defaults to ``NaN``.
   :type nan: ``number``
   :param infinity: Defaults to ``Infinity``.
   :type infinity: ``number``
   :param negativeInfinity: Defaults to ``-Infinity``.
   :type negativeInfinity: ``number``
   :param maximum: Defaults to ``3.4028235e+38``.
   :type maximum: ``number``
   :param lowest: Defaults to ``-3.4028235e+38``.
   :type lowest: ``number``
   :param fraction: Defaults to ``0.1``.
   :type fraction: ``number``
   :param whole: Defaults to ``10.0``.
   :type whole: ``number``
   :rtype: ``Array`` of ``number``
   




.. function:: floatToString(value)

   Procedure documentation string.

   :param value:
   :type value: ``number``
   :rtype: ``string``
   




.. function:: hexStringToBytes(value)



   :param value:
   :type value: ``string``
   :rtype: ``Uint8Array``
   




.. function:: incrementDictionary(d)



   :param d:
   :type d: ``Map`` from ``string`` to ``number``
   :rtype: ``Map`` from ``string`` to ``number``
   




.. function:: incrementList(l)



   :param l:
   :type l: ``Array`` of ``number``
   :rtype: ``Array`` of ``number``
   




.. function:: incrementListOfStructs(l)



   :param l:
   :type l: ``Array`` of :class:`TestService.TestStruct`
   :rtype: ``Array`` of :class:`TestService.TestStruct`
   




.. function:: incrementNestedCollection(d)



   :param d:
   :type d: ``Map`` from ``string`` to ``Array`` of ``number``
   :rtype: ``Map`` from ``string`` to ``Array`` of ``number``
   




.. function:: incrementSet(h)



   :param h:
   :type h: ``Set`` of ``number``
   :rtype: ``Set`` of ``number``
   




.. function:: incrementTuple(t)



   :param t:
   :type t: ``[number, number | bigint]``
   :rtype: ``[number, bigint]``
   




.. function:: int32SpecialDefaults([maximum[, minimum]])

   Procedure whose defaults are the extremes of int.

   :param maximum: Defaults to ``2147483647``.
   :type maximum: ``number``
   :param minimum: Defaults to ``-2147483648``.
   :type minimum: ``number``
   :rtype: ``Array`` of ``number``
   




.. function:: int32ToString(value)



   :param value:
   :type value: ``number``
   :rtype: ``string``
   




.. function:: int64SpecialDefaults([maximum[, minimum]])

   Procedure whose defaults are the extremes of long.

   :param maximum: Defaults to ``9223372036854775807n``.
   :type maximum: ``number`` or ``bigint``
   :param minimum: Defaults to ``-9223372036854775808n``.
   :type minimum: ``number`` or ``bigint``
   :rtype: ``Array`` of ``bigint``
   




.. function:: int64ToString(value)



   :param value:
   :type value: ``number`` or ``bigint``
   :rtype: ``string``
   




.. function:: intToFlags(x)



   :param x:
   :type x: ``number``
   :rtype: :class:`TestService.TestFlags`
   




.. function:: intToSparseEnum(x)



   :param x:
   :type x: ``number``
   :rtype: :class:`TestService.SparseEnum`
   




.. function:: joinWithAtSign(firstValue, from)

   Returns *firstValue* and *from* joined by an at
   sign, e.g. ``name@host``. The parameter names are:

   * a name in camel case, and
   * a name that is a keyword in some languages.

   :param firstValue: The string before the at sign.
   :type firstValue: ``string``
   :param from: The string after the at sign.
   :type from: ``string``
   :returns: The strings joined.
   :rtype: ``string``
   




.. function:: getLevel()
              setLevel(value)

   A property whose C++ helpers are named as the procedures declared after it.

   :Property: Can be read or written
   :rtype: ``number``
   




.. function:: levelCall()

   A procedure named after the C++ call helper of the getter of Level.

   :rtype: ``number``
   




.. function:: listDefault([x])



   :param x: Defaults to ``[1, 2, 3]``.
   :type x: ``Array`` of ``number``
   :rtype: ``Array`` of ``number``
   




.. function:: nestedStructEcho(x)



   :param x:
   :type x: :class:`TestService.TestNestedStruct`
   :rtype: :class:`TestService.TestNestedStruct`
   




.. function:: notNullableObject(value)



   :param value:
   :type value: :class:`TestService.TestClass`
   :rtype: :class:`TestService.TestClass`
   




.. function:: getNotStreamableGetterProperty()
              setNotStreamableGetterProperty(value)

   A property whose getter alone a stream cannot call.

   :Property: Can be read or written
   :rtype: ``number``
   
   :Streamable: Not when getting it




.. function:: notStreamableProcedure()

   A procedure that a stream cannot call.

   :rtype: ``number``
   
   :Streamable: No




.. function:: nullDefault([obj])



   :param obj:
   :type obj: :class:`TestService.TestClass` or ``null``
   :rtype: ``string``
   




.. function:: getNullableObject()
              setNullableObject(value)



   :Property: Can be read or written
   :rtype: :class:`TestService.TestClass` or ``null``
   




.. function:: nullableStructEcho(x)



   :param x:
   :type x: :class:`TestService.TestNullableStruct`
   :rtype: :class:`TestService.TestNullableStruct`
   




.. function:: getObjectProperty()
              setObjectProperty(value)

   A property holding an object.

   :Property: Can be read or written
   :returns: The object, or ``null``.
   :rtype: :class:`TestService.TestClass` or ``null``
   




.. function:: onTimer(milliseconds[, repeats])



   :param milliseconds:
   :type milliseconds: ``number``
   :param repeats: Defaults to ``1``.
   :type repeats: ``number``
   :rtype: :class:`~@krpc-org/krpc.Event`
   
   :Streamable: No




.. function:: optionalArguments(x[, y[, z[, obj]]])



   :param x:
   :type x: ``string``
   :param y: Defaults to ``"foo"``.
   :type y: ``string``
   :param z: Defaults to ``"bar"``.
   :type z: ``string``
   :param obj:
   :type obj: :class:`TestService.TestClass` or ``null``
   :rtype: ``string``
   




.. function:: partlyDeprecatedStructProcedure()

   Procedure returning a partly deprecated struct documentation string.

   :rtype: :class:`TestService.PartlyDeprecatedStruct`
   




.. function:: removeEventAfter(milliseconds)



   :param milliseconds:
   :type milliseconds: ``number``
   :rtype: :class:`~@krpc-org/krpc.Event`
   
   :Streamable: No




.. function:: removeTestObject(value)



   :param value:
   :type value: :class:`TestService.TestClass`
   




.. function:: resetCustomExceptionLater()



   




.. function:: resetInvalidOperationExceptionLater()



   




.. function:: returnNullWhenNotAllowed()



   :rtype: :class:`TestService.TestClass`
   




.. function:: scalarDefault([x])



   :param x: Defaults to ``42``.
   :type x: ``number``
   :rtype: ``number``
   




.. function:: service()

   A procedure named Service, as the C# client names the class of a service.

   :rtype: ``number``
   




.. function:: setDefault([x])



   :param x: Defaults to ``new Set([1, 2, 3])``.
   :type x: ``Set`` of ``number``
   :rtype: ``Set`` of ``number``
   




.. function:: setLevelCall()

   A procedure named after the C++ call helper of the setter of Level.

   :rtype: ``number``
   




.. function:: getSetterOperationProperty()
              setSetterOperationProperty(value)

   A property whose setter is an operation.

   :Property: Can be read or written
   :rtype: ``number``
   
   :Multi-Tick: Setting it may take more than one game update to complete.




.. function:: someGameScenesProcedure()

   A procedure available in some game scenes.

   :Game Scenes: Space Center, Flight





.. function:: sparseEnumToInt(x)



   :param x:
   :type x: :class:`TestService.SparseEnum`
   :rtype: ``number``
   




.. function:: stringDefault([x])



   :param x: Defaults to ``"foo"``.
   :type x: ``string``
   :rtype: ``string``
   




.. function:: getStringProperty()
              setStringProperty(value)

   Property documentation string.

   :Property: Can be read or written
   :rtype: ``string``
   




.. function:: setStringPropertyPrivateGet(value)



   :Property: Write-only, cannot be read
   :rtype: ``string``
   




.. function:: getStringPropertyPrivateSet()



   :Property: Read-only, cannot be set
   :rtype: ``string``
   




.. function:: stringToBool(value)



   :param value:
   :type value: ``string``
   :rtype: ``boolean``
   




.. function:: stringToDouble(value)



   :param value:
   :type value: ``string``
   :rtype: ``number``
   




.. function:: stringToEnum(value)



   :param value:
   :type value: ``string``
   :rtype: :class:`TestService.TestEnum`
   




.. function:: stringToFloat(value)



   :param value:
   :type value: ``string``
   :rtype: ``number``
   




.. function:: stringToInt32(value)



   :param value:
   :type value: ``string``
   :rtype: ``number``
   




.. function:: stringToInt64(value)



   :param value:
   :type value: ``string``
   :rtype: ``bigint``
   




.. function:: stringToUInt32(value)



   :param value:
   :type value: ``string``
   :rtype: ``number``
   




.. function:: stringToUInt64(value)



   :param value:
   :type value: ``string``
   :rtype: ``bigint``
   




.. function:: structDefault([x])



   :param x: Defaults to ``new TestService.TestStruct({ intField: 42, stringField: "alpha", enumField: TestService.TestEnum.valueB, listField: [1, 2, 3] })``.
   :type x: :class:`TestService.TestStruct`
   :rtype: :class:`TestService.TestStruct`
   




.. function:: structEcho(x)



   :param x:
   :type x: :class:`TestService.TestStruct`
   :rtype: :class:`TestService.TestStruct`
   




.. function:: structEchoNullable(x)



   :param x:
   :type x: :class:`TestService.TestStruct` or ``null``
   :rtype: :class:`TestService.TestStruct` or ``null``
   




.. function:: swapObjectTuple(t)



   :param t:
   :type t: ``[TestService.TestClass, TestService.TestClass]``
   :rtype: ``[TestService.TestClass, TestService.TestClass]``
   




.. function:: throwArgumentException()



   :rtype: ``number``
   




.. function:: throwArgumentNullException(foo)



   :param foo:
   :type foo: ``string``
   :rtype: ``number``
   




.. function:: throwArgumentOutOfRangeException(foo)



   :param foo:
   :type foo: ``number``
   :rtype: ``number``
   




.. function:: throwCustomException()

   Throws a :class:`TestService.CustomException`.

   :rtype: ``number``
   

   .. note::

      Links to each kind of member: :mod:`TestService`, :class:`TestService.TestClass`,
      :class:`TestService.TestEnum`, :class:`TestService.TestStruct`, :class:`KRPC.InvalidOperationException`,
      :func:`TestService.floatToString`, :func:`TestService.getStringProperty`,
      :func:`TestService.setStringPropertyPrivateGet`, :meth:`TestService.TestClass.floatToString`,
      :meth:`TestService.TestClass.staticMethod`, :meth:`TestService.TestClass.getIntProperty`,
      :meth:`TestService.TestClass.setStringPropertyPrivateGet`, :attr:`TestService.TestEnum.valueA` and
      :attr:`TestService.TestStruct.intField`.




.. function:: throwCustomExceptionAfterYielding(yields)

   Throws a :class:`TestService.CustomException` after waiting the given number of updates.

   :param yields:
   :type yields: ``number``
   :rtype: ``number``
   
   :Multi-Tick: May take more than one game update to complete.




.. function:: throwCustomExceptionLater()



   :rtype: ``number``
   




.. function:: throwInvalidOperationException()



   :rtype: ``number``
   




.. function:: throwInvalidOperationExceptionLater()



   :rtype: ``number``
   




.. function:: throwMappedException(name)

   Throws the system exception of the given name, which the server maps to the KRPC
   exception of that name.

   :param name:
   :type name: ``string``
   :rtype: ``number``
   




.. function:: tupleDefault([x])



   :param x: Defaults to ``[1, false]``.
   :type x: ``[number, boolean]``
   :rtype: ``[number, boolean]``
   




.. function:: uint32ToString(value)



   :param value:
   :type value: ``number``
   :rtype: ``string``
   




.. function:: uint64ToString(value)



   :param value:
   :type value: ``number`` or ``bigint``
   :rtype: ``string``
   




.. function:: uint32SpecialDefaults([maximum])

   Procedure whose default is the largest uint.

   :param maximum: Defaults to ``4294967295``.
   :type maximum: ``number``
   :rtype: ``Array`` of ``number``
   




.. function:: uint64SpecialDefaults([maximum])

   Procedure whose default is the largest ulong.

   :param maximum: Defaults to ``18446744073709551615n``.
   :type maximum: ``number`` or ``bigint``
   :rtype: ``Array`` of ``bigint``
   





.. class:: Bound

   A class named after the class a class with static methods nests.

   .. function:: make()

      A static method, which gives the class its nested class of static methods.

      :rtype: ``number``
   



.. class:: ByteString

   A class named ByteString.



.. class:: Circle

   A class derived from :class:`TestService.Shape`.

   | Base class: :class:`TestService.Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`TestService.Shape`: :meth:`areaCall <TestService.Shape.areaCall>`, :meth:`describe <TestService.Shape.describe>`, :meth:`getName <TestService.Shape.getName>`, :meth:`setName <TestService.Shape.setName>`

   .. method:: area()

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.

      :rtype: ``number``
   

   .. method:: describeCall()

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.

      :rtype: ``string``
   

   .. method:: getRadius()
               setRadius(value)

      The radius of the circle.

      :Property: Can be read or written
      :rtype: ``number``
   

   .. function:: unit(name)

      A new circle with a radius of one.

      :param name: The name of the circle.
      :type name: ``string``
      :rtype: :class:`TestService.Circle`
   



.. class:: ClassBase

   A class named ClassBase.



.. class:: Client

   A class named Client.



.. class:: ClientService_

   A class named after the alias of the service in the generated JavaScript.



.. class:: Connection

   A class named Connection.



.. class:: DeprecatedClass

   .. warning:: Deprecated. Use :class:`TestService.TestClass` instead.

   Deprecated class documentation string.

   .. method:: deprecatedMethod()

      .. warning:: Deprecated. Use :meth:`TestService.TestClass.getValue` instead.

      Deprecated method documentation string.

      :rtype: ``string``
   

   .. method:: inheritedMethod()

      Method with no deprecation of its own documentation string.

      :rtype: ``string``
   

   .. method:: getInheritedProperty()
               setInheritedProperty(value)

      Property with no deprecation of its own documentation string.

      :Property: Can be read or written
      :rtype: ``string``
   

   .. function:: inheritedStaticMethod()

      Static method with no deprecation of its own documentation string.

      :rtype: ``string``
   



.. class:: DocEnum

   A class named DocEnum.



.. class:: Encoder

   A class named Encoder.



.. class:: Event

   A class named Event.



.. class:: Exception

   A class named Exception.



.. class:: ExtensionMethods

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

   .. function:: bind()

      A static method named after the method that binds the static methods of a class
      to a connection.

      :rtype: ``number``
   

   .. method:: bound()

      A method named after the class that holds the bound static methods of a class.

      :rtype: ``number``
   

   .. method:: classOf()

      A method named after a method of a Penlight class.

      :rtype: ``number``
   

   .. function:: create()

      A static method whose C++ call helper is named as the static method declared after it.

      :rtype: ``number``
   

   .. function:: createCall()

      A static method named after the C++ call helper of Create.

      :rtype: ``number``
   

   .. method:: float()

      A method named after a Python builtin.

      :rtype: ``number``
   

   .. method:: hashCode()

      A method named after a method of java.lang.Object.

      :rtype: ``number``
   

   .. method:: instanceParameters(client, connection, instance, returnValue, returnValueIsNull, null, krpc, java, com, org, nameof, self, cls, invoke, procedureCall)

      A method with parameters named after names in the generated code.

      :param client:
      :type client: ``number``
      :param connection:
      :type connection: ``number``
      :param instance:
      :type instance: ``number``
      :param returnValue:
      :type returnValue: ``number``
      :param returnValueIsNull:
      :type returnValueIsNull: ``number``
      :param null:
      :type null: ``number``
      :param krpc:
      :type krpc: ``number``
      :param java:
      :type java: ``number``
      :param com:
      :type com: ``number``
      :param org:
      :type org: ``number``
      :param nameof:
      :type nameof: ``number``
      :param self:
      :type self: ``number``
      :param cls:
      :type cls: ``number``
      :param invoke:
      :type invoke: ``number``
      :param procedureCall:
      :type procedureCall: ``number``
      :rtype: ``number``
   

   .. method:: krpc()

      A method named after the Python client package.

      :rtype: ``number``
   

   .. function:: makeStruct(bound)

      A structure with the given value in its field named Bound.

      :param bound: The value.
      :type bound: ``number``
      :rtype: :class:`TestService.NamesStruct`
   

   .. function:: parameters(client, connection, instance, returnValue, returnValueIsNull, null, krpc, java, com, org, nameof, self, cls, invoke, procedureCall)

      A static method with parameters named after names in the generated code.

      :param client:
      :type client: ``number``
      :param connection:
      :type connection: ``number``
      :param instance:
      :type instance: ``number``
      :param returnValue:
      :type returnValue: ``number``
      :param returnValueIsNull:
      :type returnValueIsNull: ``number``
      :param null:
      :type null: ``number``
      :param krpc:
      :type krpc: ``number``
      :param java:
      :type java: ``number``
      :param com:
      :type com: ``number``
      :param org:
      :type org: ``number``
      :param nameof:
      :type nameof: ``number``
      :param self:
      :type self: ``number``
      :param cls:
      :type cls: ``number``
      :param invoke:
      :type invoke: ``number``
      :param procedureCall:
      :type procedureCall: ``number``
      :rtype: ``number``
   

   .. method:: getProperty()
               setProperty(value)

      A property named after a Python builtin.

      :Property: Can be read or written
      :rtype: ``number``
   

   .. method:: setSizeCall()

      A method named after the C++ call helper of the setter of Size.

      :rtype: ``number``
   

   .. method:: getSize()
               setSize(value)

      A property whose C++ helpers are named as the methods declared after it.

      :Property: Can be read or written
      :rtype: ``number``
   

   .. method:: sizeCall()

      A method named after the C++ call helper of the getter of Size.

      :rtype: ``number``
   

   .. method:: toString_(value)

      A method named after a method of java.lang.Object.

      :param value:
      :type value: ``number``
      :rtype: ``string``
   

   .. method:: total()

      A method whose C++ helpers are named as the methods declared after it.

      :rtype: ``number``
   

   .. method:: totalCall()

      A method named after the C++ call helper of Total.

      :rtype: ``number``
   

   .. method:: totalCallTemplate()

      A method named after the C++ call template helper of Total.

      :rtype: ``number``
   

   .. function:: uint64T()

      A method named after a C++ integer type.

      :rtype: ``number``
   

   .. method:: getValue()
               setValue(value)

      A property declared after the property named Property.

      :Property: Can be read or written
      :rtype: ``number``
   

   .. method:: withDefaults([x[, y]])

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :param x: Defaults to ``NaN``.
      :type x: ``number``
      :param y: Defaults to ``2147483647``.
      :type y: ``number``
      :rtype: ``number``
   



.. class:: None

   A class named after a keyword of Python.



.. class:: Object

   A class named Object.

   .. method:: getName()

      The name of the object.

      :Property: Read-only, cannot be set
      :rtype: ``string``
   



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



.. class:: Server_

   A class named after the namespace of server forms in the generated JavaScript.



.. class:: Service_

   A class named after the class a generated module or namespace declares for its service.



.. class:: Shape

   A base class, for the inheritance requirements.

   | Derived classes: :class:`TestService.Circle`, :class:`TestService.Triangle`

   .. method:: areaCall()

      A method named after the C++ call helper of :meth:`TestService.Circle.area`.

      :rtype: ``number``
   

   .. method:: describe()

      A description of the shape.

      :rtype: ``string``
   

   .. function:: kindOf(shape)

      The kind of a shape.

      :param shape: The shape.
      :type shape: :class:`TestService.Shape`
      :rtype: ``string``
   

   .. method:: getName()
               setName(value)

      The name of the shape.

      :Property: Can be read or written
      :rtype: ``string``
   



.. class:: Stream

   A class named Stream.



.. class:: String

   A class named String.



.. class:: TestClass

   Class documentation string.

   .. method:: echoNullableObject(value)



      :param value:
      :type value: :class:`TestService.TestClass` or ``null``
      :rtype: :class:`TestService.TestClass` or ``null``
   

   .. method:: floatToString(x)



      :param x:
      :type x: ``number``
      :rtype: ``string``
   

   .. method:: getValue()

      Method documentation string.

      :rtype: ``string``
   

   .. method:: getIntProperty()
               setIntProperty(value)

      Property documentation string.

      :Property: Can be read or written
      :rtype: ``number``
   

   .. method:: getObjectProperty()
               setObjectProperty(value)

      A property of the object, holding another object.

      :Property: Can be read or written
      :returns: The other object, or ``null``.
      :rtype: :class:`TestService.TestClass` or ``null``
   

   .. method:: objectToString(other)



      :param other:
      :type other: :class:`TestService.TestClass` or ``null``
      :rtype: ``string``
   

   .. method:: optionalArguments(x[, y[, z[, obj]]])



      :param x:
      :type x: ``string``
      :param y: Defaults to ``"foo"``.
      :type y: ``string``
      :param z: Defaults to ``"bar"``.
      :type z: ``string``
      :param obj:
      :type obj: :class:`TestService.TestClass` or ``null``
      :rtype: ``string``
   

   .. function:: staticMethod([a[, b]])

      Returns static followed by *a* and *b*.

      :param a: The first string. Defaults to ``""``.
      :type a: ``string``
      :param b: The second string. Defaults to ``""``.
      :type b: ``string``
      :returns: The strings joined.
      :rtype: ``string``
   

   .. function:: staticNullableObject(value)



      :param value:
      :type value: :class:`TestService.TestClass` or ``null``
      :rtype: :class:`TestService.TestClass` or ``null``
   

   .. function:: staticOptionalArguments(x[, y[, z[, obj]]])



      :param x:
      :type x: ``string``
      :param y: Defaults to ``"foo"``.
      :type y: ``string``
      :param z: Defaults to ``"bar"``.
      :type z: ``string``
      :param obj:
      :type obj: :class:`TestService.TestClass` or ``null``
      :rtype: ``string``
   

   .. method:: setStringPropertyPrivateGet(value)



      :Property: Write-only, cannot be read
      :rtype: ``string``
   

   .. method:: getStringPropertyPrivateSet()



      :Property: Read-only, cannot be set
      :rtype: ``string``
   



.. class:: TestServiceConnection

   A class named after the connection type of the generated Python module.



.. class:: Triangle

   A second class derived from :class:`TestService.Shape`.

   | Base class: :class:`TestService.Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`TestService.Shape`: :meth:`areaCall <TestService.Shape.areaCall>`, :meth:`describe <TestService.Shape.describe>`, :meth:`getName <TestService.Shape.getName>`, :meth:`setName <TestService.Shape.setName>`



.. class:: Tuple

   A class named Tuple.



.. class:: TypeSpecs

   A class named TypeSpecs.



.. class:: UInt64

   A class named UInt64.



.. class:: DeprecatedEnum

   .. warning:: Deprecated. Use :class:`TestService.TestEnum` instead.

   Deprecated enum documentation string.


   .. attribute:: valueA

      Deprecated enum ValueA documentation string.


   .. attribute:: valueB

      .. warning:: Deprecated. Use :attr:`TestService.DeprecatedEnum.valueA` instead.

      Deprecated enum ValueB documentation string.



.. class:: NamesEnum

   An enumeration whose values are named after names in the generated code.


   .. attribute:: mro

      A value named after the method of a Python class that Enum reserves.


   .. attribute:: toString_

      A value named after a member of a JavaScript object.



.. class:: PartlyDeprecatedEnum

   Partly deprecated enum documentation string.


   .. attribute:: valueA

      Partly deprecated enum ValueA documentation string.


   .. attribute:: valueB

      .. warning:: Deprecated. Use :attr:`TestService.PartlyDeprecatedEnum.valueA` instead.

      Partly deprecated enum ValueB documentation string.



.. class:: SparseEnum

   Enum with sparse, unordered and negative values.


   .. attribute:: valueA




   .. attribute:: valueB




   .. attribute:: valueC





.. class:: TestEnum

   Enum documentation string.


   .. attribute:: valueA

      Enum ValueA documentation string.


   .. attribute:: valueB

      Enum ValueB documentation string.


   .. attribute:: valueC

      Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
      :math:`\frac{1}{2} \rho v^{2}`.



.. class:: TestFlags

   Flags documentation string.

   A flags enumeration. :std:ref:`js-client-flags` shows how to combine its values.


   .. attribute:: none

      Flags None documentation string.


   .. attribute:: valueA

      Flags ValueA documentation string.


   .. attribute:: valueAB

      Flags ValueAB documentation string.


   .. attribute:: valueB

      Flags ValueB documentation string.


   .. attribute:: valueC

      Flags ValueC documentation string.



.. class:: DeprecatedStruct(fields)

   .. warning:: Deprecated. Use :class:`TestService.TestStruct` instead.

   Deprecated struct documentation string.


   .. attribute:: value

      Deprecated struct Value documentation string.

      :Type: ``number``

   .. attribute:: oldValue

      .. warning:: Deprecated. Use :attr:`TestService.DeprecatedStruct.value` instead.

      Deprecated struct OldValue documentation string.

      :Type: ``number``


.. class:: NamesStruct(fields)

   A structure whose fields are named after names in the generated code.


   .. attribute:: other

      A value.

      :Type: ``number``

   .. attribute:: result

      A value.

      :Type: ``number``

   .. attribute:: java

      A value.

      :Type: ``number``

   .. attribute:: krpc

      A value.

      :Type: ``number``

   .. attribute:: class

      A value.

      :Type: ``number``

   .. attribute:: bound

      A value named after the class of static methods bound to a connection.

      :Type: ``number``


.. class:: PartlyDeprecatedStruct(fields)

   Partly deprecated struct documentation string.


   .. attribute:: value

      Partly deprecated struct Value documentation string.

      :Type: ``number``

   .. attribute:: oldValue

      .. warning:: Deprecated. Use :attr:`TestService.PartlyDeprecatedStruct.value` instead.

      Partly deprecated struct OldValue documentation string.

      :Type: ``number``


.. class:: TestBranch(fields)

   A branch, which holds its leaves.


   .. attribute:: name



      :Type: ``string``

   .. attribute:: leaves



      :Type: ``Array`` of :class:`TestService.TestLeaf`


.. class:: TestFlagsStruct(fields)

   Flags struct documentation string.


   .. attribute:: flagsField



      :Type: :class:`TestService.TestFlags`


.. class:: TestGrid(fields)

   A grid of cells, each of which is a grid.


   .. attribute:: name



      :Type: ``string``

   .. attribute:: cells



      :Type: ``Array`` of ``Array`` of :class:`TestService.TestGrid`


.. class:: TestLeaf(fields)

   A leaf, which holds a branch.


   .. attribute:: value



      :Type: ``number``

   .. attribute:: branch



      :Type: :class:`TestService.TestBranch`


.. class:: TestNestedNullableStruct(fields)

   Nested nullable struct documentation string.


   .. attribute:: listField



      :Type: ``Array`` of :class:`TestService.TestClass` or ``null``

   .. attribute:: stringField



      :Type: ``string``


.. class:: TestNestedStruct(fields)

   Nested struct documentation string.


   .. attribute:: structField



      :Type: :class:`TestService.TestStruct`

   .. attribute:: objectField



      :Type: :class:`TestService.TestClass`

   .. attribute:: stringField



      :Type: ``string``


.. class:: TestNullableStruct(fields)

   Nullable struct documentation string.


   .. attribute:: intField



      :Type: ``number``

   .. attribute:: nullableIntField



      :Type: ``number`` or ``null``

   .. attribute:: nullableEnumField



      :Type: :class:`TestService.TestEnum` or ``null``

   .. attribute:: nullableStringField



      :Type: ``string`` or ``null``

   .. attribute:: nullableObjectField



      :Type: :class:`TestService.TestClass` or ``null``


.. class:: TestStruct(fields)

   Struct documentation string.


   .. attribute:: intField

      Struct IntField documentation string.

      :Type: ``number``

   .. attribute:: stringField



      :Type: ``string``

   .. attribute:: enumField



      :Type: :class:`TestService.TestEnum`

   .. attribute:: listField



      :Type: ``Array`` of ``number``


.. class:: TestTree(fields)

   A node of a tree, which holds its children.


   .. attribute:: value



      :Type: ``number``

   .. attribute:: children



      :Type: ``Array`` of :class:`TestService.TestTree`


.. class:: CustomException



   A subclass of :class:`~@krpc-org/krpc.ServerError`.



.. class:: DeprecatedException

   .. warning:: Deprecated. Use :class:`TestService.CustomException` instead.

   Deprecated exception documentation string.

   A subclass of :class:`~@krpc-org/krpc.ServerError`.



.. class:: RuntimeError

   An exception named RuntimeError.

   A subclass of :class:`~@krpc-org/krpc.ServerError`.
