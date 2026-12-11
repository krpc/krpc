.. default-domain:: cpp
.. highlight:: cpp

.. namespace:: krpc::services::TestService


.. namespace:: krpc::services
.. class:: TestService : public krpc::RemoteService

   Service documentation string.

   .. function:: TestService(krpc::Connection& connection)

      Construct an instance of this service.

   .. function:: int32_t accessor_game_scenes_property()
   .. function:: void set_accessor_game_scenes_property(int32_t value)

      A property whose getter is available in fewer game scenes than its setter.

      :Game Scenes: getter: Flight; setter: All

   .. function:: std::string add_multiple_values(float x, int32_t y, int64_t z)



      :Parameters:





   

   .. function:: std::map<std::string, TestClass> add_to_object_dictionary(std::map<std::string, TestClass> d, std::string key)



      :Parameters:




   

   .. function:: std::vector<TestClass> add_to_object_list(std::vector<TestClass> l, std::string value)



      :Parameters:




   

   .. function:: std::set<TestClass> add_to_object_set(std::set<TestClass> h, std::string value)



      :Parameters:




   

   .. function:: int32_t blocking_procedure(int32_t n, int32_t sum = 0)



      :Parameters:




   
      :Multi-Tick: May take more than one game update to complete.

   .. function:: std::string bool_to_string(bool value)



      :Parameters:



   

   .. function:: std::string bytes_default(std::string x = std::string("\xca\xfe", 2))



      :Parameters:



   

   .. function:: std::string bytes_to_hex_string(std::string value)



      :Parameters:



   

   .. function:: int32_t count()

      A procedure whose C++ helpers are named as the procedures declared after it.


   

   .. function:: int32_t count_call()

      A procedure named after the C++ call helper of Count.


   

   .. function:: int32_t count_call_template()

      A procedure named after the C++ call template helper of Count.


   

   .. function:: int32_t counter(std::string id = "", int32_t divisor = 1)



      :Parameters:




   

   .. function:: TestStruct counter_struct(std::string id = "")

      Returns a struct whose IntField counts the number of times it has been called,
      so that a stream on it changes on every update.

      :Parameters:



   

   .. function:: Circle create_circle(std::string name, double radius)

      A new circle.

      :Parameters:




   

   .. function:: DeprecatedClass create_deprecated_class()

      .. warning:: Deprecated. Use :func:`create_test_object` instead.

      Create an instance of a deprecated class documentation string.


   

   .. function:: Object create_object(std::string name)

      A new object of the class named Object.

      :Parameters:

       * **name** -- The name of the object.

      :returns: The object.
   

   .. function:: TestClass create_test_object(std::string value)



      :Parameters:



   

   .. function:: Triangle create_triangle(std::string name)

      A new triangle.

      :Parameters:



   

   .. function:: int32_t deprecated_accessors_property()
   .. function:: void set_deprecated_accessors_property(int32_t value)

      .. warning:: Deprecated (getter). Use :func:`string_property` instead.

      .. warning:: Deprecated (setter). Set :func:`string_property` instead.

      A deprecated property whose setter gives its own reason.

   

   .. function:: std::string deprecated_procedure(float value)

      .. warning:: Deprecated. Use :func:`float_to_string` instead.

      Deprecated procedure documentation string.

      :Parameters:



   

   .. function:: std::string deprecated_procedure_no_message(float value)

      .. warning:: Deprecated.

      Deprecated procedure with no reason documentation string.

      :Parameters:



   

   .. function:: std::string deprecated_property()
   .. function:: void set_deprecated_property(std::string value)

      .. warning:: Deprecated. Use :func:`string_property` instead.

      Deprecated property documentation string.

   

   .. function:: int32_t deprecated_setter_property()
   .. function:: void set_deprecated_setter_property(int32_t value)

      .. warning:: Deprecated (setter). Use :func:`string_property` instead.

      A property whose setter alone is deprecated.

   

   .. function:: DeprecatedStruct deprecated_struct_procedure()

      .. warning:: Deprecated. Use :struct:`TestStruct` instead.

      Procedure returning a deprecated struct documentation string.


   

   .. function:: std::string describe_shape(Shape shape)

      The description of a shape.

      :Parameters:



   

   .. function:: std::map<int32_t, bool> dictionary_default(std::map<int32_t, bool> x = std::map<int32_t, bool>{{1, false}, {2, true}})



      :Parameters:



   

   .. function:: std::vector<double> double_special_defaults(double nan = std::numeric_limits<double>::quiet_NaN(), double infinity = std::numeric_limits<double>::infinity(), double negative_infinity = -std::numeric_limits<double>::infinity(), double maximum = (std::numeric_limits<double>::max)(), double lowest = std::numeric_limits<double>::lowest())

      Procedure whose defaults are the special values of double.

      :Parameters:







   

   .. function:: std::string double_to_string(double value)



      :Parameters:



   

   .. function:: std::string dump_expression_tree(KRPC::Expression expression)

      The expression tree of a function, as text.

      :Parameters:



   

   .. function:: TestBranch echo_branch(TestBranch value)



      :Parameters:



   

   .. function:: std::map<std::string, std::optional<TestClass>> echo_dictionary_of_nullable_objects(std::map<std::string, std::optional<TestClass>> d)



      :Parameters:



   

   .. function:: TestGrid echo_grid(TestGrid value)



      :Parameters:



   

   .. function:: std::vector<std::optional<int32_t>> echo_list_of_nullable_ints(std::vector<std::optional<int32_t>> l)



      :Parameters:



   

   .. function:: std::vector<std::optional<TestClass>> echo_list_of_nullable_objects(std::vector<std::optional<TestClass>> l)



      :Parameters:



   

   .. function:: std::vector<std::vector<std::optional<TestClass>>> echo_nested_list_of_nullable_objects(std::vector<std::vector<std::optional<TestClass>>> l)



      :Parameters:



   

   .. function:: TestNestedNullableStruct echo_nested_nullable_struct(TestNestedNullableStruct value)



      :Parameters:



   

   .. function:: std::optional<bool> echo_nullable_bool(std::optional<bool> value)



      :Parameters:



   

   .. function:: std::optional<std::string> echo_nullable_bytes(std::optional<std::string> value)



      :Parameters:



   

   .. function:: std::optional<std::map<std::string, int32_t>> echo_nullable_dictionary(std::optional<std::map<std::string, int32_t>> d)



      :Parameters:



   

   .. function:: std::optional<double> echo_nullable_double(std::optional<double> value)



      :Parameters:



   

   .. function:: std::optional<TestEnum> echo_nullable_enum(std::optional<TestEnum> x)



      :Parameters:



   

   .. function:: std::optional<TestFlags> echo_nullable_flags(std::optional<TestFlags> x)



      :Parameters:



   

   .. function:: std::optional<float> echo_nullable_float(std::optional<float> value)



      :Parameters:



   

   .. function:: std::optional<int32_t> echo_nullable_int(std::optional<int32_t> value)

      Returns the given value.

      :Parameters:

       * **value** -- The value, or ``NULL``.

      :returns: The value.
   

   .. function:: std::optional<std::vector<int32_t>> echo_nullable_list(std::optional<std::vector<int32_t>> l)



      :Parameters:



   

   .. function:: std::optional<int64_t> echo_nullable_long(std::optional<int64_t> value)



      :Parameters:



   

   .. function:: std::optional<std::set<int32_t>> echo_nullable_set(std::optional<std::set<int32_t>> h)



      :Parameters:



   

   .. function:: std::optional<std::string> echo_nullable_string(std::optional<std::string> value)



      :Parameters:



   

   .. function:: std::optional<std::tuple<int32_t, int64_t>> echo_nullable_tuple(std::optional<std::tuple<int32_t, int64_t>> t)



      :Parameters:



   

   .. function:: std::optional<uint32_t> echo_nullable_uint(std::optional<uint32_t> value)



      :Parameters:



   

   .. function:: std::optional<uint64_t> echo_nullable_ulong(std::optional<uint64_t> value)



      :Parameters:



   

   .. function:: Shape echo_shape(Shape shape)

      Returns the shape it is given, as a shape.

      :Parameters:



   

   .. function:: std::vector<Shape> echo_shapes(std::vector<Shape> shapes)

      Returns the shapes it is given, as shapes.

      :Parameters:



   

   .. function:: std::set<std::string> echo_string_set(std::set<std::string> h)



      :Parameters:



   

   .. function:: std::optional<TestClass> echo_test_object(std::optional<TestClass> value)



      :Parameters:



   

   .. function:: TestTree echo_tree(TestTree value)



      :Parameters:



   

   .. function:: std::tuple<int32_t, std::optional<TestClass>> echo_tuple_with_a_nullable_object(std::tuple<int32_t, std::optional<TestClass>> t)



      :Parameters:



   

   .. function:: std::vector<std::string> empty_list_default(std::vector<std::string> x = std::vector<std::string>{})



      :Parameters:



   

   .. function:: TestEnum enum_default(TestEnum x = TestEnum::value_c)



      :Parameters:



   

   .. function:: TestEnum enum_echo(TestEnum x)



      :Parameters:



   

   .. function:: std::vector<TestEnum> enum_list_default(std::vector<TestEnum> x = std::vector<TestEnum>{TestEnum::value_b, TestEnum::value_c})



      :Parameters:



   

   .. function:: std::string enum_to_string(TestEnum x)



      :Parameters:



   

   .. function:: TestFlags flags_default(TestFlags x = TestFlags::value_a | TestFlags::value_c)



      :Parameters:



   

   .. function:: TestFlags flags_echo(TestFlags x)



      :Parameters:



   

   .. function:: std::vector<TestFlags> flags_list_echo(std::vector<TestFlags> x)



      :Parameters:



   

   .. function:: TestFlagsStruct flags_struct_echo(TestFlagsStruct x)



      :Parameters:



   

   .. function:: int32_t flags_to_int(TestFlags x)



      :Parameters:



   

   .. function:: std::vector<float> float_special_defaults(float nan = std::numeric_limits<float>::quiet_NaN(), float infinity = std::numeric_limits<float>::infinity(), float negative_infinity = -std::numeric_limits<float>::infinity(), float maximum = (std::numeric_limits<float>::max)(), float lowest = std::numeric_limits<float>::lowest(), float fraction = 0.1f, float whole = 10.0f)

      Procedure whose defaults are the special values of float, plus a finite fraction
      that no float can hold exactly and a whole number.

      :Parameters:









   

   .. function:: std::string float_to_string(float value)

      Procedure documentation string.

      :Parameters:



   

   .. function:: std::string hex_string_to_bytes(std::string value)



      :Parameters:



   

   .. function:: std::map<std::string, int32_t> increment_dictionary(std::map<std::string, int32_t> d)



      :Parameters:



   

   .. function:: std::vector<int32_t> increment_list(std::vector<int32_t> l)



      :Parameters:



   

   .. function:: std::vector<TestStruct> increment_list_of_structs(std::vector<TestStruct> l)



      :Parameters:



   

   .. function:: std::map<std::string, std::vector<int32_t>> increment_nested_collection(std::map<std::string, std::vector<int32_t>> d)



      :Parameters:



   

   .. function:: std::set<int32_t> increment_set(std::set<int32_t> h)



      :Parameters:



   

   .. function:: std::tuple<int32_t, int64_t> increment_tuple(std::tuple<int32_t, int64_t> t)



      :Parameters:



   

   .. function:: std::vector<int32_t> int32_special_defaults(int32_t maximum = (std::numeric_limits<int32_t>::max)(), int32_t minimum = (std::numeric_limits<int32_t>::min)())

      Procedure whose defaults are the extremes of int.

      :Parameters:




   

   .. function:: std::string int32_to_string(int32_t value)



      :Parameters:



   

   .. function:: std::vector<int64_t> int64_special_defaults(int64_t maximum = (std::numeric_limits<int64_t>::max)(), int64_t minimum = (std::numeric_limits<int64_t>::min)())

      Procedure whose defaults are the extremes of long.

      :Parameters:




   

   .. function:: std::string int64_to_string(int64_t value)



      :Parameters:



   

   .. function:: TestFlags int_to_flags(int32_t x)



      :Parameters:



   

   .. function:: SparseEnum int_to_sparse_enum(int32_t x)



      :Parameters:



   

   .. function:: std::string join_with_at_sign(std::string first_value, std::string from)

      Returns *first_value* and *from* joined by an at
      sign, e.g. ``name@host``. The parameter names are:

      * a name in camel case, and
      * a name that is a keyword in some languages.

      :Parameters:

       * **first_value** -- The string before the at sign.
       * **from** -- The string after the at sign.

      :returns: The strings joined.
   

   .. function:: int32_t level()
   .. function:: void set_level(int32_t value)

      A property whose C++ helpers are named as the procedures declared after it.

   

   .. function:: int32_t level_call()

      A procedure named after the C++ call helper of the getter of Level.


   

   .. function:: std::vector<int32_t> list_default(std::vector<int32_t> x = std::vector<int32_t>{1, 2, 3})



      :Parameters:



   

   .. function:: TestNestedStruct nested_struct_echo(TestNestedStruct x)



      :Parameters:



   

   .. function:: TestClass not_nullable_object(TestClass value)



      :Parameters:



   

   .. function:: int32_t not_streamable_getter_property()
   .. function:: void set_not_streamable_getter_property(int32_t value)

      A property whose getter alone a stream cannot call.

   
      :Streamable: Not when getting it

   .. function:: int32_t not_streamable_procedure()

      A procedure that a stream cannot call.


   
      :Streamable: No

   .. function:: std::string null_default(std::optional<TestClass> obj = std::optional<TestClass>())



      :Parameters:



   

   .. function:: std::optional<TestClass> nullable_object()
   .. function:: void set_nullable_object(std::optional<TestClass> value)



   

   .. function:: TestNullableStruct nullable_struct_echo(TestNullableStruct x)



      :Parameters:



   

   .. function:: std::optional<TestClass> object_property()
   .. function:: void set_object_property(std::optional<TestClass> value)

      A property holding an object.

      :returns: The object, or ``NULL``.
   

   .. function:: krpc::Event on_timer(uint32_t milliseconds, uint32_t repeats = 1)



      :Parameters:




   
      :Streamable: No

   .. function:: std::string optional_arguments(std::string x, std::string y = "foo", std::string z = "bar", std::optional<TestClass> obj = std::optional<TestClass>())



      :Parameters:






   

   .. function:: PartlyDeprecatedStruct partly_deprecated_struct_procedure()

      Procedure returning a partly deprecated struct documentation string.


   

   .. function:: krpc::Event remove_event_after(uint32_t milliseconds)



      :Parameters:



   
      :Streamable: No

   .. function:: void remove_test_object(TestClass value)



      :Parameters:



   

   .. function:: void reset_custom_exception_later()




   

   .. function:: void reset_invalid_operation_exception_later()




   

   .. function:: TestClass return_null_when_not_allowed()




   

   .. function:: int32_t scalar_default(int32_t x = 42)



      :Parameters:



   

   .. function:: int32_t service()

      A procedure named Service, as the C# client names the class of a service.


   

   .. function:: std::set<int32_t> set_default(std::set<int32_t> x = std::set<int32_t>{1, 2, 3})



      :Parameters:



   

   .. function:: int32_t set_level_call()

      A procedure named after the C++ call helper of the setter of Level.


   

   .. function:: int32_t setter_operation_property()
   .. function:: void set_setter_operation_property(int32_t value)

      A property whose setter is an operation.

   
      :Multi-Tick: Setting it may take more than one game update to complete.

   .. function:: void some_game_scenes_procedure()

      A procedure available in some game scenes.


      :Game Scenes: Space Center, Flight

   .. function:: int32_t sparse_enum_to_int(SparseEnum x)



      :Parameters:



   

   .. function:: std::string string_default(std::string x = "foo")



      :Parameters:



   

   .. function:: std::string string_property()
   .. function:: void set_string_property(std::string value)

      Property documentation string.

   

   .. function:: void set_string_property_private_get(std::string value)



   

   .. function:: std::string string_property_private_set()



   

   .. function:: bool string_to_bool(std::string value)



      :Parameters:



   

   .. function:: double string_to_double(std::string value)



      :Parameters:



   

   .. function:: TestEnum string_to_enum(std::string value)



      :Parameters:



   

   .. function:: float string_to_float(std::string value)



      :Parameters:



   

   .. function:: int32_t string_to_int32(std::string value)



      :Parameters:



   

   .. function:: int64_t string_to_int64(std::string value)



      :Parameters:



   

   .. function:: uint32_t string_to_uint32(std::string value)



      :Parameters:



   

   .. function:: uint64_t string_to_uint64(std::string value)



      :Parameters:



   

   .. function:: TestStruct struct_default(TestStruct x = TestStruct{42, "alpha", TestEnum::value_b, std::vector<int32_t>{1, 2, 3}})



      :Parameters:



   

   .. function:: TestStruct struct_echo(TestStruct x)



      :Parameters:



   

   .. function:: std::optional<TestStruct> struct_echo_nullable(std::optional<TestStruct> x)



      :Parameters:



   

   .. function:: std::tuple<TestClass, TestClass> swap_object_tuple(std::tuple<TestClass, TestClass> t)



      :Parameters:



   

   .. function:: int32_t throw_argument_exception()




   

   .. function:: int32_t throw_argument_null_exception(std::string foo)



      :Parameters:



   

   .. function:: int32_t throw_argument_out_of_range_exception(int32_t foo)



      :Parameters:



   

   .. function:: int32_t throw_custom_exception()

      Throws a :class:`CustomException`.


   

      .. note::

         Links to each kind of member: :class:`TestService`, :class:`TestClass`,
         :enum:`TestEnum`, :struct:`TestStruct`, :class:`KRPC::InvalidOperationException`,
         :func:`float_to_string`, :func:`string_property`,
         :func:`set_string_property_private_get`, :func:`TestClass::float_to_string`,
         :func:`TestClass::static_method`, :func:`TestClass::int_property`,
         :func:`TestClass::set_string_property_private_get`, :enumerator:`TestEnum::value_a` and
         :member:`TestStruct::int_field`.

   .. function:: int32_t throw_custom_exception_after_yielding(int32_t yields)

      Throws a :class:`CustomException` after waiting the given number of updates.

      :Parameters:



   
      :Multi-Tick: May take more than one game update to complete.

   .. function:: int32_t throw_custom_exception_later()




   

   .. function:: int32_t throw_invalid_operation_exception()




   

   .. function:: int32_t throw_invalid_operation_exception_later()




   

   .. function:: int32_t throw_mapped_exception(std::string name)

      Throws the system exception of the given name, which the server maps to the KRPC
      exception of that name.

      :Parameters:



   

   .. function:: std::tuple<int32_t, bool> tuple_default(std::tuple<int32_t, bool> x = std::tuple<int32_t, bool>{1, false})



      :Parameters:



   

   .. function:: std::string uint32_to_string(uint32_t value)



      :Parameters:



   

   .. function:: std::string uint64_to_string(uint64_t value)



      :Parameters:



   

   .. function:: std::vector<uint32_t> uint32_special_defaults(uint32_t maximum = (std::numeric_limits<uint32_t>::max)())

      Procedure whose default is the largest uint.

      :Parameters:



   

   .. function:: std::vector<uint64_t> uint64_special_defaults(uint64_t maximum = (std::numeric_limits<uint64_t>::max)())

      Procedure whose default is the largest ulong.

      :Parameters:



   



