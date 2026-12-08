.. default-domain:: rust
.. highlight:: rust

.. rust:module:: test_services::test_service


.. rust:struct:: TestService

   Service documentation string.

   Made with ``TestService::new(&conn)``. A member also has a ``_call`` form, for
   :ref:`async code <rust-client-async>` and :ref:`streams <rust-client-streams>`, and a
   ``_call_template`` form for :ref:`server side functions <rust-client-functions>`.

   .. rust:fn:: accessor_game_scenes_property(&self) -> krpc::Result<i32>
              set_accessor_game_scenes_property(&self, value: i32) -> krpc::Result<()>

      A property whose getter is available in fewer game scenes than its setter.

      :Property: Can be read or written
      :Game Scenes: getter: Flight; setter: All

   .. rust:fn:: add_multiple_values(&self, x: f32, y: i32, z: i64) -> krpc::Result<String>



      :param x:
      :param y:
      :param z:
   

   .. rust:fn:: add_to_object_dictionary(&self, d: &HashMap<String, TestClass>, key: &str) -> krpc::Result<HashMap<String, TestClass>>



      :param d:
      :param key:
   

   .. rust:fn:: add_to_object_list(&self, l: &[TestClass], value: &str) -> krpc::Result<Vec<TestClass>>



      :param l:
      :param value:
   

   .. rust:fn:: add_to_object_set(&self, h: &HashSet<TestClass>, value: &str) -> krpc::Result<HashSet<TestClass>>



      :param h:
      :param value:
   

   .. rust:fn:: blocking_procedure(&self, n: i32, sum: Option<i32>) -> krpc::Result<i32>



      :param n:
      :param sum: Defaults to ``0``, which ``None`` passes.
   
      :Multi-Tick: May take more than one game update to complete.

   .. rust:fn:: bool_to_string(&self, value: bool) -> krpc::Result<String>



      :param value:
   

   .. rust:fn:: bytes_default(&self, x: Option<&[u8]>) -> krpc::Result<Vec<u8>>



      :param x: Defaults to ``[0xca, 0xfe]``, which ``None`` passes.
   

   .. rust:fn:: bytes_to_hex_string(&self, value: &[u8]) -> krpc::Result<String>



      :param value:
   

   .. rust:fn:: count(&self) -> krpc::Result<i32>

      A procedure whose C++ helpers are named as the procedures declared after it.

   

   .. rust:fn:: count_call(&self) -> krpc::Result<i32>

      A procedure named after the C++ call helper of Count.

   

   .. rust:fn:: count_call_template(&self) -> krpc::Result<i32>

      A procedure named after the C++ call template helper of Count.

   

   .. rust:fn:: counter(&self, id: Option<&str>, divisor: Option<i32>) -> krpc::Result<i32>



      :param id: Defaults to ``""``, which ``None`` passes.
      :param divisor: Defaults to ``1``, which ``None`` passes.
   

   .. rust:fn:: counter_struct(&self, id: Option<&str>) -> krpc::Result<TestStruct>

      Returns a struct whose IntField counts the number of times it has been called,
      so that a stream on it changes on every update.

      :param id: Defaults to ``""``, which ``None`` passes.
   

   .. rust:fn:: create_circle(&self, name: &str, radius: f64) -> krpc::Result<Circle>

      A new circle.

      :param name:
      :param radius:
   

   .. rust:fn:: create_deprecated_class(&self) -> krpc::Result<DeprecatedClass>

      .. warning:: Deprecated. Use :rust:fn:`~test_services::test_service::TestService::create_test_object` instead.

      Create an instance of a deprecated class documentation string.

   

   .. rust:fn:: create_object(&self, name: &str) -> krpc::Result<Object>

      A new object of the class named Object.

      :param name: The name of the object.
      :returns: The object.
   

   .. rust:fn:: create_test_object(&self, value: &str) -> krpc::Result<TestClass>



      :param value:
   

   .. rust:fn:: create_triangle(&self, name: &str) -> krpc::Result<Triangle>

      A new triangle.

      :param name:
   

   .. rust:fn:: deprecated_accessors_property(&self) -> krpc::Result<i32>
              set_deprecated_accessors_property(&self, value: i32) -> krpc::Result<()>

      .. warning:: Deprecated (getter). Use :rust:fn:`~test_services::test_service::TestService::string_property` instead.

      .. warning:: Deprecated (setter). Set :rust:fn:`~test_services::test_service::TestService::string_property` instead.

      A deprecated property whose setter gives its own reason.

      :Property: Can be read or written
   

   .. rust:fn:: deprecated_procedure(&self, value: f32) -> krpc::Result<String>

      .. warning:: Deprecated. Use :rust:fn:`~test_services::test_service::TestService::float_to_string` instead.

      Deprecated procedure documentation string.

      :param value:
   

   .. rust:fn:: deprecated_procedure_no_message(&self, value: f32) -> krpc::Result<String>

      .. warning:: Deprecated.

      Deprecated procedure with no reason documentation string.

      :param value:
   

   .. rust:fn:: deprecated_property(&self) -> krpc::Result<String>
              set_deprecated_property(&self, value: &str) -> krpc::Result<()>

      .. warning:: Deprecated. Use :rust:fn:`~test_services::test_service::TestService::string_property` instead.

      Deprecated property documentation string.

      :Property: Can be read or written
   

   .. rust:fn:: deprecated_setter_property(&self) -> krpc::Result<i32>
              set_deprecated_setter_property(&self, value: i32) -> krpc::Result<()>

      .. warning:: Deprecated (setter). Use :rust:fn:`~test_services::test_service::TestService::string_property` instead.

      A property whose setter alone is deprecated.

      :Property: Can be read or written
   

   .. rust:fn:: deprecated_struct_procedure(&self) -> krpc::Result<DeprecatedStruct>

      .. warning:: Deprecated. Use :rust:struct:`~test_services::test_service::TestStruct` instead.

      Procedure returning a deprecated struct documentation string.

   

   .. rust:fn:: describe_shape(&self, shape: &Shape) -> krpc::Result<String>

      The description of a shape.

      :param shape:
   

   .. rust:fn:: dictionary_default(&self, x: Option<&HashMap<i32, bool>>) -> krpc::Result<HashMap<i32, bool>>



      :param x: Defaults to ``{1: false, 2: true}``, which ``None`` passes.
   

   .. rust:fn:: double_special_defaults(&self, nan: Option<f64>, infinity: Option<f64>, negative_infinity: Option<f64>, maximum: Option<f64>, lowest: Option<f64>) -> krpc::Result<Vec<f64>>

      Procedure whose defaults are the special values of double.

      :param nan: Defaults to ``f64::NAN``, which ``None`` passes.
      :param infinity: Defaults to ``f64::INFINITY``, which ``None`` passes.
      :param negative_infinity: Defaults to ``f64::NEG_INFINITY``, which ``None`` passes.
      :param maximum: Defaults to ``f64::MAX``, which ``None`` passes.
      :param lowest: Defaults to ``f64::MIN``, which ``None`` passes.
   

   .. rust:fn:: double_to_string(&self, value: f64) -> krpc::Result<String>



      :param value:
   

   .. rust:fn:: dump_expression_tree(&self, expression: &krpc::krpc::Expression) -> krpc::Result<String>

      The expression tree of a function, as text.

      :param expression:
   

   .. rust:fn:: echo_branch(&self, value: &TestBranch) -> krpc::Result<TestBranch>



      :param value:
   

   .. rust:fn:: echo_dictionary_of_nullable_objects(&self, d: &HashMap<String, Option<TestClass>>) -> krpc::Result<HashMap<String, Option<TestClass>>>



      :param d:
   

   .. rust:fn:: echo_grid(&self, value: &TestGrid) -> krpc::Result<TestGrid>



      :param value:
   

   .. rust:fn:: echo_list_of_nullable_ints(&self, l: &[Option<i32>]) -> krpc::Result<Vec<Option<i32>>>



      :param l:
   

   .. rust:fn:: echo_list_of_nullable_objects(&self, l: &[Option<TestClass>]) -> krpc::Result<Vec<Option<TestClass>>>



      :param l:
   

   .. rust:fn:: echo_nested_list_of_nullable_objects(&self, l: &[Vec<Option<TestClass>>]) -> krpc::Result<Vec<Vec<Option<TestClass>>>>



      :param l:
   

   .. rust:fn:: echo_nested_nullable_struct(&self, value: &TestNestedNullableStruct) -> krpc::Result<TestNestedNullableStruct>



      :param value:
   

   .. rust:fn:: echo_nullable_bool(&self, value: Option<bool>) -> krpc::Result<Option<bool>>



      :param value:
   

   .. rust:fn:: echo_nullable_bytes(&self, value: Option<&[u8]>) -> krpc::Result<Option<Vec<u8>>>



      :param value:
   

   .. rust:fn:: echo_nullable_dictionary(&self, d: Option<&HashMap<String, i32>>) -> krpc::Result<Option<HashMap<String, i32>>>



      :param d:
   

   .. rust:fn:: echo_nullable_double(&self, value: Option<f64>) -> krpc::Result<Option<f64>>



      :param value:
   

   .. rust:fn:: echo_nullable_enum(&self, x: Option<TestEnum>) -> krpc::Result<Option<TestEnum>>



      :param x:
   

   .. rust:fn:: echo_nullable_flags(&self, x: Option<TestFlags>) -> krpc::Result<Option<TestFlags>>



      :param x:
   

   .. rust:fn:: echo_nullable_float(&self, value: Option<f32>) -> krpc::Result<Option<f32>>



      :param value:
   

   .. rust:fn:: echo_nullable_int(&self, value: Option<i32>) -> krpc::Result<Option<i32>>

      Returns the given value.

      :param value: The value, or ``None``.
      :returns: The value.
   

   .. rust:fn:: echo_nullable_list(&self, l: Option<&[i32]>) -> krpc::Result<Option<Vec<i32>>>



      :param l:
   

   .. rust:fn:: echo_nullable_long(&self, value: Option<i64>) -> krpc::Result<Option<i64>>



      :param value:
   

   .. rust:fn:: echo_nullable_set(&self, h: Option<&HashSet<i32>>) -> krpc::Result<Option<HashSet<i32>>>



      :param h:
   

   .. rust:fn:: echo_nullable_string(&self, value: Option<&str>) -> krpc::Result<Option<String>>



      :param value:
   

   .. rust:fn:: echo_nullable_tuple(&self, t: Option<(i32, i64,)>) -> krpc::Result<Option<(i32, i64,)>>



      :param t:
   

   .. rust:fn:: echo_nullable_uint(&self, value: Option<u32>) -> krpc::Result<Option<u32>>



      :param value:
   

   .. rust:fn:: echo_nullable_ulong(&self, value: Option<u64>) -> krpc::Result<Option<u64>>



      :param value:
   

   .. rust:fn:: echo_shape(&self, shape: &Shape) -> krpc::Result<Shape>

      Returns the shape it is given, as a shape.

      :param shape:
   

   .. rust:fn:: echo_shapes(&self, shapes: &[Shape]) -> krpc::Result<Vec<Shape>>

      Returns the shapes it is given, as shapes.

      :param shapes:
   

   .. rust:fn:: echo_string_set(&self, h: &HashSet<String>) -> krpc::Result<HashSet<String>>



      :param h:
   

   .. rust:fn:: echo_test_object(&self, value: Option<&TestClass>) -> krpc::Result<Option<TestClass>>



      :param value:
   

   .. rust:fn:: echo_tree(&self, value: &TestTree) -> krpc::Result<TestTree>



      :param value:
   

   .. rust:fn:: echo_tuple_with_a_nullable_object(&self, t: (i32, Option<TestClass>,)) -> krpc::Result<(i32, Option<TestClass>,)>



      :param t:
   

   .. rust:fn:: empty_list_default(&self, x: Option<&[String]>) -> krpc::Result<Vec<String>>



      :param x: Defaults to ``[]``, which ``None`` passes.
   

   .. rust:fn:: enum_default(&self, x: Option<TestEnum>) -> krpc::Result<TestEnum>



      :param x: Defaults to ``TestEnum::ValueC``, which ``None`` passes.
   

   .. rust:fn:: enum_echo(&self, x: TestEnum) -> krpc::Result<TestEnum>



      :param x:
   

   .. rust:fn:: enum_list_default(&self, x: Option<&[TestEnum]>) -> krpc::Result<Vec<TestEnum>>



      :param x: Defaults to ``[TestEnum::ValueB, TestEnum::ValueC]``, which ``None`` passes.
   

   .. rust:fn:: enum_to_string(&self, x: TestEnum) -> krpc::Result<String>



      :param x:
   

   .. rust:fn:: flags_default(&self, x: Option<TestFlags>) -> krpc::Result<TestFlags>



      :param x: Defaults to ``TestFlags::VALUE_A | TestFlags::VALUE_C``, which ``None`` passes.
   

   .. rust:fn:: flags_echo(&self, x: TestFlags) -> krpc::Result<TestFlags>



      :param x:
   

   .. rust:fn:: flags_list_echo(&self, x: &[TestFlags]) -> krpc::Result<Vec<TestFlags>>



      :param x:
   

   .. rust:fn:: flags_struct_echo(&self, x: &TestFlagsStruct) -> krpc::Result<TestFlagsStruct>



      :param x:
   

   .. rust:fn:: flags_to_int(&self, x: TestFlags) -> krpc::Result<i32>



      :param x:
   

   .. rust:fn:: float_special_defaults(&self, nan: Option<f32>, infinity: Option<f32>, negative_infinity: Option<f32>, maximum: Option<f32>, lowest: Option<f32>, fraction: Option<f32>, whole: Option<f32>) -> krpc::Result<Vec<f32>>

      Procedure whose defaults are the special values of float, plus a finite fraction
      that no float can hold exactly and a whole number.

      :param nan: Defaults to ``f32::NAN``, which ``None`` passes.
      :param infinity: Defaults to ``f32::INFINITY``, which ``None`` passes.
      :param negative_infinity: Defaults to ``f32::NEG_INFINITY``, which ``None`` passes.
      :param maximum: Defaults to ``f32::MAX``, which ``None`` passes.
      :param lowest: Defaults to ``f32::MIN``, which ``None`` passes.
      :param fraction: Defaults to ``0.1``, which ``None`` passes.
      :param whole: Defaults to ``10.0``, which ``None`` passes.
   

   .. rust:fn:: float_to_string(&self, value: f32) -> krpc::Result<String>

      Procedure documentation string.

      :param value:
   

   .. rust:fn:: hex_string_to_bytes(&self, value: &str) -> krpc::Result<Vec<u8>>



      :param value:
   

   .. rust:fn:: increment_dictionary(&self, d: &HashMap<String, i32>) -> krpc::Result<HashMap<String, i32>>



      :param d:
   

   .. rust:fn:: increment_list(&self, l: &[i32]) -> krpc::Result<Vec<i32>>



      :param l:
   

   .. rust:fn:: increment_list_of_structs(&self, l: &[TestStruct]) -> krpc::Result<Vec<TestStruct>>



      :param l:
   

   .. rust:fn:: increment_nested_collection(&self, d: &HashMap<String, Vec<i32>>) -> krpc::Result<HashMap<String, Vec<i32>>>



      :param d:
   

   .. rust:fn:: increment_set(&self, h: &HashSet<i32>) -> krpc::Result<HashSet<i32>>



      :param h:
   

   .. rust:fn:: increment_tuple(&self, t: (i32, i64,)) -> krpc::Result<(i32, i64,)>



      :param t:
   

   .. rust:fn:: int32_special_defaults(&self, maximum: Option<i32>, minimum: Option<i32>) -> krpc::Result<Vec<i32>>

      Procedure whose defaults are the extremes of int.

      :param maximum: Defaults to ``i32::MAX``, which ``None`` passes.
      :param minimum: Defaults to ``i32::MIN``, which ``None`` passes.
   

   .. rust:fn:: int32_to_string(&self, value: i32) -> krpc::Result<String>



      :param value:
   

   .. rust:fn:: int64_special_defaults(&self, maximum: Option<i64>, minimum: Option<i64>) -> krpc::Result<Vec<i64>>

      Procedure whose defaults are the extremes of long.

      :param maximum: Defaults to ``i64::MAX``, which ``None`` passes.
      :param minimum: Defaults to ``i64::MIN``, which ``None`` passes.
   

   .. rust:fn:: int64_to_string(&self, value: i64) -> krpc::Result<String>



      :param value:
   

   .. rust:fn:: int_to_flags(&self, x: i32) -> krpc::Result<TestFlags>



      :param x:
   

   .. rust:fn:: int_to_sparse_enum(&self, x: i32) -> krpc::Result<SparseEnum>



      :param x:
   

   .. rust:fn:: join_with_at_sign(&self, first_value: &str, from: &str) -> krpc::Result<String>

      Returns *first_value* and *from* joined by an at
      sign, e.g. ``name@host``. The parameter names are:

      * a name in camel case, and
      * a name that is a keyword in some languages.

      :param first_value: The string before the at sign.
      :param from: The string after the at sign.
      :returns: The strings joined.
   

   .. rust:fn:: level(&self) -> krpc::Result<i32>
              set_level(&self, value: i32) -> krpc::Result<()>

      A property whose C++ helpers are named as the procedures declared after it.

      :Property: Can be read or written
   

   .. rust:fn:: level_call(&self) -> krpc::Result<i32>

      A procedure named after the C++ call helper of the getter of Level.

   

   .. rust:fn:: list_default(&self, x: Option<&[i32]>) -> krpc::Result<Vec<i32>>



      :param x: Defaults to ``[1, 2, 3]``, which ``None`` passes.
   

   .. rust:fn:: nested_struct_echo(&self, x: &TestNestedStruct) -> krpc::Result<TestNestedStruct>



      :param x:
   

   .. rust:fn:: not_nullable_object(&self, value: &TestClass) -> krpc::Result<TestClass>



      :param value:
   

   .. rust:fn:: not_streamable_getter_property(&self) -> krpc::Result<i32>
              set_not_streamable_getter_property(&self, value: i32) -> krpc::Result<()>

      A property whose getter alone a stream cannot call.

      :Property: Can be read or written
   

   .. rust:fn:: not_streamable_procedure(&self) -> krpc::Result<i32>

      A procedure that a stream cannot call.

   

   .. rust:fn:: null_default(&self, obj: Option<Option<&TestClass>>) -> krpc::Result<String>



      :param obj: Defaults to null, which ``None`` passes.
   

   .. rust:fn:: nullable_object(&self) -> krpc::Result<Option<TestClass>>
              set_nullable_object(&self, value: Option<&TestClass>) -> krpc::Result<()>



      :Property: Can be read or written
   

   .. rust:fn:: nullable_struct_echo(&self, x: &TestNullableStruct) -> krpc::Result<TestNullableStruct>



      :param x:
   

   .. rust:fn:: object_property(&self) -> krpc::Result<Option<TestClass>>
              set_object_property(&self, value: Option<&TestClass>) -> krpc::Result<()>

      A property holding an object.

      :Property: Can be read or written
      :returns: The object, or ``None``.
   

   .. rust:fn:: on_timer(&self, milliseconds: u32, repeats: Option<u32>) -> krpc::Result<krpc::Event>



      :param milliseconds:
      :param repeats: Defaults to ``1``, which ``None`` passes.
   

   .. rust:fn:: optional_arguments(&self, x: &str, y: Option<&str>, z: Option<&str>, obj: Option<Option<&TestClass>>) -> krpc::Result<String>



      :param x:
      :param y: Defaults to ``"foo"``, which ``None`` passes.
      :param z: Defaults to ``"bar"``, which ``None`` passes.
      :param obj: Defaults to null, which ``None`` passes.
   

   .. rust:fn:: partly_deprecated_struct_procedure(&self) -> krpc::Result<PartlyDeprecatedStruct>

      Procedure returning a partly deprecated struct documentation string.

   

   .. rust:fn:: remove_event_after(&self, milliseconds: u32) -> krpc::Result<krpc::Event>



      :param milliseconds:
   

   .. rust:fn:: remove_test_object(&self, value: &TestClass) -> krpc::Result<()>



      :param value:
   

   .. rust:fn:: reset_custom_exception_later(&self) -> krpc::Result<()>



   

   .. rust:fn:: reset_invalid_operation_exception_later(&self) -> krpc::Result<()>



   

   .. rust:fn:: return_null_when_not_allowed(&self) -> krpc::Result<TestClass>



   

   .. rust:fn:: scalar_default(&self, x: Option<i32>) -> krpc::Result<i32>



      :param x: Defaults to ``42``, which ``None`` passes.
   

   .. rust:fn:: service(&self) -> krpc::Result<i32>

      A procedure named Service, as the C# client names the class of a service.

   

   .. rust:fn:: set_default(&self, x: Option<&HashSet<i32>>) -> krpc::Result<HashSet<i32>>



      :param x: Defaults to ``[1, 2, 3]``, which ``None`` passes.
   

   .. rust:fn:: set_level_call(&self) -> krpc::Result<i32>

      A procedure named after the C++ call helper of the setter of Level.

   

   .. rust:fn:: setter_operation_property(&self) -> krpc::Result<i32>
              set_setter_operation_property(&self, value: i32) -> krpc::Result<()>

      A property whose setter is an operation.

      :Property: Can be read or written
   
      :Multi-Tick: Setting it may take more than one game update to complete.

   .. rust:fn:: some_game_scenes_procedure(&self) -> krpc::Result<()>

      A procedure available in some game scenes.

      :Game Scenes: Space Center, Flight

   .. rust:fn:: sparse_enum_to_int(&self, x: SparseEnum) -> krpc::Result<i32>



      :param x:
   

   .. rust:fn:: string_default(&self, x: Option<&str>) -> krpc::Result<String>



      :param x: Defaults to ``"foo"``, which ``None`` passes.
   

   .. rust:fn:: string_property(&self) -> krpc::Result<String>
              set_string_property(&self, value: &str) -> krpc::Result<()>

      Property documentation string.

      :Property: Can be read or written
   

   .. rust:fn:: set_string_property_private_get(&self, value: &str) -> krpc::Result<()>



      :Property: Write-only, cannot be read
   

   .. rust:fn:: string_property_private_set(&self) -> krpc::Result<String>



      :Property: Read-only, cannot be set
   

   .. rust:fn:: string_to_bool(&self, value: &str) -> krpc::Result<bool>



      :param value:
   

   .. rust:fn:: string_to_double(&self, value: &str) -> krpc::Result<f64>



      :param value:
   

   .. rust:fn:: string_to_enum(&self, value: &str) -> krpc::Result<TestEnum>



      :param value:
   

   .. rust:fn:: string_to_float(&self, value: &str) -> krpc::Result<f32>



      :param value:
   

   .. rust:fn:: string_to_int32(&self, value: &str) -> krpc::Result<i32>



      :param value:
   

   .. rust:fn:: string_to_int64(&self, value: &str) -> krpc::Result<i64>



      :param value:
   

   .. rust:fn:: string_to_uint32(&self, value: &str) -> krpc::Result<u32>



      :param value:
   

   .. rust:fn:: string_to_uint64(&self, value: &str) -> krpc::Result<u64>



      :param value:
   

   .. rust:fn:: struct_default(&self, x: Option<&TestStruct>) -> krpc::Result<TestStruct>



      :param x: Defaults to ``TestStruct { .. }``, which ``None`` passes.
   

   .. rust:fn:: struct_echo(&self, x: &TestStruct) -> krpc::Result<TestStruct>



      :param x:
   

   .. rust:fn:: struct_echo_nullable(&self, x: Option<&TestStruct>) -> krpc::Result<Option<TestStruct>>



      :param x:
   

   .. rust:fn:: swap_object_tuple(&self, t: [TestClass; 2]) -> krpc::Result<[TestClass; 2]>



      :param t:
   

   .. rust:fn:: throw_argument_exception(&self) -> krpc::Result<i32>



   

   .. rust:fn:: throw_argument_null_exception(&self, foo: &str) -> krpc::Result<i32>



      :param foo:
   

   .. rust:fn:: throw_argument_out_of_range_exception(&self, foo: i32) -> krpc::Result<i32>



      :param foo:
   

   .. rust:fn:: throw_custom_exception(&self) -> krpc::Result<i32>

      Throws a :rust:struct:`~test_services::test_service::CustomError`.

   

      .. note::

         Links to each kind of member: :rust:struct:`~test_services::test_service::TestService`, :rust:struct:`~test_services::test_service::TestClass`,
         :rust:enum:`~test_services::test_service::TestEnum`, :rust:struct:`~test_services::test_service::TestStruct`, :rust:struct:`~krpc::krpc::InvalidOperationError`,
         :rust:fn:`~test_services::test_service::TestService::float_to_string`, :rust:fn:`~test_services::test_service::TestService::string_property`,
         :rust:fn:`~test_services::test_service::TestService::set_string_property_private_get`, :rust:fn:`~test_services::test_service::TestClass::float_to_string`,
         :rust:fn:`~test_services::test_service::TestClass::static_method`, :rust:fn:`~test_services::test_service::TestClass::int_property`,
         :rust:fn:`~test_services::test_service::TestClass::set_string_property_private_get`, :rust:variant:`~test_services::test_service::TestEnum::ValueA` and
         :rust:field:`~test_services::test_service::TestStruct::int_field`.

   .. rust:fn:: throw_custom_exception_after_yielding(&self, yields: i32) -> krpc::Result<i32>

      Throws a :rust:struct:`~test_services::test_service::CustomError` after waiting the given number of updates.

      :param yields:
   
      :Multi-Tick: May take more than one game update to complete.

   .. rust:fn:: throw_custom_exception_later(&self) -> krpc::Result<i32>



   

   .. rust:fn:: throw_invalid_operation_exception(&self) -> krpc::Result<i32>



   

   .. rust:fn:: throw_invalid_operation_exception_later(&self) -> krpc::Result<i32>



   

   .. rust:fn:: throw_mapped_exception(&self, name: &str) -> krpc::Result<i32>

      Throws the system exception of the given name, which the server maps to the KRPC
      exception of that name.

      :param name:
   

   .. rust:fn:: tuple_default(&self, x: Option<(i32, bool,)>) -> krpc::Result<(i32, bool,)>



      :param x: Defaults to ``(1, false,)``, which ``None`` passes.
   

   .. rust:fn:: uint32_to_string(&self, value: u32) -> krpc::Result<String>



      :param value:
   

   .. rust:fn:: uint64_to_string(&self, value: u64) -> krpc::Result<String>



      :param value:
   

   .. rust:fn:: uint32_special_defaults(&self, maximum: Option<u32>) -> krpc::Result<Vec<u32>>

      Procedure whose default is the largest uint.

      :param maximum: Defaults to ``u32::MAX``, which ``None`` passes.
   

   .. rust:fn:: uint64_special_defaults(&self, maximum: Option<u64>) -> krpc::Result<Vec<u64>>

      Procedure whose default is the largest ulong.

      :param maximum: Defaults to ``u64::MAX``, which ``None`` passes.
   



