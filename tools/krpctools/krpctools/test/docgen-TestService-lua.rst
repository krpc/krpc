.. default-domain:: lua
.. highlight:: lua

.. currentmodule:: TestService


.. module:: TestService

Service documentation string.


.. attribute:: accessor_game_scenes_property: number

   A property whose getter is available in fewer game scenes than its setter.

   :Attribute: Can be read or written




.. staticmethod:: add_multiple_values(x: number, y: number, z: number): string







.. staticmethod:: add_to_object_dictionary(d: Map, key: string): Map







.. staticmethod:: add_to_object_list(l: List, value: string): List







.. staticmethod:: add_to_object_set(h: Set, value: string): Set







.. staticmethod:: blocking_procedure(n: number, sum?: number): number



   :param sum: Defaults to ``0``.

   :Multi-Tick: May take more than one game update to complete.




.. staticmethod:: bool_to_string(value: boolean): string







.. staticmethod:: bytes_default(x?: string): string



   :param x: Defaults to ``'\202\254'``.




.. staticmethod:: bytes_to_hex_string(value: string): string







.. staticmethod:: count(): number

   A procedure whose C++ helpers are named as the procedures declared after it.





.. staticmethod:: count_call(): number

   A procedure named after the C++ call helper of Count.





.. staticmethod:: count_call_template(): number

   A procedure named after the C++ call template helper of Count.





.. staticmethod:: counter(id?: string, divisor?: number): number



   :param id: Defaults to ``''``.
   :param divisor: Defaults to ``1``.




.. staticmethod:: counter_struct(id?: string): TestService.TestStruct

   Returns a struct whose IntField counts the number of times it has been called,
   so that a stream on it changes on every update.

   :param id: Defaults to ``''``.




.. staticmethod:: create_circle(name: string, radius: number): TestService.Circle

   A new circle.





.. staticmethod:: create_deprecated_class(): TestService.DeprecatedClass

   .. warning:: Deprecated. Use :meth:`TestService.create_test_object` instead.

   Create an instance of a deprecated class documentation string.





.. staticmethod:: create_object(name: string): TestService.Object

   A new object of the class named Object.

   :param name: The name of the object.
   :returns: The object.




.. staticmethod:: create_test_object(value: string): TestService.TestClass







.. staticmethod:: create_triangle(name: string): TestService.Triangle

   A new triangle.





.. attribute:: deprecated_accessors_property: number

   .. warning:: Deprecated (getter). Use :attr:`TestService.string_property` instead.

   .. warning:: Deprecated (setter). Set :attr:`TestService.string_property` instead.

   A deprecated property whose setter gives its own reason.

   :Attribute: Can be read or written




.. staticmethod:: deprecated_procedure(value: number): string

   .. warning:: Deprecated. Use :meth:`TestService.float_to_string` instead.

   Deprecated procedure documentation string.





.. staticmethod:: deprecated_procedure_no_message(value: number): string

   .. warning:: Deprecated.

   Deprecated procedure with no reason documentation string.





.. attribute:: deprecated_property: string

   .. warning:: Deprecated. Use :attr:`TestService.string_property` instead.

   Deprecated property documentation string.

   :Attribute: Can be read or written




.. attribute:: deprecated_setter_property: number

   .. warning:: Deprecated (setter). Use :attr:`TestService.string_property` instead.

   A property whose setter alone is deprecated.

   :Attribute: Can be read or written




.. staticmethod:: deprecated_struct_procedure(): TestService.DeprecatedStruct

   .. warning:: Deprecated. Use :class:`TestService.TestStruct` instead.

   Procedure returning a deprecated struct documentation string.





.. staticmethod:: describe_shape(shape: TestService.Shape): string

   The description of a shape.





.. staticmethod:: dictionary_default(x?: Map): Map



   :param x: Defaults to ``{[1] = false, [2] = true}``.




.. staticmethod:: double_special_defaults(nan?: number, infinity?: number, negative_infinity?: number, maximum?: number, lowest?: number): List

   Procedure whose defaults are the special values of double.

   :param nan: Defaults to ``0/0``.
   :param infinity: Defaults to ``math.huge``.
   :param negative_infinity: Defaults to ``-math.huge``.
   :param maximum: Defaults to ``krpc.limits.DOUBLE_MAX``.
   :param lowest: Defaults to ``krpc.limits.DOUBLE_LOWEST``.