.. class:: Bound_

   A class named after the class a class with static methods nests.

   .. function:: static int32_t make(krpc::Connection& connection)

      A static method, which gives the class its nested class of static methods.


   



.. class:: ByteString

   A class named ByteString.



.. class:: Circle

   A class derived from :class:`Shape`.

   | Base class: :class:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`Shape`: :func:`area_call <Shape::area_call>`, :func:`describe <Shape::describe>`, :func:`name <Shape::name>`, :func:`set_name <Shape::set_name>`

   .. function:: double area()

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.


   

   .. function:: std::string describe_call()

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.


   

   .. function:: double radius()
   .. function:: void set_radius(double value)

      The radius of the circle.

   

   .. function:: static Circle unit(krpc::Connection& connection, std::string name)

      A new circle with a radius of one.

      :Parameters:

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

   .. warning:: Deprecated. Use :class:`TestClass` instead.

   Deprecated class documentation string.

   .. function:: std::string deprecated_method()

      .. warning:: Deprecated. Use :func:`TestClass::get_value` instead.

      Deprecated method documentation string.


   

   .. function:: std::string inherited_method()

      Method with no deprecation of its own documentation string.


   

   .. function:: std::string inherited_property()
   .. function:: void set_inherited_property(std::string value)

      Property with no deprecation of its own documentation string.

   

   .. function:: static std::string inherited_static_method(krpc::Connection& connection)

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

   .. function:: static int32_t bind_(krpc::Connection& connection)

      A static method named after the method that binds the static methods of a class
      to a connection.


   

   .. function:: int32_t bound()

      A method named after the class that holds the bound static methods of a class.


   

   .. function:: int32_t class_of()

      A method named after a method of a Penlight class.


   

   .. function:: static int32_t create(krpc::Connection& connection)

      A static method whose C++ call helper is named as the static method declared after it.


   

   .. function:: static int32_t create_call(krpc::Connection& connection)

      A static method named after the C++ call helper of Create.


   

   .. function:: int32_t float_()

      A method named after a Python builtin.


   

   .. function:: int32_t hash_code()

      A method named after a method of java.lang.Object.


   

   .. function:: int32_t instance_parameters(int32_t client, int32_t connection, int32_t instance, int32_t return_value, int32_t return_value_is_null, int32_t null, int32_t krpc, int32_t java, int32_t com, int32_t org, int32_t nameof, int32_t self, int32_t cls, int32_t invoke, int32_t procedure_call)

      A method with parameters named after names in the generated code.

      :Parameters:

















   

   .. function:: int32_t krpc()

      A method named after the Python client package.


   

   .. function:: static NamesStruct make_struct(krpc::Connection& connection, int32_t bound)

      A structure with the given value in its field named Bound.

      :Parameters:

       * **bound** -- The value.

   

   .. function:: static int32_t parameters(krpc::Connection& connection, int32_t client, int32_t connection, int32_t instance, int32_t return_value, int32_t return_value_is_null, int32_t null, int32_t krpc, int32_t java, int32_t com, int32_t org, int32_t nameof, int32_t self, int32_t cls, int32_t invoke, int32_t procedure_call)

      A static method with parameters named after names in the generated code.

      :Parameters:

















   

   .. function:: int32_t property()
   .. function:: void set_property(int32_t value)

      A property named after a Python builtin.

   

   .. function:: int32_t set_size_call()

      A method named after the C++ call helper of the setter of Size.


   

   .. function:: int32_t size()
   .. function:: void set_size(int32_t value)

      A property whose C++ helpers are named as the methods declared after it.

   

   .. function:: int32_t size_call()

      A method named after the C++ call helper of the getter of Size.


   

   .. function:: std::string to_string(int32_t value)

      A method named after a method of java.lang.Object.

      :Parameters:



   

   .. function:: int32_t total()

      A method whose C++ helpers are named as the methods declared after it.


   

   .. function:: int32_t total_call()

      A method named after the C++ call helper of Total.


   

   .. function:: int32_t total_call_template()

      A method named after the C++ call template helper of Total.


   

   .. function:: static int32_t uint_64t(krpc::Connection& connection)

      A method named after a C++ integer type.


   

   .. function:: int32_t value()
   .. function:: void set_value(int32_t value)

      A property declared after the property named Property.

   

   .. function:: double with_defaults(double x = std::numeric_limits<double>::quiet_NaN(), int32_t y = (std::numeric_limits<int32_t>::max)())

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :Parameters:




   