.. rust:struct:: Bound

   A class named after the class a class with static methods nests.

   .. rust:fn:: make(connection: &krpc::Connection) -> krpc::Result<i32>

      A static method, which gives the class its nested class of static methods.

   



.. rust:struct:: ByteString

   A class named ByteString.



.. rust:struct:: Circle

   A class derived from :rust:struct:`~test_services::test_service::Shape`.

   | Base class: :rust:struct:`~test_services::test_service::Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :rust:struct:`~test_services::test_service::Shape`: :rust:fn:`area_call <test_services::test_service::Shape::area_call>`, :rust:fn:`describe <test_services::test_service::Shape::describe>`, :rust:fn:`name <test_services::test_service::Shape::name>`, :rust:fn:`set_name <test_services::test_service::Shape::set_name>`

   .. rust:fn:: area(&self) -> krpc::Result<f64>

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.

   

   .. rust:fn:: describe_call(&self) -> krpc::Result<String>

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.

   

   .. rust:fn:: radius(&self) -> krpc::Result<f64>
              set_radius(&self, value: f64) -> krpc::Result<()>

      The radius of the circle.

      :Property: Can be read or written
   

   .. rust:fn:: unit(connection: &krpc::Connection, name: &str) -> krpc::Result<Circle>

      A new circle with a radius of one.

      :param name: The name of the circle.
   



.. rust:struct:: ClassBase

   A class named ClassBase.



.. rust:struct:: Client

   A class named Client.



.. rust:struct:: ClientService

   A class named after the alias of the service in the generated JavaScript.



.. rust:struct:: Connection

   A class named Connection.



.. rust:struct:: DeprecatedClass

   .. warning:: Deprecated. Use :rust:struct:`~test_services::test_service::TestClass` instead.

   Deprecated class documentation string.

   .. rust:fn:: deprecated_method(&self) -> krpc::Result<String>

      .. warning:: Deprecated. Use :rust:fn:`~test_services::test_service::TestClass::get_value` instead.

      Deprecated method documentation string.

   

   .. rust:fn:: inherited_method(&self) -> krpc::Result<String>

      Method with no deprecation of its own documentation string.

   

   .. rust:fn:: inherited_property(&self) -> krpc::Result<String>
              set_inherited_property(&self, value: &str) -> krpc::Result<()>

      Property with no deprecation of its own documentation string.

      :Property: Can be read or written
   

   .. rust:fn:: inherited_static_method(connection: &krpc::Connection) -> krpc::Result<String>

      Static method with no deprecation of its own documentation string.

   



.. rust:struct:: DocEnum

   A class named DocEnum.



.. rust:struct:: Encoder

   A class named Encoder.



.. rust:struct:: Event

   A class named Event.



.. rust:struct:: Exception

   A class named Exception.



.. rust:struct:: ExtensionMethods

   A class named after the class that reaches a service in the generated C# code.



.. rust:struct:: IConnection

   A class named IConnection.



.. rust:struct:: IEquatable

   A class named IEquatable.



.. rust:struct:: List

   A class named List.



.. rust:struct:: NamedTuple

   A class named NamedTuple.



.. rust:struct:: Names

   A class whose members are named after names in the generated code.

   .. rust:fn:: bind_(connection: &krpc::Connection) -> krpc::Result<i32>

      A static method named after the method that binds the static methods of a class
      to a connection.

   

   .. rust:fn:: bound(&self) -> krpc::Result<i32>

      A method named after the class that holds the bound static methods of a class.

   

   .. rust:fn:: class_of(&self) -> krpc::Result<i32>

      A method named after a method of a Penlight class.

   

   .. rust:fn:: create(connection: &krpc::Connection) -> krpc::Result<i32>

      A static method whose C++ call helper is named as the static method declared after it.

   

   .. rust:fn:: create_call(connection: &krpc::Connection) -> krpc::Result<i32>

      A static method named after the C++ call helper of Create.

   

   .. rust:fn:: float(&self) -> krpc::Result<i32>

      A method named after a Python builtin.

   

   .. rust:fn:: hash_code(&self) -> krpc::Result<i32>

      A method named after a method of java.lang.Object.

   

   .. rust:fn:: instance_parameters(&self, client: i32, connection_: i32, instance: i32, return_value: i32, return_value_is_null: i32, null: i32, krpc: i32, java: i32, com: i32, org: i32, nameof: i32, self_: i32, cls: i32, invoke: i32, procedure_call: i32) -> krpc::Result<i32>

      A method with parameters named after names in the generated code.

      :param client:
      :param connection_:
      :param instance:
      :param return_value:
      :param return_value_is_null:
      :param null:
      :param krpc:
      :param java:
      :param com:
      :param org:
      :param nameof:
      :param self_:
      :param cls:
      :param invoke:
      :param procedure_call:
   

   .. rust:fn:: krpc(&self) -> krpc::Result<i32>

      A method named after the Python client package.

   

   .. rust:fn:: make_struct(connection: &krpc::Connection, bound: i32) -> krpc::Result<NamesStruct>

      A structure with the given value in its field named Bound.

      :param bound: The value.
   

   .. rust:fn:: parameters(connection: &krpc::Connection, client: i32, connection_: i32, instance: i32, return_value: i32, return_value_is_null: i32, null: i32, krpc: i32, java: i32, com: i32, org: i32, nameof: i32, self_: i32, cls: i32, invoke: i32, procedure_call: i32) -> krpc::Result<i32>

      A static method with parameters named after names in the generated code.

      :param client:
      :param connection_:
      :param instance:
      :param return_value:
      :param return_value_is_null:
      :param null:
      :param krpc:
      :param java:
      :param com:
      :param org:
      :param nameof:
      :param self_:
      :param cls:
      :param invoke:
      :param procedure_call:
   

   .. rust:fn:: property(&self) -> krpc::Result<i32>
              set_property(&self, value: i32) -> krpc::Result<()>

      A property named after a Python builtin.

      :Property: Can be read or written
   

   .. rust:fn:: set_size_call(&self) -> krpc::Result<i32>

      A method named after the C++ call helper of the setter of Size.

   

   .. rust:fn:: size(&self) -> krpc::Result<i32>
              set_size(&self, value: i32) -> krpc::Result<()>

      A property whose C++ helpers are named as the methods declared after it.

      :Property: Can be read or written
   

   .. rust:fn:: size_call(&self) -> krpc::Result<i32>

      A method named after the C++ call helper of the getter of Size.

   

   .. rust:fn:: to_string(&self, value: i32) -> krpc::Result<String>

      A method named after a method of java.lang.Object.

      :param value:
   

   .. rust:fn:: total(&self) -> krpc::Result<i32>

      A method whose C++ helpers are named as the methods declared after it.

   

   .. rust:fn:: total_call(&self) -> krpc::Result<i32>

      A method named after the C++ call helper of Total.

   

   .. rust:fn:: total_call_template(&self) -> krpc::Result<i32>

      A method named after the C++ call template helper of Total.

   

   .. rust:fn:: uint_64t(connection: &krpc::Connection) -> krpc::Result<i32>

      A method named after a C++ integer type.

   

   .. rust:fn:: value(&self) -> krpc::Result<i32>
              set_value(&self, value: i32) -> krpc::Result<()>

      A property declared after the property named Property.

      :Property: Can be read or written
   

   .. rust:fn:: with_defaults(&self, x: Option<f64>, y: Option<i32>) -> krpc::Result<f64>

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :param x: Defaults to ``f64::NAN``, which ``None`` passes.
      :param y: Defaults to ``i32::MAX``, which ``None`` passes.
   



.. rust:struct:: None

   A class named after a keyword of Python.



.. rust:struct:: Object

   A class named Object.

   .. rust:fn:: name(&self) -> krpc::Result<String>

      The name of the object.

      :Property: Read-only, cannot be set
   



.. rust:struct:: Optional

   A class named Optional.



.. rust:struct:: Override

   A class named Override.



.. rust:struct:: RpcException

   A class named RPCException.



.. rust:struct:: RemoteObject

   A class named RemoteObject.



.. rust:struct:: Serializable

   A class named Serializable.



.. rust:struct:: Server

   A class named after the namespace of server forms in the generated JavaScript.



.. rust:struct:: Service

   A class named after the class a generated module or namespace declares for its service.



.. rust:struct:: Shape

   A base class, for the inheritance requirements.

   | Derived classes: :rust:struct:`~test_services::test_service::Circle`, :rust:struct:`~test_services::test_service::Triangle`

   .. rust:fn:: area_call(&self) -> krpc::Result<f64>

      A method named after the C++ call helper of :rust:fn:`~test_services::test_service::Circle::area`.

   

   .. rust:fn:: describe(&self) -> krpc::Result<String>

      A description of the shape.

   

   .. rust:fn:: kind_of(connection: &krpc::Connection, shape: &Shape) -> krpc::Result<String>

      The kind of a shape.

      :param shape: The shape.
   

   .. rust:fn:: name(&self) -> krpc::Result<String>
              set_name(&self, value: &str) -> krpc::Result<()>

      The name of the shape.

      :Property: Can be read or written
   



.. rust:struct:: Stream

   A class named Stream.



.. rust:struct:: String

   A class named String.



.. rust:struct:: TestClass

   Class documentation string.

   .. rust:fn:: echo_nullable_object(&self, value: Option<&TestClass>) -> krpc::Result<Option<TestClass>>



      :param value:
   

   .. rust:fn:: float_to_string(&self, x: f32) -> krpc::Result<String>



      :param x:
   

   .. rust:fn:: get_value(&self) -> krpc::Result<String>

      Method documentation string.

   

   .. rust:fn:: int_property(&self) -> krpc::Result<i32>
              set_int_property(&self, value: i32) -> krpc::Result<()>

      Property documentation string.

      :Property: Can be read or written
   

   .. rust:fn:: object_property(&self) -> krpc::Result<Option<TestClass>>
              set_object_property(&self, value: Option<&TestClass>) -> krpc::Result<()>

      A property of the object, holding another object.

      :Property: Can be read or written
      :returns: The other object, or ``None``.
   

   .. rust:fn:: object_to_string(&self, other: Option<&TestClass>) -> krpc::Result<String>



      :param other:
   

   .. rust:fn:: optional_arguments(&self, x: &str, y: Option<&str>, z: Option<&str>, obj: Option<Option<&TestClass>>) -> krpc::Result<String>



      :param x:
      :param y: Defaults to ``"foo"``, which ``None`` passes.
      :param z: Defaults to ``"bar"``, which ``None`` passes.
      :param obj: Defaults to null, which ``None`` passes.
   

   .. rust:fn:: static_method(connection: &krpc::Connection, a: Option<&str>, b: Option<&str>) -> krpc::Result<String>

      Returns static followed by *a* and *b*.

      :param a: The first string. Defaults to ``""``, which ``None`` passes.
      :param b: The second string. Defaults to ``""``, which ``None`` passes.
      :returns: The strings joined.
   

   .. rust:fn:: static_nullable_object(connection: &krpc::Connection, value: Option<&TestClass>) -> krpc::Result<Option<TestClass>>



      :param value:
   

   .. rust:fn:: static_optional_arguments(connection: &krpc::Connection, x: &str, y: Option<&str>, z: Option<&str>, obj: Option<Option<&TestClass>>) -> krpc::Result<String>



      :param x:
      :param y: Defaults to ``"foo"``, which ``None`` passes.
      :param z: Defaults to ``"bar"``, which ``None`` passes.
      :param obj: Defaults to null, which ``None`` passes.
   

   .. rust:fn:: set_string_property_private_get(&self, value: &str) -> krpc::Result<()>



      :Property: Write-only, cannot be read
   

   .. rust:fn:: string_property_private_set(&self) -> krpc::Result<String>



      :Property: Read-only, cannot be set
   



.. rust:struct:: TestServiceConnection

   A class named after the connection type of the generated Python module.



.. rust:struct:: Triangle

   A second class derived from :rust:struct:`~test_services::test_service::Shape`.

   | Base class: :rust:struct:`~test_services::test_service::Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :rust:struct:`~test_services::test_service::Shape`: :rust:fn:`area_call <test_services::test_service::Shape::area_call>`, :rust:fn:`describe <test_services::test_service::Shape::describe>`, :rust:fn:`name <test_services::test_service::Shape::name>`, :rust:fn:`set_name <test_services::test_service::Shape::set_name>`