.. staticmethod:: double_to_string(value: number): string







.. staticmethod:: dump_expression_tree(expression: KRPC.Expression): string

   The expression tree of a function, as text.





.. staticmethod:: echo_branch(value: TestService.TestBranch): TestService.TestBranch







.. staticmethod:: echo_dictionary_of_nullable_objects(d: Map): Map







.. staticmethod:: echo_grid(value: TestService.TestGrid): TestService.TestGrid







.. staticmethod:: echo_list_of_nullable_ints(l: List): List







.. staticmethod:: echo_list_of_nullable_objects(l: List): List







.. staticmethod:: echo_nested_list_of_nullable_objects(l: List): List







.. staticmethod:: echo_nested_nullable_struct(value: TestService.TestNestedNullableStruct): TestService.TestNestedNullableStruct







.. staticmethod:: echo_nullable_bool(value: boolean | Types.none): boolean | nil







.. staticmethod:: echo_nullable_bytes(value: string | Types.none): string | nil







.. staticmethod:: echo_nullable_dictionary(d: Map | Types.none): Map | nil







.. staticmethod:: echo_nullable_double(value: number | Types.none): number | nil







.. staticmethod:: echo_nullable_enum(x: TestService.TestEnum | Types.none): TestService.TestEnum | nil







.. staticmethod:: echo_nullable_flags(x: TestService.TestFlags | Types.none): TestService.TestFlags | nil







.. staticmethod:: echo_nullable_float(value: number | Types.none): number | nil







.. staticmethod:: echo_nullable_int(value: number | Types.none): number | nil

   Returns the given value.

   :param value: The value, or ``nil``.
   :returns: The value.




.. staticmethod:: echo_nullable_list(l: List | Types.none): List | nil







.. staticmethod:: echo_nullable_long(value: number | Types.none): number | nil







.. staticmethod:: echo_nullable_set(h: Set | Types.none): Set | nil







.. staticmethod:: echo_nullable_string(value: string | Types.none): string | nil







.. staticmethod:: echo_nullable_tuple(t: Tuple | Types.none): Tuple | nil







.. staticmethod:: echo_nullable_uint(value: number | Types.none): number | nil







.. staticmethod:: echo_nullable_ulong(value: number | Types.none): number | nil







.. staticmethod:: echo_shape(shape: TestService.Shape): TestService.Shape

   Returns the shape it is given, as a shape.





.. staticmethod:: echo_shapes(shapes: List): List

   Returns the shapes it is given, as shapes.





.. staticmethod:: echo_string_set(h: Set): Set







.. staticmethod:: echo_test_object(value: TestService.TestClass | Types.none): TestService.TestClass | nil







.. staticmethod:: echo_tree(value: TestService.TestTree): TestService.TestTree







.. staticmethod:: echo_tuple_with_a_nullable_object(t: Tuple): Tuple







.. staticmethod:: empty_list_default(x?: List): List



   :param x: Defaults to ``{}``.




.. staticmethod:: enum_default(x?: TestService.TestEnum): TestService.TestEnum



   :param x: Defaults to ``TestService.TestEnum.value_c``.




.. staticmethod:: enum_echo(x: TestService.TestEnum): TestService.TestEnum







.. staticmethod:: enum_list_default(x?: List): List



   :param x: Defaults to ``{TestService.TestEnum.value_b, TestService.TestEnum.value_c}``.




.. staticmethod:: enum_to_string(x: TestService.TestEnum): string







.. staticmethod:: flags_default(x?: TestService.TestFlags): TestService.TestFlags



   :param x: Defaults to ``TestService.TestFlags.value_a:union(TestService.TestFlags.value_c)``.




.. staticmethod:: flags_echo(x: TestService.TestFlags): TestService.TestFlags







.. staticmethod:: flags_list_echo(x: List): List







.. staticmethod:: flags_struct_echo(x: TestService.TestFlagsStruct): TestService.TestFlagsStruct







.. staticmethod:: flags_to_int(x: TestService.TestFlags): number







