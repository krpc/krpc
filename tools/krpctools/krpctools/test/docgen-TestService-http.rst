.. default-domain:: http
.. highlight:: json




.. _http-TestService:

Service documentation string.


.. http:get:: /test-service/accessor-game-scenes-property

   A property whose getter is available in fewer game scenes than its setter.


   :resjson int32 value:

.. http:put:: /test-service/accessor-game-scenes-property

   A property whose getter is available in fewer game scenes than its setter.


   :reqjson int32 value: The new value.




.. http:post:: /test-service/add-multiple-values




   :reqjson float x:
   :reqjson int32 y:
   :reqjson int64 z:
   :resjson string value:





.. http:post:: /test-service/add-to-object-dictionary




   :reqjson dictionary<string, TestService.TestClass> d:
   :reqjson string key:
   :resjson dictionary<string, TestService.TestClass> value:





.. http:post:: /test-service/add-to-object-list




   :reqjson list<TestService.TestClass> l:
   :reqjson string value:
   :resjson list<TestService.TestClass> value:





.. http:post:: /test-service/add-to-object-set




   :reqjson set<TestService.TestClass> h:
   :reqjson string value:
   :resjson set<TestService.TestClass> value:





.. http:post:: /test-service/blocking-procedure




   :reqjson int32 n:
   :reqjson int32 sum: Optional, defaults to ``0``.
   :resjson int32 value:
   :Multi-Tick: May take more than one game update to complete.





.. http:post:: /test-service/bool-to-string




   :reqjson bool value:
   :resjson string value:





.. http:post:: /test-service/bytes-default




   :reqjson bytes x: Optional, defaults to ``"yv4="``.
   :resjson bytes value:





.. http:post:: /test-service/bytes-to-hex-string




   :reqjson bytes value:
   :resjson string value:





.. http:post:: /test-service/count

   A procedure whose C++ helpers are named as the procedures declared after it.


   :resjson int32 value:





.. http:post:: /test-service/count-call

   A procedure named after the C++ call helper of Count.


   :resjson int32 value:





.. http:post:: /test-service/count-call-template

   A procedure named after the C++ call template helper of Count.


   :resjson int32 value:





.. http:post:: /test-service/counter




   :reqjson string id: Optional, defaults to ``""``.
   :reqjson int32 divisor: Optional, defaults to ``1``.
   :resjson int32 value:





.. http:post:: /test-service/counter-struct

   Returns a struct whose IntField counts the number of times it has been called,
   so that a stream on it changes on every update.


   :reqjson string id: Optional, defaults to ``""``.
   :resjson TestService.TestStruct value:





.. http:post:: /test-service/create-circle

   A new circle.


   :reqjson string name:
   :reqjson double radius:
   :resjson TestService.Circle value:





.. http:post:: /test-service/create-deprecated-class

   .. warning:: Deprecated. Use :http:post:`/test-service/create-test-object` instead.

   Create an instance of a deprecated class documentation string.


   :resjson TestService.DeprecatedClass value:





.. http:post:: /test-service/create-object

   A new object of the class named Object.


   :reqjson string name: The name of the object.
   :resjson TestService.Object value: The object.





.. http:post:: /test-service/create-test-object




   :reqjson string value:
   :resjson TestService.TestClass value:





.. http:post:: /test-service/create-triangle

   A new triangle.


   :reqjson string name:
   :resjson TestService.Triangle value:





.. http:get:: /test-service/deprecated-accessors-property

   .. warning:: Deprecated. Use :http:get:`/test-service/string-property` instead.

   A deprecated property whose setter gives its own reason.


   :resjson int32 value:

.. http:put:: /test-service/deprecated-accessors-property

   .. warning:: Deprecated. Set :http:get:`/test-service/string-property` instead.

   A deprecated property whose setter gives its own reason.


   :reqjson int32 value: The new value.




.. http:post:: /test-service/deprecated-procedure

   .. warning:: Deprecated. Use :http:post:`/test-service/float-to-string` instead.

   Deprecated procedure documentation string.


   :reqjson float value:
   :resjson string value:





.. http:post:: /test-service/deprecated-procedure-no-message

   .. warning:: Deprecated.

   Deprecated procedure with no reason documentation string.


   :reqjson float value:
   :resjson string value:





.. http:get:: /test-service/deprecated-property

   .. warning:: Deprecated. Use :http:get:`/test-service/string-property` instead.

   Deprecated property documentation string.


   :resjson string value:

.. http:put:: /test-service/deprecated-property

   .. warning:: Deprecated. Use :http:get:`/test-service/string-property` instead.

   Deprecated property documentation string.


   :reqjson string value: The new value.




.. http:get:: /test-service/deprecated-setter-property

   A property whose setter alone is deprecated.


   :resjson int32 value:

.. http:put:: /test-service/deprecated-setter-property

   .. warning:: Deprecated. Use :http:get:`/test-service/string-property` instead.

   A property whose setter alone is deprecated.


   :reqjson int32 value: The new value.




.. http:post:: /test-service/deprecated-struct-procedure

   .. warning:: Deprecated. Use :ref:`TestStruct <http-TestService.TestStruct>` instead.

   Procedure returning a deprecated struct documentation string.


   :resjson TestService.DeprecatedStruct value:





.. http:post:: /test-service/describe-shape

   The description of a shape.


   :reqjson TestService.Shape shape:
   :resjson string value:





.. http:post:: /test-service/dictionary-default




   :reqjson dictionary<int32, bool> x: Optional, defaults to ``[[1, false], [2, true]]``.
   :resjson dictionary<int32, bool> value:





.. http:post:: /test-service/double-special-defaults

   Procedure whose defaults are the special values of double.


   :reqjson double nan: Optional, defaults to ``"NaN"``.
   :reqjson double infinity: Optional, defaults to ``"Infinity"``.
   :reqjson double negative_infinity: Optional, defaults to ``"-Infinity"``.
   :reqjson double maximum: Optional, defaults to ``1.7976931348623157e+308``.
   :reqjson double lowest: Optional, defaults to ``-1.7976931348623157e+308``.
   :resjson list<double> value:





.. http:post:: /test-service/double-to-string




   :reqjson double value:
   :resjson string value:








.. http:post:: /test-service/echo-branch




   :reqjson TestService.TestBranch value:
   :resjson TestService.TestBranch value:





.. http:post:: /test-service/echo-dictionary-of-nullable-objects




   :reqjson dictionary<string, TestService.TestClass?> d:
   :resjson dictionary<string, TestService.TestClass?> value:





.. http:post:: /test-service/echo-grid




   :reqjson TestService.TestGrid value:
   :resjson TestService.TestGrid value:





.. http:post:: /test-service/echo-list-of-nullable-ints




   :reqjson list<int32?> l:
   :resjson list<int32?> value:





.. http:post:: /test-service/echo-list-of-nullable-objects




   :reqjson list<TestService.TestClass?> l:
   :resjson list<TestService.TestClass?> value:





.. http:post:: /test-service/echo-nested-list-of-nullable-objects




   :reqjson list<list<TestService.TestClass?>> l:
   :resjson list<list<TestService.TestClass?>> value:





.. http:post:: /test-service/echo-nested-nullable-struct




   :reqjson TestService.TestNestedNullableStruct value:
   :resjson TestService.TestNestedNullableStruct value:





.. http:post:: /test-service/echo-nullable-bool




   :reqjson bool? value:
   :resjson bool? value:





.. http:post:: /test-service/echo-nullable-bytes




   :reqjson bytes? value:
   :resjson bytes? value:





.. http:post:: /test-service/echo-nullable-dictionary




   :reqjson dictionary<string, int32>? d:
   :resjson dictionary<string, int32>? value:





.. http:post:: /test-service/echo-nullable-double




   :reqjson double? value:
   :resjson double? value:





.. http:post:: /test-service/echo-nullable-enum




   :reqjson TestService.TestEnum? x:
   :resjson TestService.TestEnum? value:





.. http:post:: /test-service/echo-nullable-flags




   :reqjson TestService.TestFlags? x:
   :resjson TestService.TestFlags? value:





.. http:post:: /test-service/echo-nullable-float




   :reqjson float? value:
   :resjson float? value:





.. http:post:: /test-service/echo-nullable-int

   Returns the given value.


   :reqjson int32? value: The value, or ``null``.
   :resjson int32? value: The value.





.. http:post:: /test-service/echo-nullable-list




   :reqjson list<int32>? l:
   :resjson list<int32>? value:





.. http:post:: /test-service/echo-nullable-long




   :reqjson int64? value:
   :resjson int64? value:





.. http:post:: /test-service/echo-nullable-set




   :reqjson set<int32>? h:
   :resjson set<int32>? value:





.. http:post:: /test-service/echo-nullable-string




   :reqjson string? value:
   :resjson string? value:





.. http:post:: /test-service/echo-nullable-tuple




   :reqjson tuple<int32, int64>? t:
   :resjson tuple<int32, int64>? value:





.. http:post:: /test-service/echo-nullable-uint




   :reqjson uint32? value:
   :resjson uint32? value:





.. http:post:: /test-service/echo-nullable-ulong




   :reqjson uint64? value:
   :resjson uint64? value:





.. http:post:: /test-service/echo-shape

   Returns the shape it is given, as a shape.


   :reqjson TestService.Shape shape:
   :resjson TestService.Shape value:





.. http:post:: /test-service/echo-shapes

   Returns the shapes it is given, as shapes.


   :reqjson list<TestService.Shape> shapes:
   :resjson list<TestService.Shape> value:





.. http:post:: /test-service/echo-string-set




   :reqjson set<string> h:
   :resjson set<string> value:





.. http:post:: /test-service/echo-test-object




   :reqjson TestService.TestClass? value:
   :resjson TestService.TestClass? value:





.. http:post:: /test-service/echo-tree




   :reqjson TestService.TestTree value:
   :resjson TestService.TestTree value:





.. http:post:: /test-service/echo-tuple-with-a-nullable-object




   :reqjson tuple<int32, TestService.TestClass?> t:
   :resjson tuple<int32, TestService.TestClass?> value:





.. http:post:: /test-service/empty-list-default




   :reqjson list<string> x: Optional, defaults to ``[]``.
   :resjson list<string> value:





.. http:post:: /test-service/enum-default




   :reqjson TestService.TestEnum x: Optional, defaults to ``"value_c"``.
   :resjson TestService.TestEnum value:





.. http:post:: /test-service/enum-echo




   :reqjson TestService.TestEnum x:
   :resjson TestService.TestEnum value:





.. http:post:: /test-service/enum-list-default




   :reqjson list<TestService.TestEnum> x: Optional, defaults to ``["value_b", "value_c"]``.
   :resjson list<TestService.TestEnum> value:





.. http:post:: /test-service/enum-to-string




   :reqjson TestService.TestEnum x:
   :resjson string value:





.. http:post:: /test-service/flags-default




   :reqjson TestService.TestFlags x: Optional, defaults to ``["value_a", "value_c"]``.
   :resjson TestService.TestFlags value:





.. http:post:: /test-service/flags-echo




   :reqjson TestService.TestFlags x:
   :resjson TestService.TestFlags value:





.. http:post:: /test-service/flags-list-echo




   :reqjson list<TestService.TestFlags> x:
   :resjson list<TestService.TestFlags> value:





.. http:post:: /test-service/flags-struct-echo




   :reqjson TestService.TestFlagsStruct x:
   :resjson TestService.TestFlagsStruct value:





.. http:post:: /test-service/flags-to-int




   :reqjson TestService.TestFlags x:
   :resjson int32 value:





.. http:post:: /test-service/float-special-defaults

   Procedure whose defaults are the special values of float, plus a finite fraction
   that no float can hold exactly and a whole number.


   :reqjson float nan: Optional, defaults to ``"NaN"``.
   :reqjson float infinity: Optional, defaults to ``"Infinity"``.
   :reqjson float negative_infinity: Optional, defaults to ``"-Infinity"``.
   :reqjson float maximum: Optional, defaults to ``3.4028235e+38``.
   :reqjson float lowest: Optional, defaults to ``-3.4028235e+38``.
   :reqjson float fraction: Optional, defaults to ``0.1``.
   :reqjson float whole: Optional, defaults to ``10.0``.
   :resjson list<float> value:





.. http:post:: /test-service/float-to-string

   Procedure documentation string.


   :reqjson float value:
   :resjson string value:





.. http:post:: /test-service/hex-string-to-bytes




   :reqjson string value:
   :resjson bytes value:





.. http:post:: /test-service/increment-dictionary




   :reqjson dictionary<string, int32> d:
   :resjson dictionary<string, int32> value:





.. http:post:: /test-service/increment-list




   :reqjson list<int32> l:
   :resjson list<int32> value:





.. http:post:: /test-service/increment-list-of-structs




   :reqjson list<TestService.TestStruct> l:
   :resjson list<TestService.TestStruct> value:





.. http:post:: /test-service/increment-nested-collection




   :reqjson dictionary<string, list<int32>> d:
   :resjson dictionary<string, list<int32>> value:





.. http:post:: /test-service/increment-set




   :reqjson set<int32> h:
   :resjson set<int32> value:





.. http:post:: /test-service/increment-tuple




   :reqjson tuple<int32, int64> t:
   :resjson tuple<int32, int64> value:





.. http:post:: /test-service/int32-special-defaults

   Procedure whose defaults are the extremes of int.


   :reqjson int32 maximum: Optional, defaults to ``2147483647``.
   :reqjson int32 minimum: Optional, defaults to ``-2147483648``.
   :resjson list<int32> value:





.. http:post:: /test-service/int32-to-string




   :reqjson int32 value:
   :resjson string value:





.. http:post:: /test-service/int64-special-defaults

   Procedure whose defaults are the extremes of long.


   :reqjson int64 maximum: Optional, defaults to ``9223372036854775807``.
   :reqjson int64 minimum: Optional, defaults to ``-9223372036854775808``.
   :resjson list<int64> value:





.. http:post:: /test-service/int64-to-string




   :reqjson int64 value:
   :resjson string value:





.. http:post:: /test-service/int-to-flags




   :reqjson int32 x:
   :resjson TestService.TestFlags value:





.. http:post:: /test-service/int-to-sparse-enum




   :reqjson int32 x:
   :resjson TestService.SparseEnum value:





.. http:post:: /test-service/join-with-at-sign

   Returns *first_value* and *from* joined by an at
   sign, e.g. ``name@host``. The parameter names are:

   * a name in camel case, and
   * a name that is a keyword in some languages.


   :reqjson string first_value: The string before the at sign.
   :reqjson string from: The string after the at sign.
   :resjson string value: The strings joined.





.. http:get:: /test-service/level

   A property whose C++ helpers are named as the procedures declared after it.


   :resjson int32 value:

.. http:put:: /test-service/level

   A property whose C++ helpers are named as the procedures declared after it.


   :reqjson int32 value: The new value.




.. http:post:: /test-service/level-call

   A procedure named after the C++ call helper of the getter of Level.


   :resjson int32 value:





.. http:post:: /test-service/list-default




   :reqjson list<int32> x: Optional, defaults to ``[1, 2, 3]``.
   :resjson list<int32> value:





.. http:post:: /test-service/nested-struct-echo




   :reqjson TestService.TestNestedStruct x:
   :resjson TestService.TestNestedStruct value:





.. http:post:: /test-service/not-nullable-object




   :reqjson TestService.TestClass value:
   :resjson TestService.TestClass value:





.. http:get:: /test-service/not-streamable-getter-property

   A property whose getter alone a stream cannot call.


   :resjson int32 value:

.. http:put:: /test-service/not-streamable-getter-property

   A property whose getter alone a stream cannot call.


   :reqjson int32 value: The new value.




.. http:post:: /test-service/not-streamable-procedure

   A procedure that a stream cannot call.


   :resjson int32 value:





.. http:post:: /test-service/null-default




   :reqjson TestService.TestClass? obj: Optional, defaults to ``null``.
   :resjson string value:





.. http:get:: /test-service/nullable-object




   :resjson TestService.TestClass? value:

.. http:put:: /test-service/nullable-object




   :reqjson TestService.TestClass? value: The new value.




.. http:post:: /test-service/nullable-struct-echo




   :reqjson TestService.TestNullableStruct x:
   :resjson TestService.TestNullableStruct value:





.. http:get:: /test-service/object-property

   A property holding an object.


   :resjson TestService.TestClass? value: The object, or ``null``.

.. http:put:: /test-service/object-property

   A property holding an object.


   :reqjson TestService.TestClass? value: The new value.







