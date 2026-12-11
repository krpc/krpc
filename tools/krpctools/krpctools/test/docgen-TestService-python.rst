.. default-domain:: py
.. highlight:: py

.. currentmodule:: TestService


.. module:: TestService

Service documentation string.


.. attribute:: accessor_game_scenes_property

   A property whose getter is available in fewer game scenes than its setter.

   :Attribute: Can be read or written
   :rtype: int
   :Game Scenes: getter: Flight; setter: All





.. staticmethod:: add_multiple_values(x, y, z)



   :param float x:
   :param int y:
   :param int z:
   :rtype: str
   




.. staticmethod:: add_to_object_dictionary(d, key)



   :param dict d:
   :param str key:
   :rtype: dict(str, :class:`TestClass`)
   




.. staticmethod:: add_to_object_list(l, value)



   :param list l:
   :param str value:
   :rtype: list(:class:`TestClass`)
   




.. staticmethod:: add_to_object_set(h, value)



   :param set h:
   :param str value:
   :rtype: set(:class:`TestClass`)
   




.. staticmethod:: blocking_procedure(n, [sum = 0])



   :param int n:
   :param int sum:
   :rtype: int
   
   :Multi-Tick: May take more than one game update to complete.




.. staticmethod:: bool_to_string(value)



   :param bool value:
   :rtype: str
   




.. staticmethod:: bytes_default([x = b'\xca\xfe'])



   :param bytes x:
   :rtype: bytes
   




.. staticmethod:: bytes_to_hex_string(value)



   :param bytes value:
   :rtype: str
   




.. staticmethod:: count()

   A procedure whose C++ helpers are named as the procedures declared after it.

   :rtype: int
   




.. staticmethod:: count_call()

   A procedure named after the C++ call helper of Count.

   :rtype: int
   




.. staticmethod:: count_call_template()

   A procedure named after the C++ call template helper of Count.

   :rtype: int
   




.. staticmethod:: counter([id = ''], [divisor = 1])



   :param str id:
   :param int divisor:
   :rtype: int
   




.. staticmethod:: counter_struct([id = ''])

   Returns a struct whose IntField counts the number of times it has been called,
   so that a stream on it changes on every update.

   :param str id:
   :rtype: :class:`TestStruct`
   




.. staticmethod:: create_circle(name, radius)

   A new circle.

   :param str name:
   :param float radius:
   :rtype: :class:`Circle`
   




.. staticmethod:: create_deprecated_class()

   .. warning:: Deprecated. Use :meth:`create_test_object` instead.

   Create an instance of a deprecated class documentation string.

   :rtype: :class:`DeprecatedClass`
   




.. staticmethod:: create_object(name)

   A new object of the class named Object.

   :param str name: The name of the object.
   :returns: The object.
   :rtype: :class:`Object`
   




.. staticmethod:: create_test_object(value)



   :param str value:
   :rtype: :class:`TestClass`
   




.. staticmethod:: create_triangle(name)

   A new triangle.

   :param str name:
   :rtype: :class:`Triangle`
   




.. attribute:: deprecated_accessors_property

   .. warning:: Deprecated (getter). Use :attr:`string_property` instead.

   .. warning:: Deprecated (setter). Set :attr:`string_property` instead.

   A deprecated property whose setter gives its own reason.

   :Attribute: Can be read or written
   :rtype: int
   




.. staticmethod:: deprecated_procedure(value)

   .. warning:: Deprecated. Use :meth:`float_to_string` instead.

   Deprecated procedure documentation string.

   :param float value:
   :rtype: str
   




.. staticmethod:: deprecated_procedure_no_message(value)

   .. warning:: Deprecated.

   Deprecated procedure with no reason documentation string.

   :param float value:
   :rtype: str
   




.. attribute:: deprecated_property

   .. warning:: Deprecated. Use :attr:`string_property` instead.

   Deprecated property documentation string.

   :Attribute: Can be read or written
   :rtype: str
   




.. attribute:: deprecated_setter_property

   .. warning:: Deprecated (setter). Use :attr:`string_property` instead.

   A property whose setter alone is deprecated.

   :Attribute: Can be read or written
   :rtype: int
   