.. staticmethod:: float_special_defaults(nan?: number, infinity?: number, negative_infinity?: number, maximum?: number, lowest?: number, fraction?: number, whole?: number): List

   Procedure whose defaults are the special values of float, plus a finite fraction
   that no float can hold exactly and a whole number.

   :param nan: Defaults to ``0/0``.
   :param infinity: Defaults to ``math.huge``.
   :param negative_infinity: Defaults to ``-math.huge``.
   :param maximum: Defaults to ``krpc.limits.FLOAT_MAX``.
   :param lowest: Defaults to ``krpc.limits.FLOAT_LOWEST``.
   :param fraction: Defaults to ``0.1``.
   :param whole: Defaults to ``10.0``.




.. staticmethod:: float_to_string(value: number): string

   Procedure documentation string.





.. staticmethod:: hex_string_to_bytes(value: string): string







.. staticmethod:: increment_dictionary(d: Map): Map







.. staticmethod:: increment_list(l: List): List







.. staticmethod:: increment_list_of_structs(l: List): List







.. staticmethod:: increment_nested_collection(d: Map): Map







.. staticmethod:: increment_set(h: Set): Set







.. staticmethod:: increment_tuple(t: Tuple): Tuple







.. staticmethod:: int32_special_defaults(maximum?: number, minimum?: number): List

   Procedure whose defaults are the extremes of int.

   :param maximum: Defaults to ``krpc.limits.SINT32_MAX``.
   :param minimum: Defaults to ``krpc.limits.SINT32_MIN``.




.. staticmethod:: int32_to_string(value: number): string







.. staticmethod:: int64_special_defaults(maximum?: number, minimum?: number): List

   Procedure whose defaults are the extremes of long.

   :param maximum: Defaults to ``krpc.limits.SINT64_MAX``.
   :param minimum: Defaults to ``krpc.limits.SINT64_MIN``.




.. staticmethod:: int64_to_string(value: number): string







.. staticmethod:: int_to_flags(x: number): TestService.TestFlags







.. staticmethod:: int_to_sparse_enum(x: number): TestService.SparseEnum







.. staticmethod:: join_with_at_sign(first_value: string, from: string): string

   Returns *first_value* and *from* joined by an at
   sign, e.g. ``name@host``. The parameter names are:

   * a name in camel case, and
   * a name that is a keyword in some languages.

   :param first_value: The string before the at sign.
   :param from: The string after the at sign.
   :returns: The strings joined.




.. attribute:: level: number

   A property whose C++ helpers are named as the procedures declared after it.

   :Attribute: Can be read or written




.. staticmethod:: level_call(): number

   A procedure named after the C++ call helper of the getter of Level.





.. staticmethod:: list_default(x?: List): List



   :param x: Defaults to ``{1, 2, 3}``.




.. staticmethod:: nested_struct_echo(x: TestService.TestNestedStruct): TestService.TestNestedStruct







.. staticmethod:: not_nullable_object(value: TestService.TestClass): TestService.TestClass







.. attribute:: not_streamable_getter_property: number

   A property whose getter alone a stream cannot call.

   :Attribute: Can be read or written

   :Streamable: Not when getting it




.. staticmethod:: not_streamable_procedure(): number

   A procedure that a stream cannot call.


   :Streamable: No




.. staticmethod:: null_default(obj?: TestService.TestClass | Types.none): string







.. attribute:: nullable_object: TestService.TestClass | nil



   :Attribute: Can be read or written




.. staticmethod:: nullable_struct_echo(x: TestService.TestNullableStruct): TestService.TestNullableStruct







.. attribute:: object_property: TestService.TestClass | nil

   A property holding an object.

   :Attribute: Can be read or written

   :returns: The object, or ``nil``.




.. staticmethod:: on_timer(milliseconds: number, repeats?: number): number



   :param repeats: Defaults to ``1``.

   :Streamable: No




.. staticmethod:: optional_arguments(x: string, y?: string, z?: string, obj?: TestService.TestClass | Types.none): string



   :param y: Defaults to ``'foo'``.
   :param z: Defaults to ``'bar'``.




.. staticmethod:: partly_deprecated_struct_procedure(): TestService.PartlyDeprecatedStruct

   Procedure returning a partly deprecated struct documentation string.





.. staticmethod:: remove_event_after(milliseconds: number): number




   :Streamable: No