.. rust:struct:: Tuple

   A class named Tuple.



.. rust:struct:: TypeSpecs

   A class named TypeSpecs.



.. rust:struct:: Uint64

   A class named UInt64.



.. rust:enum:: DeprecatedEnum

   .. warning:: Deprecated. Use :rust:enum:`~test_services::test_service::TestEnum` instead.

   Deprecated enum documentation string.


   .. rust:variant:: ValueA

      Deprecated enum ValueA documentation string.


   .. rust:variant:: ValueB

      .. warning:: Deprecated. Use :rust:variant:`~test_services::test_service::DeprecatedEnum::ValueA` instead.

      Deprecated enum ValueB documentation string.



.. rust:enum:: NamesEnum

   An enumeration whose values are named after names in the generated code.


   .. rust:variant:: Mro

      A value named after the method of a Python class that Enum reserves.


   .. rust:variant:: ToString

      A value named after a member of a JavaScript object.



.. rust:enum:: PartlyDeprecatedEnum

   Partly deprecated enum documentation string.


   .. rust:variant:: ValueA

      Partly deprecated enum ValueA documentation string.


   .. rust:variant:: ValueB

      .. warning:: Deprecated. Use :rust:variant:`~test_services::test_service::PartlyDeprecatedEnum::ValueA` instead.

      Partly deprecated enum ValueB documentation string.