.. class:: None

   A class named after a keyword of Python.



.. class:: Object

   A class named Object.

   .. function:: std::string name()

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



.. class:: Service

   A class named after the class a generated module or namespace declares for its service.



.. class:: Shape

   A base class, for the inheritance requirements.

   | Derived classes: :class:`Circle`, :class:`Triangle`

   .. function:: double area_call()

      A method named after the C++ call helper of :func:`Circle::area`.


   

   .. function:: std::string describe()

      A description of the shape.


   

   .. function:: static std::string kind_of(krpc::Connection& connection, Shape shape)

      The kind of a shape.

      :Parameters:

       * **shape** -- The shape.

   

   .. function:: std::string name()
   .. function:: void set_name(std::string value)

      The name of the shape.

   



.. class:: Stream

   A class named Stream.



.. class:: String

   A class named String.



.. class:: TestClass

   Class documentation string.

   .. function:: std::optional<TestClass> echo_nullable_object(std::optional<TestClass> value)



      :Parameters:



   

   .. function:: std::string float_to_string(float x)



      :Parameters:



   

   .. function:: std::string get_value()

      Method documentation string.


   

   .. function:: int32_t int_property()
   .. function:: void set_int_property(int32_t value)

      Property documentation string.

   

   .. function:: std::optional<TestClass> object_property()
   .. function:: void set_object_property(std::optional<TestClass> value)

      A property of the object, holding another object.

      :returns: The other object, or ``NULL``.
   

   .. function:: std::string object_to_string(std::optional<TestClass> other)



      :Parameters:



   

   .. function:: std::string optional_arguments(std::string x, std::string y = "foo", std::string z = "bar", std::optional<TestClass> obj = std::optional<TestClass>())



      :Parameters:






   

   .. function:: static std::string static_method(krpc::Connection& connection, std::string a = "", std::string b = "")

      Returns static followed by *a* and *b*.

      :Parameters:

       * **a** -- The first string.
       * **b** -- The second string.

      :returns: The strings joined.
   

   .. function:: static std::optional<TestClass> static_nullable_object(krpc::Connection& connection, std::optional<TestClass> value)



      :Parameters:



   

   .. function:: static std::string static_optional_arguments(krpc::Connection& connection, std::string x, std::string y = "foo", std::string z = "bar", std::optional<TestClass> obj = std::optional<TestClass>())



      :Parameters:






   

   .. function:: void set_string_property_private_get(std::string value)



   

   .. function:: std::string string_property_private_set()



   