.. http:post:: /test-service/optional-arguments




   :reqjson string x:
   :reqjson string y: Optional, defaults to ``"foo"``.
   :reqjson string z: Optional, defaults to ``"bar"``.
   :reqjson TestService.TestClass? obj: Optional, defaults to ``null``.
   :resjson string value:





.. http:post:: /test-service/partly-deprecated-struct-procedure

   Procedure returning a partly deprecated struct documentation string.


   :resjson TestService.PartlyDeprecatedStruct value:








.. http:post:: /test-service/remove-test-object




   :reqjson TestService.TestClass value:





.. http:post:: /test-service/reset-custom-exception-later









.. http:post:: /test-service/reset-invalid-operation-exception-later









.. http:post:: /test-service/return-null-when-not-allowed




   :resjson TestService.TestClass value:





.. http:post:: /test-service/scalar-default




   :reqjson int32 x: Optional, defaults to ``42``.
   :resjson int32 value:





.. http:post:: /test-service/service

   A procedure named Service, as the C# client names the class of a service.


   :resjson int32 value:





.. http:post:: /test-service/set-default




   :reqjson set<int32> x: Optional, defaults to ``[1, 2, 3]``.
   :resjson set<int32> value:





.. http:post:: /test-service/set-level-call

   A procedure named after the C++ call helper of the setter of Level.


   :resjson int32 value:





.. http:get:: /test-service/setter-operation-property

   A property whose setter is an operation.


   :resjson int32 value:

.. http:put:: /test-service/setter-operation-property

   A property whose setter is an operation.


   :reqjson int32 value: The new value.
   :Multi-Tick: May take more than one game update to complete.




.. http:post:: /test-service/some-game-scenes-procedure

   A procedure available in some game scenes.







.. http:post:: /test-service/sparse-enum-to-int




   :reqjson TestService.SparseEnum x:
   :resjson int32 value:





.. http:post:: /test-service/string-default




   :reqjson string x: Optional, defaults to ``"foo"``.
   :resjson string value:





.. http:get:: /test-service/string-property

   Property documentation string.


   :resjson string value:

.. http:put:: /test-service/string-property

   Property documentation string.


   :reqjson string value: The new value.




.. http:put:: /test-service/string-property-private-get




   :reqjson string value: The new value.




.. http:get:: /test-service/string-property-private-set




   :resjson string value:




.. http:post:: /test-service/string-to-bool




   :reqjson string value:
   :resjson bool value:





.. http:post:: /test-service/string-to-double




   :reqjson string value:
   :resjson double value:





.. http:post:: /test-service/string-to-enum




   :reqjson string value:
   :resjson TestService.TestEnum value:





.. http:post:: /test-service/string-to-float




   :reqjson string value:
   :resjson float value:





.. http:post:: /test-service/string-to-int32




   :reqjson string value:
   :resjson int32 value:





.. http:post:: /test-service/string-to-int64




   :reqjson string value:
   :resjson int64 value:





.. http:post:: /test-service/string-to-uint32




   :reqjson string value:
   :resjson uint32 value:





.. http:post:: /test-service/string-to-uint64




   :reqjson string value:
   :resjson uint64 value:





.. http:post:: /test-service/struct-default




   :reqjson TestService.TestStruct x: Optional, defaults to ``{"int_field": 42, "string_field": "alpha", "enum_field": "value_b", "list_field": [1, 2, 3]}``.
   :resjson TestService.TestStruct value:





.. http:post:: /test-service/struct-echo




   :reqjson TestService.TestStruct x:
   :resjson TestService.TestStruct value:





.. http:post:: /test-service/struct-echo-nullable




   :reqjson TestService.TestStruct? x:
   :resjson TestService.TestStruct? value:





.. http:post:: /test-service/swap-object-tuple




   :reqjson tuple<TestService.TestClass, TestService.TestClass> t:
   :resjson tuple<TestService.TestClass, TestService.TestClass> value:





.. http:post:: /test-service/throw-argument-exception




   :resjson int32 value:





.. http:post:: /test-service/throw-argument-null-exception




   :reqjson string foo:
   :resjson int32 value:





.. http:post:: /test-service/throw-argument-out-of-range-exception




   :reqjson int32 foo:
   :resjson int32 value:





.. http:post:: /test-service/throw-custom-exception

   Throws a :ref:`CustomException <http-TestService.CustomException>`.

   .. note::

      Links to each kind of member: :ref:` <http-TestService>`, :ref:`TestClass <http-TestService.TestClass>`,
      :ref:`TestEnum <http-TestService.TestEnum>`, :ref:`TestStruct <http-TestService.TestStruct>`, :ref:`KRPC.InvalidOperationException <http-KRPC.InvalidOperationException>`,
      :http:post:`/test-service/float-to-string`, :http:get:`/test-service/string-property`,
      :http:put:`/test-service/string-property-private-get`, :http:post:`/test-service/test-class/(id)/float-to-string`,
      :http:post:`/test-service/test-class/static-method`, :http:get:`/test-service/test-class/(id)/int-property`,
      :http:put:`/test-service/test-class/(id)/string-property-private-get`, ``"value_a"`` and
      ``int_field``.


   :resjson int32 value:





.. http:post:: /test-service/throw-custom-exception-after-yielding

   Throws a :ref:`CustomException <http-TestService.CustomException>` after waiting the given number of updates.


   :reqjson int32 yields:
   :resjson int32 value:
   :Multi-Tick: May take more than one game update to complete.





.. http:post:: /test-service/throw-custom-exception-later




   :resjson int32 value:





.. http:post:: /test-service/throw-invalid-operation-exception




   :resjson int32 value:





.. http:post:: /test-service/throw-invalid-operation-exception-later




   :resjson int32 value:





.. http:post:: /test-service/throw-mapped-exception

   Throws the system exception of the given name, which the server maps to the KRPC
   exception of that name.


   :reqjson string name:
   :resjson int32 value:





.. http:post:: /test-service/tuple-default




   :reqjson tuple<int32, bool> x: Optional, defaults to ``[1, false]``.
   :resjson tuple<int32, bool> value:





.. http:post:: /test-service/uint32-to-string




   :reqjson uint32 value:
   :resjson string value:





.. http:post:: /test-service/uint64-to-string




   :reqjson uint64 value:
   :resjson string value:





.. http:post:: /test-service/uint32-special-defaults

   Procedure whose default is the largest uint.


   :reqjson uint32 maximum: Optional, defaults to ``4294967295``.
   :resjson list<uint32> value:





.. http:post:: /test-service/uint64-special-defaults

   Procedure whose default is the largest ulong.


   :reqjson uint64 maximum: Optional, defaults to ``18446744073709551615``.
   :resjson list<uint64> value:






.. _http-TestService.Bound:

.. rubric:: Bound

A class named after the class a class with static methods nests.

A ``Bound`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:post:: /test-service/bound/make

   A static method, which gives the class its nested class of static methods.


   :resjson int32 value:






.. _http-TestService.ByteString:

.. rubric:: ByteString

A class named ByteString.

A ``ByteString`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Circle:

.. rubric:: Circle

A class derived from :ref:`Shape <http-TestService.Shape>`.

| Base class: :ref:`Shape <http-TestService.Shape>`

A ``Circle`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:post:: /test-service/circle/(id)/area

   The area of the circle, whose C++ stream helper is named apart from the method of
   the base class.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :resjson double value:





.. http:post:: /test-service/circle/(id)/area-call

   A method named after the C++ call helper of :http:post:`/test-service/circle/(id)/area`.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :resjson double value:





.. http:post:: /test-service/circle/(id)/describe

   A description of the shape.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :resjson string value:





.. http:post:: /test-service/circle/(id)/describe-call

   The description of the circle, named as the C++ call helper of the method of
   the base class, which is named apart from it.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :resjson string value:





.. http:get:: /test-service/circle/(id)/name

   The name of the shape.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :resjson string value:

.. http:put:: /test-service/circle/(id)/name

   The name of the shape.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :reqjson string value: The new value.




.. http:get:: /test-service/circle/(id)/radius

   The radius of the circle.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :resjson double value:

.. http:put:: /test-service/circle/(id)/radius

   The radius of the circle.


   :param id: The identifier of the :ref:`Circle <http-TestService.Circle>` object.

   :reqjson double value: The new value.




.. http:post:: /test-service/circle/unit

   A new circle with a radius of one.


   :reqjson string name: The name of the circle.
   :resjson TestService.Circle value:






.. _http-TestService.ClassBase:

.. rubric:: ClassBase

A class named ClassBase.

A ``ClassBase`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Client:

.. rubric:: Client

A class named Client.

A ``Client`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.ClientService:

.. rubric:: ClientService

A class named after the alias of the service in the generated JavaScript.

A ``ClientService`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Connection:

.. rubric:: Connection

A class named Connection.

A ``Connection`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.DeprecatedClass:

.. rubric:: DeprecatedClass

.. warning:: Deprecated. Use :ref:`TestClass <http-TestService.TestClass>` instead.

Deprecated class documentation string.

A ``DeprecatedClass`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:post:: /test-service/deprecated-class/(id)/deprecated-method

   .. warning:: Deprecated. Use :http:post:`/test-service/test-class/(id)/get-value` instead.

   Deprecated method documentation string.


   :param id: The identifier of the :ref:`DeprecatedClass <http-TestService.DeprecatedClass>` object.

   :resjson string value:





.. http:post:: /test-service/deprecated-class/(id)/inherited-method

   Method with no deprecation of its own documentation string.


   :param id: The identifier of the :ref:`DeprecatedClass <http-TestService.DeprecatedClass>` object.

   :resjson string value:





.. http:get:: /test-service/deprecated-class/(id)/inherited-property

   Property with no deprecation of its own documentation string.


   :param id: The identifier of the :ref:`DeprecatedClass <http-TestService.DeprecatedClass>` object.

   :resjson string value:

.. http:put:: /test-service/deprecated-class/(id)/inherited-property

   Property with no deprecation of its own documentation string.


   :param id: The identifier of the :ref:`DeprecatedClass <http-TestService.DeprecatedClass>` object.

   :reqjson string value: The new value.




.. http:post:: /test-service/deprecated-class/inherited-static-method

   Static method with no deprecation of its own documentation string.


   :resjson string value:






.. _http-TestService.DocEnum:

.. rubric:: DocEnum

A class named DocEnum.

A ``DocEnum`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Encoder:

.. rubric:: Encoder

A class named Encoder.

A ``Encoder`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Event:

.. rubric:: Event

A class named Event.

A ``Event`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Exception:

.. rubric:: Exception

A class named Exception.

A ``Exception`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.ExtensionMethods:

.. rubric:: ExtensionMethods

A class named after the class that reaches a service in the generated C# code.

A ``ExtensionMethods`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.IConnection:

.. rubric:: IConnection

A class named IConnection.

A ``IConnection`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.IEquatable:

.. rubric:: IEquatable

A class named IEquatable.

A ``IEquatable`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.List:

.. rubric:: List

A class named List.

A ``List`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.NamedTuple:

.. rubric:: NamedTuple

A class named NamedTuple.