.. rust:enum:: SparseEnum

   Enum with sparse, unordered and negative values.


   .. rust:variant:: ValueA




   .. rust:variant:: ValueB




   .. rust:variant:: ValueC





.. rust:enum:: TestEnum

   Enum documentation string.


   .. rust:variant:: ValueA

      Enum ValueA documentation string.


   .. rust:variant:: ValueB

      Enum ValueB documentation string.


   .. rust:variant:: ValueC

      Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
      :math:`\frac{1}{2} \rho v^{2}`.



.. rust:struct:: TestFlags

   Flags documentation string.

   A set of :ref:`flags <rust-client-flags>`, whose constants combine with ``|``.


   .. rust:const:: NONE: TestFlags

      Flags None documentation string.


   .. rust:const:: VALUE_A: TestFlags

      Flags ValueA documentation string.


   .. rust:const:: VALUE_AB: TestFlags

      Flags ValueAB documentation string.


   .. rust:const:: VALUE_B: TestFlags

      Flags ValueB documentation string.


   .. rust:const:: VALUE_C: TestFlags

      Flags ValueC documentation string.



.. rust:struct:: DeprecatedStruct

   .. warning:: Deprecated. Use :rust:struct:`~test_services::test_service::TestStruct` instead.

   Deprecated struct documentation string.


   .. rust:field:: value: i32

      Deprecated struct Value documentation string.

   .. rust:field:: old_value: i32

      .. warning:: Deprecated. Use :rust:field:`~test_services::test_service::DeprecatedStruct::value` instead.

      Deprecated struct OldValue documentation string.