.. class:: TestServiceConnection

   A class named after the connection type of the generated Python module.



.. class:: Triangle

   A second class derived from :class:`Shape`.

   | Base class: :class:`Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :class:`Shape`: :func:`area_call <Shape::area_call>`, :func:`describe <Shape::describe>`, :func:`name <Shape::name>`, :func:`set_name <Shape::set_name>`



.. class:: Tuple

   A class named Tuple.



.. class:: TypeSpecs

   A class named TypeSpecs.



.. class:: UInt64

   A class named UInt64.



.. namespace:: krpc::services::TestService
.. enum-struct:: DeprecatedEnum

   .. warning:: Deprecated. Use :enum:`TestEnum` instead.

   Deprecated enum documentation string.


   .. enumerator:: value_a

      Deprecated enum ValueA documentation string.


   .. enumerator:: value_b

      .. warning:: Deprecated. Use :enumerator:`DeprecatedEnum::value_a` instead.

      Deprecated enum ValueB documentation string.



.. namespace:: krpc::services::TestService
.. enum-struct:: NamesEnum

   An enumeration whose values are named after names in the generated code.


   .. enumerator:: mro

      A value named after the method of a Python class that Enum reserves.


   .. enumerator:: to_string

      A value named after a member of a JavaScript object.



.. namespace:: krpc::services::TestService
.. enum-struct:: PartlyDeprecatedEnum

   Partly deprecated enum documentation string.


   .. enumerator:: value_a

      Partly deprecated enum ValueA documentation string.


   .. enumerator:: value_b

      .. warning:: Deprecated. Use :enumerator:`PartlyDeprecatedEnum::value_a` instead.

      Partly deprecated enum ValueB documentation string.



.. namespace:: krpc::services::TestService
.. enum-struct:: SparseEnum

   Enum with sparse, unordered and negative values.


   .. enumerator:: value_a




   .. enumerator:: value_b




   .. enumerator:: value_c





.. namespace:: krpc::services::TestService
.. enum-struct:: TestEnum

   Enum documentation string.


   .. enumerator:: value_a

      Enum ValueA documentation string.


   .. enumerator:: value_b

      Enum ValueB documentation string.


   .. enumerator:: value_c

      Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
      :math:`\frac{1}{2} \rho v^{2}`.



.. namespace:: krpc::services::TestService
.. enum-struct:: TestFlags

   Flags documentation string.

   A flags enumeration. :std:ref:`cpp-client-flags` shows how to combine its values.


   .. enumerator:: none

      Flags None documentation string.


   .. enumerator:: value_a

      Flags ValueA documentation string.


   .. enumerator:: value_ab

      Flags ValueAB documentation string.


   .. enumerator:: value_b

      Flags ValueB documentation string.


   .. enumerator:: value_c

      Flags ValueC documentation string.



.. namespace:: krpc::services::TestService
.. struct:: DeprecatedStruct

   .. warning:: Deprecated. Use :struct:`TestStruct` instead.

   Deprecated struct documentation string.


   .. member:: int32_t value

      Deprecated struct Value documentation string.

   .. member:: int32_t old_value

      .. warning:: Deprecated. Use :member:`DeprecatedStruct::value` instead.

      Deprecated struct OldValue documentation string.


.. namespace:: krpc::services::TestService
.. struct:: NamesStruct

   A structure whose fields are named after names in the generated code.


   .. member:: int32_t other

      A value.

   .. member:: int32_t result

      A value.

   .. member:: int32_t java

      A value.

   .. member:: int32_t krpc

      A value.

   .. member:: int32_t class_

      A value.

   .. member:: int32_t bound

      A value named after the class of static methods bound to a connection.


.. namespace:: krpc::services::TestService
.. struct:: PartlyDeprecatedStruct

   Partly deprecated struct documentation string.


   .. member:: int32_t value

      Partly deprecated struct Value documentation string.

   .. member:: int32_t old_value

      .. warning:: Deprecated. Use :member:`PartlyDeprecatedStruct::value` instead.

      Partly deprecated struct OldValue documentation string.


.. namespace:: krpc::services::TestService
.. struct:: TestBranch

   A branch, which holds its leaves.


   .. member:: std::string name



   .. member:: std::vector<TestLeaf> leaves




.. namespace:: krpc::services::TestService
.. struct:: TestFlagsStruct

   Flags struct documentation string.


   .. member:: TestFlags flags_field




.. namespace:: krpc::services::TestService
.. struct:: TestGrid

   A grid of cells, each of which is a grid.


   .. member:: std::string name



   .. member:: std::vector<std::vector<TestGrid>> cells




.. namespace:: krpc::services::TestService
.. struct:: TestLeaf

   A leaf, which holds a branch.


   .. member:: int32_t value



   .. member:: TestBranch branch




.. namespace:: krpc::services::TestService
.. struct:: TestNestedNullableStruct

   Nested nullable struct documentation string.


   .. member:: std::vector<std::optional<TestClass>> list_field



   .. member:: std::string string_field




.. namespace:: krpc::services::TestService
.. struct:: TestNestedStruct

   Nested struct documentation string.


   .. member:: TestStruct struct_field



   .. member:: TestClass object_field



   .. member:: std::string string_field




.. namespace:: krpc::services::TestService
.. struct:: TestNullableStruct

   Nullable struct documentation string.


   .. member:: int32_t int_field



   .. member:: std::optional<int32_t> nullable_int_field



   .. member:: std::optional<TestEnum> nullable_enum_field



   .. member:: std::optional<std::string> nullable_string_field



   .. member:: std::optional<TestClass> nullable_object_field




.. namespace:: krpc::services::TestService
.. struct:: TestStruct

   Struct documentation string.


   .. member:: int32_t int_field

      Struct IntField documentation string.

   .. member:: std::string string_field



   .. member:: TestEnum enum_field



   .. member:: std::vector<int32_t> list_field




.. namespace:: krpc::services::TestService
.. struct:: TestTree

   A node of a tree, which holds its children.


   .. member:: int32_t value



   .. member:: std::vector<TestTree> children




.. namespace:: krpc::services::TestService
.. class:: CustomException



   A subclass of :class:`krpc::ServerError`.



.. namespace:: krpc::services::TestService
.. class:: DeprecatedException

   .. warning:: Deprecated. Use :class:`CustomException` instead.

   Deprecated exception documentation string.

   A subclass of :class:`krpc::ServerError`.



.. namespace:: krpc::services::TestService
.. class:: RuntimeError

   An exception named RuntimeError.

   A subclass of :class:`krpc::ServerError`.