A ``NamedTuple`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Names:

.. rubric:: Names

A class whose members are named after names in the generated code.

A ``Names`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:post:: /test-service/names/bind

   A static method named after the method that binds the static methods of a class
   to a connection.


   :resjson int32 value:





.. http:post:: /test-service/names/(id)/bound

   A method named after the class that holds the bound static methods of a class.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/(id)/class-of

   A method named after a method of a Penlight class.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/create

   A static method whose C++ call helper is named as the static method declared after it.


   :resjson int32 value:





.. http:post:: /test-service/names/create-call

   A static method named after the C++ call helper of Create.


   :resjson int32 value:





.. http:post:: /test-service/names/(id)/float

   A method named after a Python builtin.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/(id)/hash-code

   A method named after a method of java.lang.Object.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/(id)/instance-parameters

   A method with parameters named after names in the generated code.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :reqjson int32 client:
   :reqjson int32 connection:
   :reqjson int32 instance:
   :reqjson int32 return_value:
   :reqjson int32 return_value_is_null:
   :reqjson int32 null:
   :reqjson int32 krpc:
   :reqjson int32 java:
   :reqjson int32 com:
   :reqjson int32 org:
   :reqjson int32 nameof:
   :reqjson int32 self:
   :reqjson int32 cls:
   :reqjson int32 invoke:
   :reqjson int32 procedure_call:
   :resjson int32 value:





.. http:post:: /test-service/names/(id)/krpc

   A method named after the Python client package.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/make-struct

   A structure with the given value in its field named Bound.


   :reqjson int32 bound: The value.
   :resjson TestService.NamesStruct value:





.. http:post:: /test-service/names/parameters

   A static method with parameters named after names in the generated code.


   :reqjson int32 client:
   :reqjson int32 connection:
   :reqjson int32 instance:
   :reqjson int32 return_value:
   :reqjson int32 return_value_is_null:
   :reqjson int32 null:
   :reqjson int32 krpc:
   :reqjson int32 java:
   :reqjson int32 com:
   :reqjson int32 org:
   :reqjson int32 nameof:
   :reqjson int32 self:
   :reqjson int32 cls:
   :reqjson int32 invoke:
   :reqjson int32 procedure_call:
   :resjson int32 value:





.. http:get:: /test-service/names/(id)/property

   A property named after a Python builtin.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:

.. http:put:: /test-service/names/(id)/property

   A property named after a Python builtin.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :reqjson int32 value: The new value.




.. http:post:: /test-service/names/(id)/set-size-call

   A method named after the C++ call helper of the setter of Size.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:get:: /test-service/names/(id)/size

   A property whose C++ helpers are named as the methods declared after it.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:

.. http:put:: /test-service/names/(id)/size

   A property whose C++ helpers are named as the methods declared after it.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :reqjson int32 value: The new value.




.. http:post:: /test-service/names/(id)/size-call

   A method named after the C++ call helper of the getter of Size.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/(id)/to-string

   A method named after a method of java.lang.Object.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :reqjson int32 value:
   :resjson string value:





.. http:post:: /test-service/names/(id)/total

   A method whose C++ helpers are named as the methods declared after it.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/(id)/total-call

   A method named after the C++ call helper of Total.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/(id)/total-call-template

   A method named after the C++ call template helper of Total.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:





.. http:post:: /test-service/names/uint-64t

   A method named after a C++ integer type.


   :resjson int32 value:





.. http:get:: /test-service/names/(id)/value

   A property declared after the property named Property.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :resjson int32 value:

.. http:put:: /test-service/names/(id)/value

   A property declared after the property named Property.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :reqjson int32 value: The new value.




.. http:post:: /test-service/names/(id)/with-defaults

   A method declared after methods named after Python builtins, with defaults that
   name them.


   :param id: The identifier of the :ref:`Names <http-TestService.Names>` object.

   :reqjson double x: Optional, defaults to ``"NaN"``.
   :reqjson int32 y: Optional, defaults to ``2147483647``.
   :resjson double value:






.. _http-TestService.None:

.. rubric:: None

A class named after a keyword of Python.

A ``None`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Object:

.. rubric:: Object

A class named Object.

A ``Object`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:get:: /test-service/object/(id)/name

   The name of the object.


   :param id: The identifier of the :ref:`Object <http-TestService.Object>` object.

   :resjson string value:





.. _http-TestService.Optional:

.. rubric:: Optional

A class named Optional.

A ``Optional`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Override:

.. rubric:: Override

A class named Override.

A ``Override`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.RPCException:

.. rubric:: RPCException

A class named RPCException.

A ``RPCException`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.RemoteObject:

.. rubric:: RemoteObject

A class named RemoteObject.

A ``RemoteObject`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Serializable:

.. rubric:: Serializable

A class named Serializable.

A ``Serializable`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Server:

.. rubric:: Server

A class named after the namespace of server forms in the generated JavaScript.

A ``Server`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Service:

.. rubric:: Service

A class named after the class a generated module or namespace declares for its service.

A ``Service`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Shape:

.. rubric:: Shape

A base class, for the inheritance requirements.

| Derived classes: :ref:`Circle <http-TestService.Circle>`, :ref:`Triangle <http-TestService.Triangle>`

A ``Shape`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:post:: /test-service/shape/(id)/area-call

   A method named after the C++ call helper of :http:post:`/test-service/circle/(id)/area`.


   :param id: The identifier of the :ref:`Shape <http-TestService.Shape>` object.

   :resjson double value:





.. http:post:: /test-service/shape/(id)/describe

   A description of the shape.


   :param id: The identifier of the :ref:`Shape <http-TestService.Shape>` object.

   :resjson string value:





.. http:post:: /test-service/shape/kind-of

   The kind of a shape.


   :reqjson TestService.Shape shape: The shape.
   :resjson string value:





.. http:get:: /test-service/shape/(id)/name

   The name of the shape.


   :param id: The identifier of the :ref:`Shape <http-TestService.Shape>` object.

   :resjson string value:

.. http:put:: /test-service/shape/(id)/name

   The name of the shape.


   :param id: The identifier of the :ref:`Shape <http-TestService.Shape>` object.

   :reqjson string value: The new value.





.. _http-TestService.Stream:

.. rubric:: Stream

A class named Stream.

A ``Stream`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.String:

.. rubric:: String

A class named String.

A ``String`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.TestClass:

.. rubric:: TestClass

Class documentation string.

A ``TestClass`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:post:: /test-service/test-class/(id)/echo-nullable-object




   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :reqjson TestService.TestClass? value:
   :resjson TestService.TestClass? value:





.. http:post:: /test-service/test-class/(id)/float-to-string




   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :reqjson float x:
   :resjson string value:





.. http:post:: /test-service/test-class/(id)/get-value

   Method documentation string.


   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :resjson string value:





.. http:get:: /test-service/test-class/(id)/int-property

   Property documentation string.


   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :resjson int32 value:

.. http:put:: /test-service/test-class/(id)/int-property

   Property documentation string.


   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :reqjson int32 value: The new value.




.. http:get:: /test-service/test-class/(id)/object-property

   A property of the object, holding another object.


   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :resjson TestService.TestClass? value: The other object, or ``null``.

.. http:put:: /test-service/test-class/(id)/object-property

   A property of the object, holding another object.


   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :reqjson TestService.TestClass? value: The new value.




.. http:post:: /test-service/test-class/(id)/object-to-string




   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :reqjson TestService.TestClass? other:
   :resjson string value:





.. http:post:: /test-service/test-class/(id)/optional-arguments




   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :reqjson string x:
   :reqjson string y: Optional, defaults to ``"foo"``.
   :reqjson string z: Optional, defaults to ``"bar"``.
   :reqjson TestService.TestClass? obj: Optional, defaults to ``null``.
   :resjson string value:





.. http:post:: /test-service/test-class/static-method

   Returns static followed by *a* and *b*.


   :reqjson string a: The first string. Optional, defaults to ``""``.
   :reqjson string b: The second string. Optional, defaults to ``""``.
   :resjson string value: The strings joined.





.. http:post:: /test-service/test-class/static-nullable-object




   :reqjson TestService.TestClass? value:
   :resjson TestService.TestClass? value:





.. http:post:: /test-service/test-class/static-optional-arguments




   :reqjson string x:
   :reqjson string y: Optional, defaults to ``"foo"``.
   :reqjson string z: Optional, defaults to ``"bar"``.
   :reqjson TestService.TestClass? obj: Optional, defaults to ``null``.
   :resjson string value:





.. http:put:: /test-service/test-class/(id)/string-property-private-get




   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :reqjson string value: The new value.




.. http:get:: /test-service/test-class/(id)/string-property-private-set




   :param id: The identifier of the :ref:`TestClass <http-TestService.TestClass>` object.

   :resjson string value:





.. _http-TestService.TestServiceConnection:

.. rubric:: TestServiceConnection

A class named after the connection type of the generated Python module.

A ``TestServiceConnection`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.Triangle:

.. rubric:: Triangle

A second class derived from :ref:`Shape <http-TestService.Shape>`.

| Base class: :ref:`Shape <http-TestService.Shape>`

A ``Triangle`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:post:: /test-service/triangle/(id)/area-call

   A method named after the C++ call helper of :http:post:`/test-service/circle/(id)/area`.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Triangle <http-TestService.Triangle>` object.

   :resjson double value:





.. http:post:: /test-service/triangle/(id)/describe

   A description of the shape.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Triangle <http-TestService.Triangle>` object.

   :resjson string value:





.. http:get:: /test-service/triangle/(id)/name

   The name of the shape.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Triangle <http-TestService.Triangle>` object.

   :resjson string value:

.. http:put:: /test-service/triangle/(id)/name

   The name of the shape.

   Inherited from :ref:`Shape <http-TestService.Shape>`.


   :param id: The identifier of the :ref:`Triangle <http-TestService.Triangle>` object.

   :reqjson string value: The new value.





.. _http-TestService.Tuple:

.. rubric:: Tuple

A class named Tuple.

A ``Tuple`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.TypeSpecs:

.. rubric:: TypeSpecs

A class named TypeSpecs.

A ``TypeSpecs`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.UInt64:

.. rubric:: UInt64

A class named UInt64.