.. rust:struct:: NamesStruct

   A structure whose fields are named after names in the generated code.


   .. rust:field:: other: i32

      A value.

   .. rust:field:: result: i32

      A value.

   .. rust:field:: java: i32

      A value.

   .. rust:field:: krpc: i32

      A value.

   .. rust:field:: class: i32

      A value.

   .. rust:field:: bound: i32

      A value named after the class of static methods bound to a connection.


.. rust:struct:: PartlyDeprecatedStruct

   Partly deprecated struct documentation string.


   .. rust:field:: value: i32

      Partly deprecated struct Value documentation string.

   .. rust:field:: old_value: i32

      .. warning:: Deprecated. Use :rust:field:`~test_services::test_service::PartlyDeprecatedStruct::value` instead.

      Partly deprecated struct OldValue documentation string.


.. rust:struct:: TestBranch

   A branch, which holds its leaves.


   .. rust:field:: name: String



   .. rust:field:: leaves: Vec<TestLeaf>




.. rust:struct:: TestFlagsStruct

   Flags struct documentation string.


   .. rust:field:: flags_field: TestFlags




.. rust:struct:: TestGrid

   A grid of cells, each of which is a grid.


   .. rust:field:: name: String



   .. rust:field:: cells: Vec<Vec<TestGrid>>