.. staticmethod:: deprecated_struct_procedure()

   .. warning:: Deprecated. Use :class:`TestStruct` instead.

   Procedure returning a deprecated struct documentation string.

   :rtype: :class:`DeprecatedStruct`
   




.. staticmethod:: describe_shape(shape)

   The description of a shape.

   :param Shape shape:
   :rtype: str
   




.. staticmethod:: dictionary_default([x = {1: False, 2: True}])



   :param dict x:
   :rtype: dict(int, bool)
   




.. staticmethod:: double_special_defaults([nan = float("nan")], [infinity = float("inf")], [negative_infinity = -float("inf")], [maximum = krpc.limits.DOUBLE_MAX], [lowest = krpc.limits.DOUBLE_LOWEST])

   Procedure whose defaults are the special values of double.

   :param float nan:
   :param float infinity:
   :param float negative_infinity:
   :param float maximum:
   :param float lowest:
   :rtype: list(float)
   




.. staticmethod:: double_to_string(value)



   :param float value:
   :rtype: str
   




.. staticmethod:: dump_expression_tree(expression)

   The expression tree of a function, as text.

   :param KRPC.Expression expression:
   :rtype: str
   




.. staticmethod:: echo_branch(value)



   :param TestBranch value:
   :rtype: :class:`TestBranch`
   




.. staticmethod:: echo_dictionary_of_nullable_objects(d)



   :param dict d:
   :rtype: dict(str, :class:`TestClass` or None)
   




.. staticmethod:: echo_grid(value)



   :param TestGrid value:
   :rtype: :class:`TestGrid`
   




.. staticmethod:: echo_list_of_nullable_ints(l)



   :param list l:
   :rtype: list(int or None)
   




.. staticmethod:: echo_list_of_nullable_objects(l)



   :param list l:
   :rtype: list(:class:`TestClass` or None)
   




.. staticmethod:: echo_nested_list_of_nullable_objects(l)



   :param list l:
   :rtype: list(list(:class:`TestClass` or None))
   




.. staticmethod:: echo_nested_nullable_struct(value)



   :param TestNestedNullableStruct value:
   :rtype: :class:`TestNestedNullableStruct`
   




.. staticmethod:: echo_nullable_bool(value)



   :param bool or None value:
   :rtype: bool or None
   




.. staticmethod:: echo_nullable_bytes(value)



   :param bytes or None value:
   :rtype: bytes or None
   




.. staticmethod:: echo_nullable_dictionary(d)



   :param dict or None d:
   :rtype: dict(str, int) or None
   




.. staticmethod:: echo_nullable_double(value)



   :param float or None value:
   :rtype: float or None
   




.. staticmethod:: echo_nullable_enum(x)



   :param TestEnum or None x:
   :rtype: :class:`TestEnum` or None
   




.. staticmethod:: echo_nullable_flags(x)



   :param TestFlags or None x:
   :rtype: :class:`TestFlags` or None
   




.. staticmethod:: echo_nullable_float(value)



   :param float or None value:
   :rtype: float or None
   




.. staticmethod:: echo_nullable_int(value)

   Returns the given value.

   :param int or None value: The value, or ``None``.
   :returns: The value.
   :rtype: int or None
   




.. staticmethod:: echo_nullable_list(l)



   :param list or None l:
   :rtype: list(int) or None
   




.. staticmethod:: echo_nullable_long(value)



   :param int or None value:
   :rtype: int or None
   




.. staticmethod:: echo_nullable_set(h)



   :param set or None h:
   :rtype: set(int) or None
   




.. staticmethod:: echo_nullable_string(value)



   :param str or None value:
   :rtype: str or None
   




.. staticmethod:: echo_nullable_tuple(t)



   :param tuple or None t:
   :rtype: tuple(int, int) or None
   




.. staticmethod:: echo_nullable_uint(value)



   :param int or None value:
   :rtype: int or None
   




.. staticmethod:: echo_nullable_ulong(value)



   :param int or None value:
   :rtype: int or None
   




.. staticmethod:: echo_shape(shape)

   Returns the shape it is given, as a shape.

   :param Shape shape:
   :rtype: :class:`Shape`
   




.. staticmethod:: echo_shapes(shapes)

   Returns the shapes it is given, as shapes.

   :param list shapes:
   :rtype: list(:class:`Shape`)
   