A ``UInt64`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.



.. _http-TestService.DeprecatedEnum:

.. rubric:: DeprecatedEnum

.. warning:: Deprecated. Use :ref:`TestEnum <http-TestService.TestEnum>` instead.

Deprecated enum documentation string.

Passed and returned as the name of one of its values:


``"value_a"``
   Deprecated enum ValueA documentation string.


``"value_b"``
   .. warning:: Deprecated. Use ``"value_a"`` instead.

   Deprecated enum ValueB documentation string.



.. _http-TestService.NamesEnum:

.. rubric:: NamesEnum

An enumeration whose values are named after names in the generated code.

Passed and returned as the name of one of its values:


``"mro"``
   A value named after the method of a Python class that Enum reserves.


``"to_string"``
   A value named after a member of a JavaScript object.



.. _http-TestService.PartlyDeprecatedEnum:

.. rubric:: PartlyDeprecatedEnum

Partly deprecated enum documentation string.

Passed and returned as the name of one of its values:


``"value_a"``
   Partly deprecated enum ValueA documentation string.


``"value_b"``
   .. warning:: Deprecated. Use ``"value_a"`` instead.

   Partly deprecated enum ValueB documentation string.



.. _http-TestService.SparseEnum:

.. rubric:: SparseEnum

Enum with sparse, unordered and negative values.

Passed and returned as the name of one of its values:


``"value_a"``



``"value_b"``



``"value_c"``




.. _http-TestService.TestEnum:

.. rubric:: TestEnum

Enum documentation string.

Passed and returned as the name of one of its values:


``"value_a"``
   Enum ValueA documentation string.


``"value_b"``
   Enum ValueB documentation string.


``"value_c"``
   Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
   :math:`\frac{1}{2} \rho v^{2}`.



.. _http-TestService.TestFlags:

.. rubric:: TestFlags

Flags documentation string.

A flags enumeration, passed and returned as a list of the names of its values:


``"none"``
   Flags None documentation string.


``"value_a"``
   Flags ValueA documentation string.


``"value_ab"``
   Flags ValueAB documentation string.


``"value_b"``
   Flags ValueB documentation string.


``"value_c"``
   Flags ValueC documentation string.



.. _http-TestService.DeprecatedStruct:

.. rubric:: DeprecatedStruct

.. warning:: Deprecated. Use :ref:`TestStruct <http-TestService.TestStruct>` instead.

Deprecated struct documentation string.

Passed and returned as an object with these fields:


``value`` (``int32``)
   Deprecated struct Value documentation string.


``old_value`` (``int32``)
   .. warning:: Deprecated. Use ``value`` instead.

   Deprecated struct OldValue documentation string.



.. _http-TestService.NamesStruct:

.. rubric:: NamesStruct

A structure whose fields are named after names in the generated code.

Passed and returned as an object with these fields:


``other`` (``int32``)
   A value.


``result`` (``int32``)
   A value.


``java`` (``int32``)
   A value.


``krpc`` (``int32``)
   A value.


``class`` (``int32``)
   A value.


``bound`` (``int32``)
   A value named after the class of static methods bound to a connection.



.. _http-TestService.PartlyDeprecatedStruct:

.. rubric:: PartlyDeprecatedStruct

Partly deprecated struct documentation string.

Passed and returned as an object with these fields:


``value`` (``int32``)
   Partly deprecated struct Value documentation string.


``old_value`` (``int32``)
   .. warning:: Deprecated. Use ``value`` instead.

   Partly deprecated struct OldValue documentation string.



.. _http-TestService.TestBranch:

.. rubric:: TestBranch

A branch, which holds its leaves.

Passed and returned as an object with these fields:


``name`` (``string``)



``leaves`` (``list<TestService.TestLeaf>``)




.. _http-TestService.TestFlagsStruct:

.. rubric:: TestFlagsStruct

Flags struct documentation string.

Passed and returned as an object with these fields:


``flags_field`` (``TestService.TestFlags``)




.. _http-TestService.TestGrid:

.. rubric:: TestGrid

A grid of cells, each of which is a grid.

Passed and returned as an object with these fields:


``name`` (``string``)



``cells`` (``list<list<TestService.TestGrid>>``)




.. _http-TestService.TestLeaf:

.. rubric:: TestLeaf

A leaf, which holds a branch.

Passed and returned as an object with these fields:


``value`` (``int32``)



``branch`` (``TestService.TestBranch``)




.. _http-TestService.TestNestedNullableStruct:

.. rubric:: TestNestedNullableStruct

Nested nullable struct documentation string.

Passed and returned as an object with these fields:


``list_field`` (``list<TestService.TestClass?>``)



``string_field`` (``string``)




.. _http-TestService.TestNestedStruct:

.. rubric:: TestNestedStruct

Nested struct documentation string.

Passed and returned as an object with these fields:


``struct_field`` (``TestService.TestStruct``)



``object_field`` (``TestService.TestClass``)



``string_field`` (``string``)




.. _http-TestService.TestNullableStruct:

.. rubric:: TestNullableStruct

Nullable struct documentation string.

Passed and returned as an object with these fields:


``int_field`` (``int32``)



``nullable_int_field`` (``int32?``)



``nullable_enum_field`` (``TestService.TestEnum?``)



``nullable_string_field`` (``string?``)



``nullable_object_field`` (``TestService.TestClass?``)




.. _http-TestService.TestStruct:

.. rubric:: TestStruct

Struct documentation string.

Passed and returned as an object with these fields:


``int_field`` (``int32``)
   Struct IntField documentation string.


``string_field`` (``string``)



``enum_field`` (``TestService.TestEnum``)



``list_field`` (``list<int32>``)




.. _http-TestService.TestTree:

.. rubric:: TestTree

A node of a tree, which holds its children.

Passed and returned as an object with these fields:


``value`` (``int32``)



``children`` (``list<TestService.TestTree>``)




.. _http-TestService.CustomException:

.. rubric:: CustomException



Returned as an error whose ``service`` and ``name`` are ``"TestService"`` and ``"CustomException"``.



.. _http-TestService.DeprecatedException:

.. rubric:: DeprecatedException

.. warning:: Deprecated. Use :ref:`CustomException <http-TestService.CustomException>` instead.

Deprecated exception documentation string.

Returned as an error whose ``service`` and ``name`` are ``"TestService"`` and ``"DeprecatedException"``.



.. _http-TestService.RuntimeError:

.. rubric:: RuntimeError

An exception named RuntimeError.

Returned as an error whose ``service`` and ``name`` are ``"TestService"`` and ``"RuntimeError"``.