.. rust:struct:: TestLeaf

   A leaf, which holds a branch.


   .. rust:field:: value: i32



   .. rust:field:: branch: TestBranch




.. rust:struct:: TestNestedNullableStruct

   Nested nullable struct documentation string.


   .. rust:field:: list_field: Vec<Option<TestClass>>



   .. rust:field:: string_field: String




.. rust:struct:: TestNestedStruct

   Nested struct documentation string.


   .. rust:field:: struct_field: TestStruct



   .. rust:field:: object_field: TestClass



   .. rust:field:: string_field: String




.. rust:struct:: TestNullableStruct

   Nullable struct documentation string.


   .. rust:field:: int_field: i32



   .. rust:field:: nullable_int_field: Option<i32>



   .. rust:field:: nullable_enum_field: Option<TestEnum>



   .. rust:field:: nullable_string_field: Option<String>



   .. rust:field:: nullable_object_field: Option<TestClass>




.. rust:struct:: TestStruct

   Struct documentation string.


   .. rust:field:: int_field: i32

      Struct IntField documentation string.

   .. rust:field:: string_field: String



   .. rust:field:: enum_field: TestEnum



   .. rust:field:: list_field: Vec<i32>




.. rust:struct:: TestTree

   A node of a tree, which holds its children.


   .. rust:field:: value: i32



   .. rust:field:: children: Vec<TestTree>




.. rust:struct:: CustomError



   Returned in a ``krpc::Error``, which ``error.is::<CustomError>()`` matches and ``error.downcast::<CustomError>()`` converts.



.. rust:struct:: DeprecatedError

   .. warning:: Deprecated. Use :rust:struct:`~test_services::test_service::CustomError` instead.

   Deprecated exception documentation string.

   Returned in a ``krpc::Error``, which ``error.is::<DeprecatedError>()`` matches and ``error.downcast::<DeprecatedError>()`` converts.



.. rust:struct:: RuntimeError

   An exception named RuntimeError.

   Returned in a ``krpc::Error``, which ``error.is::<RuntimeError>()`` matches and ``error.downcast::<RuntimeError>()`` converts.