.. staticmethod:: remove_test_object(value: TestService.TestClass)







.. staticmethod:: reset_custom_exception_later()







.. staticmethod:: reset_invalid_operation_exception_later()







.. staticmethod:: return_null_when_not_allowed(): TestService.TestClass







.. staticmethod:: scalar_default(x?: number): number



   :param x: Defaults to ``42``.




.. staticmethod:: service(): number

   A procedure named Service, as the C# client names the class of a service.





.. staticmethod:: set_default(x?: Set): Set



   :param x: Defaults to ``{1, 2, 3}``.




.. staticmethod:: set_level_call(): number

   A procedure named after the C++ call helper of the setter of Level.





.. attribute:: setter_operation_property: number

   A property whose setter is an operation.

   :Attribute: Can be read or written

   :Multi-Tick: Setting it may take more than one game update to complete.




.. staticmethod:: some_game_scenes_procedure()

   A procedure available in some game scenes.





.. staticmethod:: sparse_enum_to_int(x: TestService.SparseEnum): number







.. staticmethod:: string_default(x?: string): string



   :param x: Defaults to ``'foo'``.




.. attribute:: string_property: string

   Property documentation string.

   :Attribute: Can be read or written




.. attribute:: string_property_private_get: string



   :Attribute: Write-only, cannot be read




.. attribute:: string_property_private_set: string



   :Attribute: Read-only, cannot be set




.. staticmethod:: string_to_bool(value: string): boolean







.. staticmethod:: string_to_double(value: string): number







.. staticmethod:: string_to_enum(value: string): TestService.TestEnum







.. staticmethod:: string_to_float(value: string): number







.. staticmethod:: string_to_int32(value: string): number







.. staticmethod:: string_to_int64(value: string): number







.. staticmethod:: string_to_uint32(value: string): number







.. staticmethod:: string_to_uint64(value: string): number







.. staticmethod:: struct_default(x?: TestService.TestStruct): TestService.TestStruct



   :param x: Defaults to ``{42, 'alpha', TestService.TestEnum.value_b, {1, 2, 3}}``.




.. staticmethod:: struct_echo(x: TestService.TestStruct): TestService.TestStruct







.. staticmethod:: struct_echo_nullable(x: TestService.TestStruct | Types.none): TestService.TestStruct | nil







.. staticmethod:: swap_object_tuple(t: Tuple): Tuple







.. staticmethod:: throw_argument_exception(): number







.. staticmethod:: throw_argument_null_exception(foo: string): number







.. staticmethod:: throw_argument_out_of_range_exception(foo: number): number







.. staticmethod:: throw_custom_exception(): number

   Throws a :class:`TestService.CustomException`.


   .. note::

      Links to each kind of member: :mod:`TestService`, :class:`TestService.TestClass`,
      :class:`TestService.TestEnum`, :class:`TestService.TestStruct`, :class:`KRPC.InvalidOperationException`,
      :meth:`TestService.float_to_string`, :attr:`TestService.string_property`,
      :attr:`TestService.string_property_private_get`, :meth:`TestService.TestClass.float_to_string`,
      :meth:`TestService.TestClass.static_method`, :attr:`TestService.TestClass.int_property`,
      :attr:`TestService.TestClass.string_property_private_get`, :data:`TestService.TestEnum.value_a` and
      :attr:`TestService.TestStruct.int_field`.




.. staticmethod:: throw_custom_exception_after_yielding(yields: number): number

   Throws a :class:`TestService.CustomException` after waiting the given number of updates.


   :Multi-Tick: May take more than one game update to complete.




.. staticmethod:: throw_custom_exception_later(): number







.. staticmethod:: throw_invalid_operation_exception(): number







.. staticmethod:: throw_invalid_operation_exception_later(): number







.. staticmethod:: throw_mapped_exception(name: string): number

   Throws the system exception of the given name, which the server maps to the KRPC
   exception of that name.





.. staticmethod:: tuple_default(x?: Tuple): Tuple



   :param x: Defaults to ``{1, false}``.




.. staticmethod:: uint32_to_string(value: number): string







.. staticmethod:: uint64_to_string(value: number): string