.. staticmethod:: echo_string_set(h)



   :param set h:
   :rtype: set(str)
   




.. staticmethod:: echo_test_object(value)



   :param TestClass or None value:
   :rtype: :class:`TestClass` or None
   




.. staticmethod:: echo_tree(value)



   :param TestTree value:
   :rtype: :class:`TestTree`
   




.. staticmethod:: echo_tuple_with_a_nullable_object(t)



   :param tuple t:
   :rtype: tuple(int, :class:`TestClass` or None)
   




.. staticmethod:: empty_list_default([x = []])



   :param list x:
   :rtype: list(str)
   




.. staticmethod:: enum_default([x = TestEnum.value_c])



   :param TestEnum x:
   :rtype: :class:`TestEnum`
   




.. staticmethod:: enum_echo(x)



   :param TestEnum x:
   :rtype: :class:`TestEnum`
   




.. staticmethod:: enum_list_default([x = [TestEnum.value_b, TestEnum.value_c]])



   :param list x:
   :rtype: list(:class:`TestEnum`)
   




.. staticmethod:: enum_to_string(x)



   :param TestEnum x:
   :rtype: str
   




.. staticmethod:: flags_default([x = TestFlags.value_a | TestFlags.value_c])



   :param TestFlags x:
   :rtype: :class:`TestFlags`
   




.. staticmethod:: flags_echo(x)



   :param TestFlags x:
   :rtype: :class:`TestFlags`
   




.. staticmethod:: flags_list_echo(x)



   :param list x:
   :rtype: list(:class:`TestFlags`)
   




.. staticmethod:: flags_struct_echo(x)



   :param TestFlagsStruct x:
   :rtype: :class:`TestFlagsStruct`
   




.. staticmethod:: flags_to_int(x)



   :param TestFlags x:
   :rtype: int
   




.. staticmethod:: float_special_defaults([nan = float("nan")], [infinity = float("inf")], [negative_infinity = -float("inf")], [maximum = krpc.limits.FLOAT_MAX], [lowest = krpc.limits.FLOAT_LOWEST], [fraction = 0.1], [whole = 10.0])

   Procedure whose defaults are the special values of float, plus a finite fraction
   that no float can hold exactly and a whole number.

   :param float nan:
   :param float infinity:
   :param float negative_infinity:
   :param float maximum:
   :param float lowest:
   :param float fraction:
   :param float whole:
   :rtype: list(float)
   




.. staticmethod:: float_to_string(value)

   Procedure documentation string.

   :param float value:
   :rtype: str
   




.. staticmethod:: hex_string_to_bytes(value)



   :param str value:
   :rtype: bytes
   




.. staticmethod:: increment_dictionary(d)



   :param dict d:
   :rtype: dict(str, int)
   




.. staticmethod:: increment_list(l)



   :param list l:
   :rtype: list(int)
   




.. staticmethod:: increment_list_of_structs(l)



   :param list l:
   :rtype: list(:class:`TestStruct`)
   




.. staticmethod:: increment_nested_collection(d)



   :param dict d:
   :rtype: dict(str, list(int))
   




.. staticmethod:: increment_set(h)



   :param set h:
   :rtype: set(int)
   




.. staticmethod:: increment_tuple(t)



   :param tuple t:
   :rtype: tuple(int, int)
   




.. staticmethod:: int32_special_defaults([maximum = krpc.limits.SINT32_MAX], [minimum = krpc.limits.SINT32_MIN])

   Procedure whose defaults are the extremes of int.

   :param int maximum:
   :param int minimum:
   :rtype: list(int)
   




.. staticmethod:: int32_to_string(value)



   :param int value:
   :rtype: str
   




.. staticmethod:: int64_special_defaults([maximum = krpc.limits.SINT64_MAX], [minimum = krpc.limits.SINT64_MIN])

   Procedure whose defaults are the extremes of long.

   :param int maximum:
   :param int minimum:
   :rtype: list(int)
   




.. staticmethod:: int64_to_string(value)



   :param int value:
   :rtype: str
   




.. staticmethod:: int_to_flags(x)



   :param int x:
   :rtype: :class:`TestFlags`
   




.. staticmethod:: int_to_sparse_enum(x)



   :param int x:
   :rtype: :class:`SparseEnum`
   