.. staticmethod:: uint32_special_defaults(maximum?: number): List

   Procedure whose default is the largest uint.

   :param maximum: Defaults to ``krpc.limits.UINT32_MAX``.




.. staticmethod:: uint64_special_defaults(maximum?: number): List

   Procedure whose default is the largest ulong.

   :param maximum: Defaults to ``krpc.limits.UINT64_MAX``.





.. class:: Bound

   A class named after the class a class with static methods nests.

   .. staticmethod:: make(): number

      A static method, which gives the class its nested class of static methods.



.. class:: ByteString

   A class named ByteString.



.. class:: Circle

   A class derived from :class:`TestService.Shape`.

   | Base class: :class:`TestService.Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`TestService.Shape`: :meth:`area_call <TestService.Shape.area_call>`, :meth:`describe <TestService.Shape.describe>`, :attr:`name <TestService.Shape.name>`

   .. method:: area(): number

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.

   .. method:: describe_call(): string

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.

   .. attribute:: radius: number

      The radius of the circle.

      :Attribute: Can be read or written

   .. staticmethod:: unit(name: string): TestService.Circle

      A new circle with a radius of one.

      :param name: The name of the circle.



.. class:: ClassBase

   A class named ClassBase.



.. class:: Client

   A class named Client.



.. class:: ClientService

   A class named after the alias of the service in the generated JavaScript.



.. class:: Connection

   A class named Connection.



.. class:: DeprecatedClass

   .. warning:: Deprecated. Use :class:`TestService.TestClass` instead.

   Deprecated class documentation string.

   .. method:: deprecated_method(): string

      .. warning:: Deprecated. Use :meth:`TestService.TestClass.get_value` instead.

      Deprecated method documentation string.

   .. method:: inherited_method(): string

      Method with no deprecation of its own documentation string.

   .. attribute:: inherited_property: string

      Property with no deprecation of its own documentation string.

      :Attribute: Can be read or written

   .. staticmethod:: inherited_static_method(): string

      Static method with no deprecation of its own documentation string.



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

   .. staticmethod:: bind(): number

      A static method named after the method that binds the static methods of a class
      to a connection.

   .. method:: bound(): number

      A method named after the class that holds the bound static methods of a class.

   .. method:: class_of_(): number

      A method named after a method of a Penlight class.

   .. staticmethod:: create(): number

      A static method whose C++ call helper is named as the static method declared after it.

   .. staticmethod:: create_call(): number

      A static method named after the C++ call helper of Create.

   .. method:: float(): number

      A method named after a Python builtin.

   .. method:: hash_code(): number

      A method named after a method of java.lang.Object.

   .. method:: instance_parameters(client: number, connection: number, instance: number, return_value: number, return_value_is_null: number, null: number, krpc: number, java: number, com: number, org: number, nameof: number, self: number, cls: number, invoke: number, procedure_call: number): number

      A method with parameters named after names in the generated code.

   .. method:: krpc(): number

      A method named after the Python client package.

   .. staticmethod:: make_struct(bound: number): TestService.NamesStruct

      A structure with the given value in its field named Bound.

      :param bound: The value.

   .. staticmethod:: parameters(client: number, connection: number, instance: number, return_value: number, return_value_is_null: number, null: number, krpc: number, java: number, com: number, org: number, nameof: number, self: number, cls: number, invoke: number, procedure_call: number): number

      A static method with parameters named after names in the generated code.

   .. attribute:: property: number

      A property named after a Python builtin.

      :Attribute: Can be read or written

   .. method:: set_size_call(): number

      A method named after the C++ call helper of the setter of Size.

   .. attribute:: size: number

      A property whose C++ helpers are named as the methods declared after it.

      :Attribute: Can be read or written

   .. method:: size_call(): number

      A method named after the C++ call helper of the getter of Size.

   .. method:: to_string(value: number): string

      A method named after a method of java.lang.Object.

   .. method:: total(): number

      A method whose C++ helpers are named as the methods declared after it.

   .. method:: total_call(): number

      A method named after the C++ call helper of Total.

   .. method:: total_call_template(): number

      A method named after the C++ call template helper of Total.

   .. staticmethod:: uint_64t(): number

      A method named after a C++ integer type.

   .. attribute:: value: number

      A property declared after the property named Property.

      :Attribute: Can be read or written

   .. method:: with_defaults(x?: number, y?: number): number

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :param x: Defaults to ``0/0``.
      :param y: Defaults to ``krpc.limits.SINT32_MAX``.



.. class:: None

   A class named after a keyword of Python.



.. class:: Object

   A class named Object.

   .. attribute:: name: string

      The name of the object.

      :Attribute: Read-only, cannot be set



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



.. class:: Service

   A class named after the class a generated module or namespace declares for its service.



.. class:: Shape

   A base class, for the inheritance requirements.

   | Derived classes: :class:`TestService.Circle`, :class:`TestService.Triangle`

   .. method:: area_call(): number

      A method named after the C++ call helper of :meth:`TestService.Circle.area`.

   .. method:: describe(): string

      A description of the shape.

   .. staticmethod:: kind_of(shape: TestService.Shape): string

      The kind of a shape.

      :param shape: The shape.

   .. attribute:: name: string

      The name of the shape.

      :Attribute: Can be read or written



.. class:: Stream

   A class named Stream.



.. class:: String

   A class named String.



.. class:: TestClass

   Class documentation string.

   .. method:: echo_nullable_object(value: TestService.TestClass | Types.none): TestService.TestClass | nil

   .. method:: float_to_string(x: number): string

   .. method:: get_value(): string

      Method documentation string.

   .. attribute:: int_property: number

      Property documentation string.

      :Attribute: Can be read or written

   .. attribute:: object_property: TestService.TestClass | nil

      A property of the object, holding another object.

      :Attribute: Can be read or written

      :returns: The other object, or ``nil``.

   .. method:: object_to_string(other: TestService.TestClass | Types.none): string

   .. method:: optional_arguments(x: string, y?: string, z?: string, obj?: TestService.TestClass | Types.none): string



      :param y: Defaults to ``'foo'``.
      :param z: Defaults to ``'bar'``.

   .. staticmethod:: static_method(a?: string, b?: string): string

      Returns static followed by *a* and *b*.

      :param a: The first string. Defaults to ``''``.
      :param b: The second string. Defaults to ``''``.
      :returns: The strings joined.

   .. staticmethod:: static_nullable_object(value: TestService.TestClass | Types.none): TestService.TestClass | nil

   .. staticmethod:: static_optional_arguments(x: string, y?: string, z?: string, obj?: TestService.TestClass | Types.none): string



      :param y: Defaults to ``'foo'``.
      :param z: Defaults to ``'bar'``.

   .. attribute:: string_property_private_get: string



      :Attribute: Write-only, cannot be read

   .. attribute:: string_property_private_set: string



      :Attribute: Read-only, cannot be set



.. class:: TestServiceConnection

   A class named after the connection type of the generated Python module.



.. class:: Triangle

   A second class derived from :class:`TestService.Shape`.

   | Base class: :class:`TestService.Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`TestService.Shape`: :meth:`area_call <TestService.Shape.area_call>`, :meth:`describe <TestService.Shape.describe>`, :attr:`name <TestService.Shape.name>`