.. staticmethod:: join_with_at_sign(first_value, from)

   Returns *first_value* and *from* joined by an at
   sign, e.g. ``name@host``. The parameter names are:

   * a name in camel case, and
   * a name that is a keyword in some languages.

   :param str first_value: The string before the at sign.
   :param str from: The string after the at sign.
   :returns: The strings joined.
   :rtype: str
   




.. attribute:: level

   A property whose C++ helpers are named as the procedures declared after it.

   :Attribute: Can be read or written
   :rtype: int
   




.. staticmethod:: level_call()

   A procedure named after the C++ call helper of the getter of Level.

   :rtype: int
   




.. staticmethod:: list_default([x = [1, 2, 3]])



   :param list x:
   :rtype: list(int)
   




.. staticmethod:: nested_struct_echo(x)



   :param TestNestedStruct x:
   :rtype: :class:`TestNestedStruct`
   




.. staticmethod:: not_nullable_object(value)



   :param TestClass value:
   :rtype: :class:`TestClass`
   




.. attribute:: not_streamable_getter_property

   A property whose getter alone a stream cannot call.

   :Attribute: Can be read or written
   :rtype: int
   
   :Streamable: Not when getting it




.. staticmethod:: not_streamable_procedure()

   A procedure that a stream cannot call.

   :rtype: int
   
   :Streamable: No




.. staticmethod:: null_default([obj = None])



   :param TestClass or None obj:
   :rtype: str
   




.. attribute:: nullable_object



   :Attribute: Can be read or written
   :rtype: :class:`TestClass` or None
   




.. staticmethod:: nullable_struct_echo(x)



   :param TestNullableStruct x:
   :rtype: :class:`TestNullableStruct`
   




.. attribute:: object_property

   A property holding an object.

   :Attribute: Can be read or written
   :returns: The object, or ``None``.
   :rtype: :class:`TestClass` or None
   




.. staticmethod:: on_timer(milliseconds, [repeats = 1])



   :param int milliseconds:
   :param int repeats:
   :rtype: :class:`krpc.event.Event`
   
   :Streamable: No




.. staticmethod:: optional_arguments(x, [y = 'foo'], [z = 'bar'], [obj = None])



   :param str x:
   :param str y:
   :param str z:
   :param TestClass or None obj:
   :rtype: str
   




.. staticmethod:: partly_deprecated_struct_procedure()

   Procedure returning a partly deprecated struct documentation string.

   :rtype: :class:`PartlyDeprecatedStruct`
   




.. staticmethod:: remove_event_after(milliseconds)



   :param int milliseconds:
   :rtype: :class:`krpc.event.Event`
   
   :Streamable: No




.. staticmethod:: remove_test_object(value)



   :param TestClass value:
   




.. staticmethod:: reset_custom_exception_later()



   




.. staticmethod:: reset_invalid_operation_exception_later()



   




.. staticmethod:: return_null_when_not_allowed()



   :rtype: :class:`TestClass`
   




.. staticmethod:: scalar_default([x = 42])



   :param int x:
   :rtype: int
   




.. staticmethod:: service()

   A procedure named Service, as the C# client names the class of a service.

   :rtype: int
   




.. staticmethod:: set_default([x = {1, 2, 3}])



   :param set x:
   :rtype: set(int)
   




.. staticmethod:: set_level_call()

   A procedure named after the C++ call helper of the setter of Level.

   :rtype: int
   




.. attribute:: setter_operation_property

   A property whose setter is an operation.

   :Attribute: Can be read or written
   :rtype: int
   
   :Multi-Tick: Setting it may take more than one game update to complete.




.. staticmethod:: some_game_scenes_procedure()

   A procedure available in some game scenes.

   :Game Scenes: Space Center, Flight





.. staticmethod:: sparse_enum_to_int(x)



   :param SparseEnum x:
   :rtype: int
   




.. staticmethod:: string_default([x = 'foo'])



   :param str x:
   :rtype: str
   




.. attribute:: string_property

   Property documentation string.

   :Attribute: Can be read or written
   :rtype: str
   




.. attribute:: string_property_private_get



   :Attribute: Write-only, cannot be read
   :rtype: str
   




.. attribute:: string_property_private_set



   :Attribute: Read-only, cannot be set
   :rtype: str
   




.. staticmethod:: string_to_bool(value)



   :param str value:
   :rtype: bool
   




.. staticmethod:: string_to_double(value)



   :param str value:
   :rtype: float
   




.. staticmethod:: string_to_enum(value)



   :param str value:
   :rtype: :class:`TestEnum`
   




.. staticmethod:: string_to_float(value)



   :param str value:
   :rtype: float
   




.. staticmethod:: string_to_int32(value)



   :param str value:
   :rtype: int
   




.. staticmethod:: string_to_int64(value)



   :param str value:
   :rtype: int
   




.. staticmethod:: string_to_uint32(value)



   :param str value:
   :rtype: int
   




.. staticmethod:: string_to_uint64(value)



   :param str value:
   :rtype: int
   




.. staticmethod:: struct_default([x = TestStruct(42, 'alpha', TestEnum.value_b, [1, 2, 3])])



   :param TestStruct x:
   :rtype: :class:`TestStruct`
   




.. staticmethod:: struct_echo(x)



   :param TestStruct x:
   :rtype: :class:`TestStruct`
   




.. staticmethod:: struct_echo_nullable(x)



   :param TestStruct or None x:
   :rtype: :class:`TestStruct` or None
   




.. staticmethod:: swap_object_tuple(t)



   :param tuple t:
   :rtype: tuple(:class:`TestClass`, :class:`TestClass`)
   




.. staticmethod:: throw_argument_exception()



   :rtype: int
   




.. staticmethod:: throw_argument_null_exception(foo)



   :param str foo:
   :rtype: int
   




.. staticmethod:: throw_argument_out_of_range_exception(foo)



   :param int foo:
   :rtype: int
   




.. staticmethod:: throw_custom_exception()

   Throws a :class:`CustomException`.

   :rtype: int
   

   .. note::

      Links to each kind of member: :mod:`TestService`, :class:`TestClass`,
      :class:`TestEnum`, :class:`TestStruct`, :class:`KRPC.InvalidOperationException`,
      :meth:`float_to_string`, :attr:`string_property`,
      :attr:`string_property_private_get`, :meth:`TestClass.float_to_string`,
      :meth:`TestClass.static_method`, :attr:`TestClass.int_property`,
      :attr:`TestClass.string_property_private_get`, :attr:`TestEnum.value_a` and
      :attr:`TestStruct.int_field`.




.. staticmethod:: throw_custom_exception_after_yielding(yields)

   Throws a :class:`CustomException` after waiting the given number of updates.

   :param int yields:
   :rtype: int
   
   :Multi-Tick: May take more than one game update to complete.




.. staticmethod:: throw_custom_exception_later()



   :rtype: int
   




.. staticmethod:: throw_invalid_operation_exception()



   :rtype: int
   




.. staticmethod:: throw_invalid_operation_exception_later()



   :rtype: int
   




.. staticmethod:: throw_mapped_exception(name)

   Throws the system exception of the given name, which the server maps to the KRPC
   exception of that name.

   :param str name:
   :rtype: int
   




.. staticmethod:: tuple_default([x = (1, False)])



   :param tuple x:
   :rtype: tuple(int, bool)
   




.. staticmethod:: uint32_to_string(value)



   :param int value:
   :rtype: str
   




.. staticmethod:: uint64_to_string(value)



   :param int value:
   :rtype: str
   




.. staticmethod:: uint32_special_defaults([maximum = krpc.limits.UINT32_MAX])

   Procedure whose default is the largest uint.

   :param int maximum:
   :rtype: list(int)
   




.. staticmethod:: uint64_special_defaults([maximum = krpc.limits.UINT64_MAX])

   Procedure whose default is the largest ulong.

   :param int maximum:
   :rtype: list(int)
   





.. class:: Bound

   A class named after the class a class with static methods nests.

   .. staticmethod:: make()

      A static method, which gives the class its nested class of static methods.

      :rtype: int
   



.. class:: ByteString

   A class named ByteString.