.. class:: Tuple

   A class named Tuple.



.. class:: TypeSpecs

   A class named TypeSpecs.



.. class:: UInt64

   A class named UInt64.



.. class:: DeprecatedEnum

   .. warning:: Deprecated. Use :class:`TestService.TestEnum` instead.

   Deprecated enum documentation string.


   .. data:: value_a

      Deprecated enum ValueA documentation string.


   .. data:: value_b

      .. warning:: Deprecated. Use :data:`TestService.DeprecatedEnum.value_a` instead.

      Deprecated enum ValueB documentation string.



.. class:: NamesEnum

   An enumeration whose values are named after names in the generated code.


   .. data:: mro

      A value named after the method of a Python class that Enum reserves.


   .. data:: to_string

      A value named after a member of a JavaScript object.



.. class:: PartlyDeprecatedEnum

   Partly deprecated enum documentation string.


   .. data:: value_a

      Partly deprecated enum ValueA documentation string.


   .. data:: value_b

      .. warning:: Deprecated. Use :data:`TestService.PartlyDeprecatedEnum.value_a` instead.

      Partly deprecated enum ValueB documentation string.



.. class:: SparseEnum

   Enum with sparse, unordered and negative values.


   .. data:: value_a




   .. data:: value_b




   .. data:: value_c