.. class:: Circle

   A class derived from :class:`Shape`.

   | Base class: :class:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`Shape`: :meth:`~Shape.area_call`, :meth:`~Shape.describe`, :attr:`~Shape.name`

   .. method:: area()

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.

      :rtype: float
   

   .. method:: describe_call()

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.

      :rtype: str
   

   .. attribute:: radius

      The radius of the circle.

      :Attribute: Can be read or written
      :rtype: float
   

   .. staticmethod:: unit(name)

      A new circle with a radius of one.

      :param str name: The name of the circle.
      :rtype: :class:`Circle`
   



.. class:: ClassBase

   A class named ClassBase.



.. class:: Client

   A class named Client.



.. class:: ClientService

   A class named after the alias of the service in the generated JavaScript.



.. class:: Connection

   A class named Connection.



.. class:: DeprecatedClass

   .. warning:: Deprecated. Use :class:`TestClass` instead.

   Deprecated class documentation string.

   .. method:: deprecated_method()

      .. warning:: Deprecated. Use :meth:`TestClass.get_value` instead.

      Deprecated method documentation string.

      :rtype: str
   

   .. method:: inherited_method()

      Method with no deprecation of its own documentation string.

      :rtype: str
   

   .. attribute:: inherited_property

      Property with no deprecation of its own documentation string.

      :Attribute: Can be read or written
      :rtype: str
   

   .. staticmethod:: inherited_static_method()

      Static method with no deprecation of its own documentation string.

      :rtype: str
   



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

   .. staticmethod:: bind()

      A static method named after the method that binds the static methods of a class
      to a connection.

      :rtype: int
   

   .. method:: bound()

      A method named after the class that holds the bound static methods of a class.

      :rtype: int
   

   .. method:: class_of()

      A method named after a method of a Penlight class.

      :rtype: int
   

   .. staticmethod:: create()

      A static method whose C++ call helper is named as the static method declared after it.

      :rtype: int
   

   .. staticmethod:: create_call()

      A static method named after the C++ call helper of Create.

      :rtype: int
   

   .. method:: float()

      A method named after a Python builtin.

      :rtype: int
   

   .. method:: hash_code()

      A method named after a method of java.lang.Object.

      :rtype: int
   

   .. method:: instance_parameters(client, connection, instance, return_value, return_value_is_null, null, krpc, java, com, org, nameof, self, cls, invoke, procedure_call)

      A method with parameters named after names in the generated code.

      :param int client:
      :param int connection:
      :param int instance:
      :param int return_value:
      :param int return_value_is_null:
      :param int null:
      :param int krpc:
      :param int java:
      :param int com:
      :param int org:
      :param int nameof:
      :param int self:
      :param int cls:
      :param int invoke:
      :param int procedure_call:
      :rtype: int
   

   .. method:: krpc()

      A method named after the Python client package.

      :rtype: int
   

   .. staticmethod:: make_struct(bound)

      A structure with the given value in its field named Bound.

      :param int bound: The value.
      :rtype: :class:`NamesStruct`
   

   .. staticmethod:: parameters(client, connection, instance, return_value, return_value_is_null, null, krpc, java, com, org, nameof, self, cls, invoke, procedure_call)

      A static method with parameters named after names in the generated code.

      :param int client:
      :param int connection:
      :param int instance:
      :param int return_value:
      :param int return_value_is_null:
      :param int null:
      :param int krpc:
      :param int java:
      :param int com:
      :param int org:
      :param int nameof:
      :param int self:
      :param int cls:
      :param int invoke:
      :param int procedure_call:
      :rtype: int
   

   .. attribute:: property

      A property named after a Python builtin.

      :Attribute: Can be read or written
      :rtype: int
   

   .. method:: set_size_call()

      A method named after the C++ call helper of the setter of Size.

      :rtype: int
   

   .. attribute:: size

      A property whose C++ helpers are named as the methods declared after it.

      :Attribute: Can be read or written
      :rtype: int
   

   .. method:: size_call()

      A method named after the C++ call helper of the getter of Size.

      :rtype: int
   

   .. method:: to_string(value)

      A method named after a method of java.lang.Object.

      :param int value:
      :rtype: str
   

   .. method:: total()

      A method whose C++ helpers are named as the methods declared after it.

      :rtype: int
   

   .. method:: total_call()

      A method named after the C++ call helper of Total.

      :rtype: int
   

   .. method:: total_call_template()

      A method named after the C++ call template helper of Total.

      :rtype: int
   

   .. staticmethod:: uint_64t()

      A method named after a C++ integer type.

      :rtype: int
   

   .. attribute:: value

      A property declared after the property named Property.

      :Attribute: Can be read or written
      :rtype: int
   

   .. method:: with_defaults([x = float("nan")], [y = krpc.limits.SINT32_MAX])

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :param float x:
      :param int y:
      :rtype: float
   