.. class:: TestEnum

   Enum documentation string.


   .. data:: value_a

      Enum ValueA documentation string.


   .. data:: value_b

      Enum ValueB documentation string.


   .. data:: value_c

      Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
      :math:`\frac{1}{2} \rho v^{2}`.



.. class:: TestFlags

   Flags documentation string.

   A flags enumeration. :std:ref:`lua-client-flags` shows how to combine its values.


   .. data:: none

      Flags None documentation string.


   .. data:: value_a

      Flags ValueA documentation string.


   .. data:: value_ab

      Flags ValueAB documentation string.


   .. data:: value_b

      Flags ValueB documentation string.


   .. data:: value_c

      Flags ValueC documentation string.



.. class:: DeprecatedStruct

   .. warning:: Deprecated. Use :class:`TestService.TestStruct` instead.

   Deprecated struct documentation string.


   .. attribute:: value: number

      Deprecated struct Value documentation string.


   .. attribute:: old_value: number

      .. warning:: Deprecated. Use :attr:`TestService.DeprecatedStruct.value` instead.

      Deprecated struct OldValue documentation string.



.. class:: NamesStruct

   A structure whose fields are named after names in the generated code.


   .. attribute:: other: number

      A value.


   .. attribute:: result: number

      A value.


   .. attribute:: java: number

      A value.


   .. attribute:: krpc: number

      A value.


   .. attribute:: class: number

      A value.


   .. attribute:: bound: number

      A value named after the class of static methods bound to a connection.



.. class:: PartlyDeprecatedStruct

   Partly deprecated struct documentation string.


   .. attribute:: value: number

      Partly deprecated struct Value documentation string.


   .. attribute:: old_value: number

      .. warning:: Deprecated. Use :attr:`TestService.PartlyDeprecatedStruct.value` instead.

      Partly deprecated struct OldValue documentation string.



.. class:: TestBranch

   A branch, which holds its leaves.


   .. attribute:: name: string




   .. attribute:: leaves: List





.. class:: TestFlagsStruct

   Flags struct documentation string.


   .. attribute:: flags_field: TestService.TestFlags





.. class:: TestGrid

   A grid of cells, each of which is a grid.


   .. attribute:: name: string




   .. attribute:: cells: List





.. class:: TestLeaf

   A leaf, which holds a branch.


   .. attribute:: value: number




   .. attribute:: branch: TestService.TestBranch





.. class:: TestNestedNullableStruct

   Nested nullable struct documentation string.


   .. attribute:: list_field: List




   .. attribute:: string_field: string





.. class:: TestNestedStruct

   Nested struct documentation string.


   .. attribute:: struct_field: TestService.TestStruct




   .. attribute:: object_field: TestService.TestClass




   .. attribute:: string_field: string





.. class:: TestNullableStruct

   Nullable struct documentation string.


   .. attribute:: int_field: number




   .. attribute:: nullable_int_field: number | Types.none




   .. attribute:: nullable_enum_field: TestService.TestEnum | Types.none




   .. attribute:: nullable_string_field: string | Types.none




   .. attribute:: nullable_object_field: TestService.TestClass | Types.none





.. class:: TestStruct

   Struct documentation string.


   .. attribute:: int_field: number

      Struct IntField documentation string.


   .. attribute:: string_field: string




   .. attribute:: enum_field: TestService.TestEnum




   .. attribute:: list_field: List





.. class:: TestTree

   A node of a tree, which holds its children.


   .. attribute:: value: number




   .. attribute:: children: List





.. class:: CustomException



   Raised as a :class:`krpc.ServerError` whose ``service`` and ``name`` are ``'TestService'`` and ``'CustomException'``.



.. class:: DeprecatedException

   .. warning:: Deprecated. Use :class:`TestService.CustomException` instead.

   Deprecated exception documentation string.

   Raised as a :class:`krpc.ServerError` whose ``service`` and ``name`` are ``'TestService'`` and ``'DeprecatedException'``.



.. class:: RuntimeError

   An exception named RuntimeError.

   Raised as a :class:`krpc.ServerError` whose ``service`` and ``name`` are ``'TestService'`` and ``'RuntimeError'``.