.. class:: None_

   A class named after a keyword of Python.



.. class:: Object

   A class named Object.

   .. attribute:: name

      The name of the object.

      :Attribute: Read-only, cannot be set
      :rtype: str
   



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

   | Derived classes: :class:`Circle`, :class:`Triangle`

   .. method:: area_call()

      A method named after the C++ call helper of :meth:`Circle.area`.

      :rtype: float
   

   .. method:: describe()

      A description of the shape.

      :rtype: str
   

   .. staticmethod:: kind_of(shape)

      The kind of a shape.

      :param Shape shape: The shape.
      :rtype: str
   

   .. attribute:: name

      The name of the shape.

      :Attribute: Can be read or written
      :rtype: str
   



.. class:: Stream

   A class named Stream.



.. class:: String

   A class named String.



.. class:: TestClass

   Class documentation string.

   .. method:: echo_nullable_object(value)



      :param TestClass or None value:
      :rtype: :class:`TestClass` or None
   

   .. method:: float_to_string(x)



      :param float x:
      :rtype: str
   

   .. method:: get_value()

      Method documentation string.

      :rtype: str
   

   .. attribute:: int_property

      Property documentation string.

      :Attribute: Can be read or written
      :rtype: int
   

   .. attribute:: object_property

      A property of the object, holding another object.

      :Attribute: Can be read or written
      :returns: The other object, or ``None``.
      :rtype: :class:`TestClass` or None
   

   .. method:: object_to_string(other)



      :param TestClass or None other:
      :rtype: str
   

   .. method:: optional_arguments(x, [y = 'foo'], [z = 'bar'], [obj = None])



      :param str x:
      :param str y:
      :param str z:
      :param TestClass or None obj:
      :rtype: str
   

   .. staticmethod:: static_method([a = ''], [b = ''])

      Returns static followed by *a* and *b*.

      :param str a: The first string.
      :param str b: The second string.
      :returns: The strings joined.
      :rtype: str
   

   .. staticmethod:: static_nullable_object(value)



      :param TestClass or None value:
      :rtype: :class:`TestClass` or None
   

   .. staticmethod:: static_optional_arguments(x, [y = 'foo'], [z = 'bar'], [obj = None])



      :param str x:
      :param str y:
      :param str z:
      :param TestClass or None obj:
      :rtype: str
   

   .. attribute:: string_property_private_get



      :Attribute: Write-only, cannot be read
      :rtype: str
   

   .. attribute:: string_property_private_set



      :Attribute: Read-only, cannot be set
      :rtype: str
   



.. class:: TestServiceConnection_

   A class named after the connection type of the generated Python module.



.. class:: Triangle

   A second class derived from :class:`Shape`.

   | Base class: :class:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`Shape`: :meth:`~Shape.area_call`, :meth:`~Shape.describe`, :attr:`~Shape.name`



.. class:: Tuple

   A class named Tuple.



.. class:: TypeSpecs

   A class named TypeSpecs.



.. class:: UInt64

   A class named UInt64.



.. class:: DeprecatedEnum

   .. warning:: Deprecated. Use :class:`TestEnum` instead.

   Deprecated enum documentation string.


   .. data:: value_a

      Deprecated enum ValueA documentation string.


   .. data:: value_b

      .. warning:: Deprecated. Use :attr:`DeprecatedEnum.value_a` instead.

      Deprecated enum ValueB documentation string.



.. class:: NamesEnum

   An enumeration whose values are named after names in the generated code.


   .. data:: mro_

      A value named after the method of a Python class that Enum reserves.


   .. data:: to_string

      A value named after a member of a JavaScript object.



.. class:: PartlyDeprecatedEnum

   Partly deprecated enum documentation string.


   .. data:: value_a

      Partly deprecated enum ValueA documentation string.


   .. data:: value_b

      .. warning:: Deprecated. Use :attr:`PartlyDeprecatedEnum.value_a` instead.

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

   A flags enumeration. :std:ref:`python-client-flags` shows how to combine its values.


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



.. class:: DeprecatedStruct(value, old_value)

   .. warning:: Deprecated. Use :class:`TestStruct` instead.

   Deprecated struct documentation string.


   .. attribute:: value

      Deprecated struct Value documentation string.

      :rtype: int

   .. attribute:: old_value

      .. warning:: Deprecated. Use :attr:`DeprecatedStruct.value` instead.

      Deprecated struct OldValue documentation string.

      :rtype: int


.. class:: NamesStruct(other, result, java, krpc, class_, bound)

   A structure whose fields are named after names in the generated code.


   .. attribute:: other

      A value.

      :rtype: int

   .. attribute:: result

      A value.

      :rtype: int

   .. attribute:: java

      A value.

      :rtype: int

   .. attribute:: krpc

      A value.

      :rtype: int

   .. attribute:: class_

      A value.

      :rtype: int

   .. attribute:: bound

      A value named after the class of static methods bound to a connection.

      :rtype: int


.. class:: PartlyDeprecatedStruct(value, old_value)

   Partly deprecated struct documentation string.


   .. attribute:: value

      Partly deprecated struct Value documentation string.

      :rtype: int

   .. attribute:: old_value

      .. warning:: Deprecated. Use :attr:`PartlyDeprecatedStruct.value` instead.

      Partly deprecated struct OldValue documentation string.

      :rtype: int


.. class:: TestBranch(name, leaves)

   A branch, which holds its leaves.


   .. attribute:: name



      :rtype: str

   .. attribute:: leaves



      :rtype: list(:class:`TestLeaf`)


.. class:: TestFlagsStruct(flags_field)

   Flags struct documentation string.


   .. attribute:: flags_field



      :rtype: :class:`TestFlags`


.. class:: TestGrid(name, cells)

   A grid of cells, each of which is a grid.


   .. attribute:: name



      :rtype: str

   .. attribute:: cells



      :rtype: list(list(:class:`TestGrid`))


.. class:: TestLeaf(value, branch)

   A leaf, which holds a branch.


   .. attribute:: value



      :rtype: int

   .. attribute:: branch



      :rtype: :class:`TestBranch`


.. class:: TestNestedNullableStruct(list_field, string_field)

   Nested nullable struct documentation string.


   .. attribute:: list_field



      :rtype: list(:class:`TestClass` or None)

   .. attribute:: string_field



      :rtype: str


.. class:: TestNestedStruct(struct_field, object_field, string_field)

   Nested struct documentation string.


   .. attribute:: struct_field



      :rtype: :class:`TestStruct`

   .. attribute:: object_field



      :rtype: :class:`TestClass`

   .. attribute:: string_field



      :rtype: str


.. class:: TestNullableStruct(int_field, nullable_int_field, nullable_enum_field, nullable_string_field, nullable_object_field)

   Nullable struct documentation string.


   .. attribute:: int_field



      :rtype: int

   .. attribute:: nullable_int_field



      :rtype: int or None

   .. attribute:: nullable_enum_field



      :rtype: :class:`TestEnum` or None

   .. attribute:: nullable_string_field



      :rtype: str or None

   .. attribute:: nullable_object_field



      :rtype: :class:`TestClass` or None


.. class:: TestStruct(int_field, string_field, enum_field, list_field)

   Struct documentation string.


   .. attribute:: int_field

      Struct IntField documentation string.

      :rtype: int

   .. attribute:: string_field



      :rtype: str

   .. attribute:: enum_field



      :rtype: :class:`TestEnum`

   .. attribute:: list_field



      :rtype: list(int)


.. class:: TestTree(value, children)

   A node of a tree, which holds its children.


   .. attribute:: value



      :rtype: int

   .. attribute:: children



      :rtype: list(:class:`TestTree`)


.. class:: CustomException



   A subclass of :class:`krpc.error.ServerError`.



.. class:: DeprecatedException

   .. warning:: Deprecated. Use :class:`CustomException` instead.

   Deprecated exception documentation string.

   A subclass of :class:`krpc.error.ServerError`.



.. class:: RuntimeError

   An exception named RuntimeError.

   A subclass of :class:`krpc.error.ServerError`.
