.. default-domain:: go
.. highlight:: go

.. go:package:: testservice
   :no-index:


.. go:package:: testservice

.. go:type:: Service

   Service documentation string.

   Made with ``New(conn)`` in package ``testservice``.

   .. go:method:: AccessorGameScenesProperty(ctx context.Context) (int32, error)
                  SetAccessorGameScenesProperty(ctx context.Context, value int32) error

      A property whose getter is available in fewer game scenes than its setter.

      :Property: Can be read or written
      :rtype: ``int32``
      :Game Scenes: getter: Flight; setter: All

   .. go:method:: AddMultipleValues(ctx context.Context, x float32, y int32, z int64) (string, error)



      :param x:
      :param y:
      :param z:
      :rtype: ``string``
   

   .. go:method:: AddToObjectDictionary(ctx context.Context, d map[string]TestClass, key string) (map[string]TestClass, error)



      :param d:
      :param key:
      :rtype: ``map[string]TestClass``
   

   .. go:method:: AddToObjectList(ctx context.Context, l []TestClass, value string) ([]TestClass, error)



      :param l:
      :param value:
      :rtype: ``[]TestClass``
   

   .. go:method:: AddToObjectSet(ctx context.Context, h map[TestClass]struct{}, value string) (map[TestClass]struct{}, error)



      :param h:
      :param value:
      :rtype: ``map[TestClass]struct{}``
   

   .. go:method:: BlockingProcedure(ctx context.Context, n int32, opts ...BlockingProcedureOption) (int32, error)



      :param n:
      :param sum: Pass it with ``WithSum``. Defaults to ``0``.
      :rtype: ``int32``
   
      :Multi-Tick: May take more than one game update to complete.

   .. go:method:: BoolToString(ctx context.Context, value bool) (string, error)



      :param value:
      :rtype: ``string``
   

   .. go:method:: BytesDefault(ctx context.Context, opts ...BytesDefaultOption) ([]byte, error)



      :param x: Pass it with ``WithBytesDefaultX``. Defaults to ``[]byte{0xca, 0xfe}``.
      :rtype: ``[]byte``
   

   .. go:method:: BytesToHexString(ctx context.Context, value []byte) (string, error)



      :param value:
      :rtype: ``string``
   

   .. go:method:: Count(ctx context.Context) (int32, error)

      A procedure whose C++ helpers are named as the procedures declared after it.

      :rtype: ``int32``
   

   .. go:method:: CountCall(ctx context.Context) (int32, error)

      A procedure named after the C++ call helper of Count.

      :rtype: ``int32``
   

   .. go:method:: CountCallTemplate(ctx context.Context) (int32, error)

      A procedure named after the C++ call template helper of Count.

      :rtype: ``int32``
   

   .. go:method:: Counter(ctx context.Context, opts ...CounterOption) (int32, error)



      :param id: Pass it with ``WithId``. Defaults to ``""``.
      :param divisor: Pass it with ``WithDivisor``. Defaults to ``1``.
      :rtype: ``int32``
   

   .. go:method:: CounterStruct(ctx context.Context, opts ...CounterStructOption) (TestStruct, error)

      Returns a struct whose IntField counts the number of times it has been called,
      so that a stream on it changes on every update.

      :param id: Pass it with ``WithId``. Defaults to ``""``.
      :rtype: :go:type:`~testservice.TestStruct`
   

   .. go:method:: CreateCircle(ctx context.Context, name string, radius float64) (Circle, error)

      A new circle.

      :param name:
      :param radius:
      :rtype: :go:type:`~testservice.Circle`
   

   .. go:method:: CreateDeprecatedClass(ctx context.Context) (DeprecatedClass, error)

      .. warning:: Deprecated. Use :go:meth:`~testservice.Service.CreateTestObject` instead.

      Create an instance of a deprecated class documentation string.

      :rtype: :go:type:`~testservice.DeprecatedClass`
   

   .. go:method:: CreateObject(ctx context.Context, name string) (Object, error)

      A new object of the class named Object.

      :param name: The name of the object.
      :returns: The object.
      :rtype: :go:type:`~testservice.Object`
   

   .. go:method:: CreateTestObject(ctx context.Context, value string) (TestClass, error)



      :param value:
      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: CreateTriangle(ctx context.Context, name string) (Triangle, error)

      A new triangle.

      :param name:
      :rtype: :go:type:`~testservice.Triangle`
   

   .. go:method:: DeprecatedAccessorsProperty(ctx context.Context) (int32, error)
                  SetDeprecatedAccessorsProperty(ctx context.Context, value int32) error

      .. warning:: Deprecated (getter). Use :go:meth:`~testservice.Service.StringProperty` instead.

      .. warning:: Deprecated (setter). Set :go:meth:`~testservice.Service.StringProperty` instead.

      A deprecated property whose setter gives its own reason.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: DeprecatedProcedure(ctx context.Context, value float32) (string, error)

      .. warning:: Deprecated. Use :go:meth:`~testservice.Service.FloatToString` instead.

      Deprecated procedure documentation string.

      :param value:
      :rtype: ``string``
   

   .. go:method:: DeprecatedProcedureNoMessage(ctx context.Context, value float32) (string, error)

      .. warning:: Deprecated.

      Deprecated procedure with no reason documentation string.

      :param value:
      :rtype: ``string``
   

   .. go:method:: DeprecatedProperty(ctx context.Context) (string, error)
                  SetDeprecatedProperty(ctx context.Context, value string) error

      .. warning:: Deprecated. Use :go:meth:`~testservice.Service.StringProperty` instead.

      Deprecated property documentation string.

      :Property: Can be read or written
      :rtype: ``string``
   

   .. go:method:: DeprecatedSetterProperty(ctx context.Context) (int32, error)
                  SetDeprecatedSetterProperty(ctx context.Context, value int32) error

      .. warning:: Deprecated (setter). Use :go:meth:`~testservice.Service.StringProperty` instead.

      A property whose setter alone is deprecated.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: DeprecatedStructProcedure(ctx context.Context) (DeprecatedStruct, error)

      .. warning:: Deprecated. Use :go:type:`~testservice.TestStruct` instead.

      Procedure returning a deprecated struct documentation string.

      :rtype: :go:type:`~testservice.DeprecatedStruct`
   

   .. go:method:: DescribeShape(ctx context.Context, shape Shape) (string, error)

      The description of a shape.

      :param shape:
      :rtype: ``string``
   

   .. go:method:: DictionaryDefault(ctx context.Context, opts ...DictionaryDefaultOption) (map[int32]bool, error)



      :param x: Pass it with ``WithDictionaryDefaultX``. Defaults to ``map[int32]bool{1: false, 2: true}``.
      :rtype: ``map[int32]bool``
   

   .. go:method:: DoubleSpecialDefaults(ctx context.Context, opts ...DoubleSpecialDefaultsOption) ([]float64, error)

      Procedure whose defaults are the special values of double.

      :param nan: Pass it with ``WithDoubleSpecialDefaultsNan``. Defaults to ``math.NaN()``.
      :param infinity: Pass it with ``WithDoubleSpecialDefaultsInfinity``. Defaults to ``math.Inf(1)``.
      :param negativeInfinity: Pass it with ``WithDoubleSpecialDefaultsNegativeInfinity``. Defaults to ``math.Inf(-1)``.
      :param maximum: Pass it with ``WithDoubleSpecialDefaultsMaximum``. Defaults to ``math.MaxFloat64``.
      :param lowest: Pass it with ``WithDoubleSpecialDefaultsLowest``. Defaults to ``-math.MaxFloat64``.
      :rtype: ``[]float64``
   

   .. go:method:: DoubleToString(ctx context.Context, value float64) (string, error)



      :param value:
      :rtype: ``string``
   

   .. go:method:: DumpExpressionTree(ctx context.Context, expression krpc.Expression) (string, error)

      The expression tree of a function, as text.

      :param expression:
      :rtype: ``string``
   

   .. go:method:: EchoBranch(ctx context.Context, value TestBranch) (TestBranch, error)



      :param value:
      :rtype: :go:type:`~testservice.TestBranch`
   

   .. go:method:: EchoDictionaryOfNullableObjects(ctx context.Context, d map[string]TestClass) (map[string]TestClass, error)



      :param d:
      :rtype: ``map[string]TestClass``
   

   .. go:method:: EchoGrid(ctx context.Context, value TestGrid) (TestGrid, error)



      :param value:
      :rtype: :go:type:`~testservice.TestGrid`
   

   .. go:method:: EchoListOfNullableInts(ctx context.Context, l []*int32) ([]*int32, error)



      :param l:
      :rtype: ``[]*int32``
   

   .. go:method:: EchoListOfNullableObjects(ctx context.Context, l []TestClass) ([]TestClass, error)



      :param l:
      :rtype: ``[]TestClass``
   

   .. go:method:: EchoNestedListOfNullableObjects(ctx context.Context, l [][]TestClass) ([][]TestClass, error)



      :param l:
      :rtype: ``[][]TestClass``
   

   .. go:method:: EchoNestedNullableStruct(ctx context.Context, value TestNestedNullableStruct) (TestNestedNullableStruct, error)



      :param value:
      :rtype: :go:type:`~testservice.TestNestedNullableStruct`
   

   .. go:method:: EchoNullableBool(ctx context.Context, value *bool) (*bool, error)



      :param value:
      :rtype: ``*bool``
   

   .. go:method:: EchoNullableBytes(ctx context.Context, value *[]byte) (*[]byte, error)



      :param value:
      :rtype: ``*[]byte``
   

   .. go:method:: EchoNullableDictionary(ctx context.Context, d *map[string]int32) (*map[string]int32, error)



      :param d:
      :rtype: ``*map[string]int32``
   

   .. go:method:: EchoNullableDouble(ctx context.Context, value *float64) (*float64, error)



      :param value:
      :rtype: ``*float64``
   

   .. go:method:: EchoNullableEnum(ctx context.Context, x *TestEnum) (*TestEnum, error)



      :param x:
      :rtype: pointer to :go:type:`~testservice.TestEnum`, nil for null
   

   .. go:method:: EchoNullableFlags(ctx context.Context, x *TestFlags) (*TestFlags, error)



      :param x:
      :rtype: pointer to :go:type:`~testservice.TestFlags`, nil for null
   

   .. go:method:: EchoNullableFloat(ctx context.Context, value *float32) (*float32, error)



      :param value:
      :rtype: ``*float32``
   

   .. go:method:: EchoNullableInt(ctx context.Context, value *int32) (*int32, error)

      Returns the given value.

      :param value: The value, or ``nil``.
      :returns: The value.
      :rtype: ``*int32``
   

   .. go:method:: EchoNullableList(ctx context.Context, l *[]int32) (*[]int32, error)



      :param l:
      :rtype: ``*[]int32``
   

   .. go:method:: EchoNullableLong(ctx context.Context, value *int64) (*int64, error)



      :param value:
      :rtype: ``*int64``
   

   .. go:method:: EchoNullableSet(ctx context.Context, h *map[int32]struct{}) (*map[int32]struct{}, error)



      :param h:
      :rtype: ``*map[int32]struct{}``
   

   .. go:method:: EchoNullableString(ctx context.Context, value *string) (*string, error)



      :param value:
      :rtype: ``*string``
   

   .. go:method:: EchoNullableTuple(ctx context.Context, t *krpc.Tuple2[int32, int64]) (*krpc.Tuple2[int32, int64], error)



      :param t:
      :rtype: ``*krpc.Tuple2[int32, int64]``
   

   .. go:method:: EchoNullableUInt(ctx context.Context, value *uint32) (*uint32, error)



      :param value:
      :rtype: ``*uint32``
   

   .. go:method:: EchoNullableULong(ctx context.Context, value *uint64) (*uint64, error)



      :param value:
      :rtype: ``*uint64``
   

   .. go:method:: EchoShape(ctx context.Context, shape Shape) (Shape, error)

      Returns the shape it is given, as a shape.

      :param shape:
      :rtype: :go:type:`~testservice.Shape`
   

   .. go:method:: EchoShapes(ctx context.Context, shapes []Shape) ([]Shape, error)

      Returns the shapes it is given, as shapes.

      :param shapes:
      :rtype: ``[]Shape``
   

   .. go:method:: EchoStringSet(ctx context.Context, h map[string]struct{}) (map[string]struct{}, error)



      :param h:
      :rtype: ``map[string]struct{}``
   

   .. go:method:: EchoTestObject(ctx context.Context, value TestClass) (TestClass, error)



      :param value:
      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: EchoTree(ctx context.Context, value TestTree) (TestTree, error)



      :param value:
      :rtype: :go:type:`~testservice.TestTree`
   

   .. go:method:: EchoTupleWithANullableObject(ctx context.Context, t krpc.Tuple2[int32, TestClass]) (krpc.Tuple2[int32, TestClass], error)



      :param t:
      :rtype: ``krpc.Tuple2[int32, TestClass]``
   

   .. go:method:: EmptyListDefault(ctx context.Context, opts ...EmptyListDefaultOption) ([]string, error)



      :param x: Pass it with ``WithEmptyListDefaultX``. Defaults to ``[]string{}``.
      :rtype: ``[]string``
   

   .. go:method:: EnumDefault(ctx context.Context, opts ...EnumDefaultOption) (TestEnum, error)



      :param x: Pass it with ``WithEnumDefaultX``. Defaults to ``TestEnumValueC``.
      :rtype: :go:type:`~testservice.TestEnum`
   

   .. go:method:: EnumEcho(ctx context.Context, x TestEnum) (TestEnum, error)



      :param x:
      :rtype: :go:type:`~testservice.TestEnum`
   

   .. go:method:: EnumListDefault(ctx context.Context, opts ...EnumListDefaultOption) ([]TestEnum, error)



      :param x: Pass it with ``WithEnumListDefaultX``. Defaults to ``[]TestEnum{TestEnumValueB, TestEnumValueC}``.
      :rtype: ``[]TestEnum``
   

   .. go:method:: EnumToString(ctx context.Context, x TestEnum) (string, error)



      :param x:
      :rtype: ``string``
   

   .. go:method:: FlagsDefault(ctx context.Context, opts ...FlagsDefaultOption) (TestFlags, error)



      :param x: Pass it with ``WithFlagsDefaultX``. Defaults to ``TestFlagsValueA | TestFlagsValueC``.
      :rtype: :go:type:`~testservice.TestFlags`
   

   .. go:method:: FlagsEcho(ctx context.Context, x TestFlags) (TestFlags, error)



      :param x:
      :rtype: :go:type:`~testservice.TestFlags`
   

   .. go:method:: FlagsListEcho(ctx context.Context, x []TestFlags) ([]TestFlags, error)



      :param x:
      :rtype: ``[]TestFlags``
   

   .. go:method:: FlagsStructEcho(ctx context.Context, x TestFlagsStruct) (TestFlagsStruct, error)



      :param x:
      :rtype: :go:type:`~testservice.TestFlagsStruct`
   

   .. go:method:: FlagsToInt(ctx context.Context, x TestFlags) (int32, error)



      :param x:
      :rtype: ``int32``
   

   .. go:method:: FloatSpecialDefaults(ctx context.Context, opts ...FloatSpecialDefaultsOption) ([]float32, error)

      Procedure whose defaults are the special values of float, plus a finite fraction
      that no float can hold exactly and a whole number.

      :param nan: Pass it with ``WithFloatSpecialDefaultsNan``. Defaults to ``float32(math.NaN())``.
      :param infinity: Pass it with ``WithFloatSpecialDefaultsInfinity``. Defaults to ``float32(math.Inf(1))``.
      :param negativeInfinity: Pass it with ``WithFloatSpecialDefaultsNegativeInfinity``. Defaults to ``float32(math.Inf(-1))``.
      :param maximum: Pass it with ``WithFloatSpecialDefaultsMaximum``. Defaults to ``math.MaxFloat32``.
      :param lowest: Pass it with ``WithFloatSpecialDefaultsLowest``. Defaults to ``-math.MaxFloat32``.
      :param fraction: Pass it with ``WithFraction``. Defaults to ``0.1``.
      :param whole: Pass it with ``WithWhole``. Defaults to ``10.0``.
      :rtype: ``[]float32``
   

   .. go:method:: FloatToString(ctx context.Context, value float32) (string, error)

      Procedure documentation string.

      :param value:
      :rtype: ``string``
   

   .. go:method:: HexStringToBytes(ctx context.Context, value string) ([]byte, error)



      :param value:
      :rtype: ``[]byte``
   

   .. go:method:: IncrementDictionary(ctx context.Context, d map[string]int32) (map[string]int32, error)



      :param d:
      :rtype: ``map[string]int32``
   

   .. go:method:: IncrementList(ctx context.Context, l []int32) ([]int32, error)



      :param l:
      :rtype: ``[]int32``
   

   .. go:method:: IncrementListOfStructs(ctx context.Context, l []TestStruct) ([]TestStruct, error)



      :param l:
      :rtype: ``[]TestStruct``
   

   .. go:method:: IncrementNestedCollection(ctx context.Context, d map[string][]int32) (map[string][]int32, error)



      :param d:
      :rtype: ``map[string][]int32``
   

   .. go:method:: IncrementSet(ctx context.Context, h map[int32]struct{}) (map[int32]struct{}, error)



      :param h:
      :rtype: ``map[int32]struct{}``
   

   .. go:method:: IncrementTuple(ctx context.Context, t krpc.Tuple2[int32, int64]) (krpc.Tuple2[int32, int64], error)



      :param t:
      :rtype: ``krpc.Tuple2[int32, int64]``
   

   .. go:method:: Int32SpecialDefaults(ctx context.Context, opts ...Int32SpecialDefaultsOption) ([]int32, error)

      Procedure whose defaults are the extremes of int.

      :param maximum: Pass it with ``WithInt32SpecialDefaultsMaximum``. Defaults to ``math.MaxInt32``.
      :param minimum: Pass it with ``WithInt32SpecialDefaultsMinimum``. Defaults to ``math.MinInt32``.
      :rtype: ``[]int32``
   

   .. go:method:: Int32ToString(ctx context.Context, value int32) (string, error)



      :param value:
      :rtype: ``string``
   

   .. go:method:: Int64SpecialDefaults(ctx context.Context, opts ...Int64SpecialDefaultsOption) ([]int64, error)

      Procedure whose defaults are the extremes of long.

      :param maximum: Pass it with ``WithInt64SpecialDefaultsMaximum``. Defaults to ``math.MaxInt64``.
      :param minimum: Pass it with ``WithInt64SpecialDefaultsMinimum``. Defaults to ``math.MinInt64``.
      :rtype: ``[]int64``
   

   .. go:method:: Int64ToString(ctx context.Context, value int64) (string, error)



      :param value:
      :rtype: ``string``
   

   .. go:method:: IntToFlags(ctx context.Context, x int32) (TestFlags, error)



      :param x:
      :rtype: :go:type:`~testservice.TestFlags`
   

   .. go:method:: IntToSparseEnum(ctx context.Context, x int32) (SparseEnum, error)



      :param x:
      :rtype: :go:type:`~testservice.SparseEnum`
   

   .. go:method:: JoinWithAtSign(ctx context.Context, firstValue string, from string) (string, error)

      Returns *firstValue* and *from* joined by an at
      sign, e.g. ``name@host``. The parameter names are:

      * a name in camel case, and
      * a name that is a keyword in some languages.

      :param firstValue: The string before the at sign.
      :param from: The string after the at sign.
      :returns: The strings joined.
      :rtype: ``string``
   

   .. go:method:: Level(ctx context.Context) (int32, error)
                  SetLevel(ctx context.Context, value int32) error

      A property whose C++ helpers are named as the procedures declared after it.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: LevelCall(ctx context.Context) (int32, error)

      A procedure named after the C++ call helper of the getter of Level.

      :rtype: ``int32``
   

   .. go:method:: ListDefault(ctx context.Context, opts ...ListDefaultOption) ([]int32, error)



      :param x: Pass it with ``WithListDefaultX``. Defaults to ``[]int32{1, 2, 3}``.
      :rtype: ``[]int32``
   

   .. go:method:: NestedStructEcho(ctx context.Context, x TestNestedStruct) (TestNestedStruct, error)



      :param x:
      :rtype: :go:type:`~testservice.TestNestedStruct`
   

   .. go:method:: NotNullableObject(ctx context.Context, value TestClass) (TestClass, error)



      :param value:
      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: NotStreamableGetterProperty(ctx context.Context) (int32, error)
                  SetNotStreamableGetterProperty(ctx context.Context, value int32) error

      A property whose getter alone a stream cannot call.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: NotStreamableProcedure(ctx context.Context) (int32, error)

      A procedure that a stream cannot call.

      :rtype: ``int32``
   

   .. go:method:: NullDefault(ctx context.Context, opts ...NullDefaultOption) (string, error)



      :param obj: Pass it with ``WithObj``. Defaults to ``nil``.
      :rtype: ``string``
   

   .. go:method:: NullableObject(ctx context.Context) (TestClass, error)
                  SetNullableObject(ctx context.Context, value TestClass) error



      :Property: Can be read or written
      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: NullableStructEcho(ctx context.Context, x TestNullableStruct) (TestNullableStruct, error)



      :param x:
      :rtype: :go:type:`~testservice.TestNullableStruct`
   

   .. go:method:: ObjectProperty(ctx context.Context) (TestClass, error)
                  SetObjectProperty(ctx context.Context, value TestClass) error

      A property holding an object.

      :Property: Can be read or written
      :returns: The object, or ``nil``.
      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: OnTimer(ctx context.Context, milliseconds uint32, opts ...OnTimerOption) (*krpc.Event, error)



      :param milliseconds:
      :param repeats: Pass it with ``WithRepeats``. Defaults to ``1``.
      :rtype: :go:type:`~krpc.Event`
   

   .. go:method:: OptionalArguments(ctx context.Context, x string, opts ...OptionalArgumentsOption) (string, error)



      :param x:
      :param y: Pass it with ``WithOptionalArgumentsY``. Defaults to ``"foo"``.
      :param z: Pass it with ``WithZ``. Defaults to ``"bar"``.
      :param obj: Pass it with ``WithObj``. Defaults to ``nil``.
      :rtype: ``string``
   

   .. go:method:: PartlyDeprecatedStructProcedure(ctx context.Context) (PartlyDeprecatedStruct, error)

      Procedure returning a partly deprecated struct documentation string.

      :rtype: :go:type:`~testservice.PartlyDeprecatedStruct`
   

   .. go:method:: RemoveEventAfter(ctx context.Context, milliseconds uint32) (*krpc.Event, error)



      :param milliseconds:
      :rtype: :go:type:`~krpc.Event`
   

   .. go:method:: RemoveTestObject(ctx context.Context, value TestClass) error



      :param value:
   

   .. go:method:: ResetCustomExceptionLater(ctx context.Context) error



   

   .. go:method:: ResetInvalidOperationExceptionLater(ctx context.Context) error



   

   .. go:method:: ReturnNullWhenNotAllowed(ctx context.Context) (TestClass, error)



      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: ScalarDefault(ctx context.Context, opts ...ScalarDefaultOption) (int32, error)



      :param x: Pass it with ``WithScalarDefaultX``. Defaults to ``42``.
      :rtype: ``int32``
   

   .. go:method:: Service(ctx context.Context) (int32, error)

      A procedure named Service, as the C# client names the class of a service.

      :rtype: ``int32``
   

   .. go:method:: SetDefault(ctx context.Context, opts ...SetDefaultOption) (map[int32]struct{}, error)



      :param x: Pass it with ``WithSetDefaultX``. Defaults to ``map[int32]struct{}{1: {}, 2: {}, 3: {}}``.
      :rtype: ``map[int32]struct{}``
   

   .. go:method:: SetLevelCall(ctx context.Context) (int32, error)

      A procedure named after the C++ call helper of the setter of Level.

      :rtype: ``int32``
   

   .. go:method:: SetterOperationProperty(ctx context.Context) (int32, error)
                  SetSetterOperationProperty(ctx context.Context, value int32) error

      A property whose setter is an operation.

      :Property: Can be read or written
      :rtype: ``int32``
   
      :Multi-Tick: Setting it may take more than one game update to complete.

   .. go:method:: SomeGameScenesProcedure(ctx context.Context) error

      A procedure available in some game scenes.

      :Game Scenes: Space Center, Flight

   .. go:method:: SparseEnumToInt(ctx context.Context, x SparseEnum) (int32, error)



      :param x:
      :rtype: ``int32``
   

   .. go:method:: StringDefault(ctx context.Context, opts ...StringDefaultOption) (string, error)



      :param x: Pass it with ``WithStringDefaultX``. Defaults to ``"foo"``.
      :rtype: ``string``
   

   .. go:method:: StringProperty(ctx context.Context) (string, error)
                  SetStringProperty(ctx context.Context, value string) error

      Property documentation string.

      :Property: Can be read or written
      :rtype: ``string``
   

   .. go:method:: SetStringPropertyPrivateGet(ctx context.Context, value string) error



      :Property: Write-only, cannot be read
      :rtype: ``string``
   

   .. go:method:: StringPropertyPrivateSet(ctx context.Context) (string, error)



      :Property: Read-only, cannot be set
      :rtype: ``string``
   

   .. go:method:: StringToBool(ctx context.Context, value string) (bool, error)



      :param value:
      :rtype: ``bool``
   

   .. go:method:: StringToDouble(ctx context.Context, value string) (float64, error)



      :param value:
      :rtype: ``float64``
   

   .. go:method:: StringToEnum(ctx context.Context, value string) (TestEnum, error)



      :param value:
      :rtype: :go:type:`~testservice.TestEnum`
   

   .. go:method:: StringToFloat(ctx context.Context, value string) (float32, error)



      :param value:
      :rtype: ``float32``
   

   .. go:method:: StringToInt32(ctx context.Context, value string) (int32, error)



      :param value:
      :rtype: ``int32``
   

   .. go:method:: StringToInt64(ctx context.Context, value string) (int64, error)



      :param value:
      :rtype: ``int64``
   

   .. go:method:: StringToUInt32(ctx context.Context, value string) (uint32, error)



      :param value:
      :rtype: ``uint32``
   

   .. go:method:: StringToUInt64(ctx context.Context, value string) (uint64, error)



      :param value:
      :rtype: ``uint64``
   

   .. go:method:: StructDefault(ctx context.Context, opts ...StructDefaultOption) (TestStruct, error)



      :param x: Pass it with ``WithStructDefaultX``. Defaults to ``TestStruct{42, "alpha", TestEnumValueB, []int32{1, 2, 3}}``.
      :rtype: :go:type:`~testservice.TestStruct`
   

   .. go:method:: StructEcho(ctx context.Context, x TestStruct) (TestStruct, error)



      :param x:
      :rtype: :go:type:`~testservice.TestStruct`
   

   .. go:method:: StructEchoNullable(ctx context.Context, x *TestStruct) (*TestStruct, error)



      :param x:
      :rtype: pointer to :go:type:`~testservice.TestStruct`, nil for null
   

   .. go:method:: SwapObjectTuple(ctx context.Context, t [2]TestClass) ([2]TestClass, error)



      :param t:
      :rtype: ``[2]TestClass``
   

   .. go:method:: ThrowArgumentException(ctx context.Context) (int32, error)



      :rtype: ``int32``
   

   .. go:method:: ThrowArgumentNullException(ctx context.Context, foo string) (int32, error)



      :param foo:
      :rtype: ``int32``
   

   .. go:method:: ThrowArgumentOutOfRangeException(ctx context.Context, foo int32) (int32, error)



      :param foo:
      :rtype: ``int32``
   

   .. go:method:: ThrowCustomException(ctx context.Context) (int32, error)

      Throws a :go:type:`~testservice.CustomError`.

      :rtype: ``int32``
   

      .. note::

         Links to each kind of member: :go:pkg:`testservice`, :go:type:`~testservice.TestClass`,
         :go:type:`~testservice.TestEnum`, :go:type:`~testservice.TestStruct`, :go:type:`~krpc.InvalidOperationError`,
         :go:meth:`~testservice.Service.FloatToString`, :go:meth:`~testservice.Service.StringProperty`,
         :go:meth:`~testservice.Service.SetStringPropertyPrivateGet`, :go:meth:`~testservice.TestClass.FloatToString`,
         :go:func:`~testservice.TestClassStaticMethod`, :go:meth:`~testservice.TestClass.IntProperty`,
         :go:meth:`~testservice.TestClass.SetStringPropertyPrivateGet`, :go:const:`~testservice.TestEnumValueA` and
         :go:field:`~testservice.TestStruct.IntField`.

   .. go:method:: ThrowCustomExceptionAfterYielding(ctx context.Context, yields int32) (int32, error)

      Throws a :go:type:`~testservice.CustomError` after waiting the given number of updates.

      :param yields:
      :rtype: ``int32``
   
      :Multi-Tick: May take more than one game update to complete.

   .. go:method:: ThrowCustomExceptionLater(ctx context.Context) (int32, error)



      :rtype: ``int32``
   

   .. go:method:: ThrowInvalidOperationException(ctx context.Context) (int32, error)



      :rtype: ``int32``
   

   .. go:method:: ThrowInvalidOperationExceptionLater(ctx context.Context) (int32, error)



      :rtype: ``int32``
   

   .. go:method:: ThrowMappedException(ctx context.Context, name string) (int32, error)

      Throws the system exception of the given name, which the server maps to the KRPC
      exception of that name.

      :param name:
      :rtype: ``int32``
   

   .. go:method:: TupleDefault(ctx context.Context, opts ...TupleDefaultOption) (krpc.Tuple2[int32, bool], error)



      :param x: Pass it with ``WithTupleDefaultX``. Defaults to ``krpc.Tuple2[int32, bool]{1, false}``.
      :rtype: ``krpc.Tuple2[int32, bool]``
   

   .. go:method:: UInt32ToString(ctx context.Context, value uint32) (string, error)



      :param value:
      :rtype: ``string``
   

   .. go:method:: UInt64ToString(ctx context.Context, value uint64) (string, error)



      :param value:
      :rtype: ``string``
   

   .. go:method:: Uint32SpecialDefaults(ctx context.Context, opts ...Uint32SpecialDefaultsOption) ([]uint32, error)

      Procedure whose default is the largest uint.

      :param maximum: Pass it with ``WithUint32SpecialDefaultsMaximum``. Defaults to ``math.MaxUint32``.
      :rtype: ``[]uint32``
   

   .. go:method:: Uint64SpecialDefaults(ctx context.Context, opts ...Uint64SpecialDefaultsOption) ([]uint64, error)

      Procedure whose default is the largest ulong.

      :param maximum: Pass it with ``WithUint64SpecialDefaultsMaximum``. Defaults to ``math.MaxUint64``.
      :rtype: ``[]uint64``
   

.. go:func:: WithA(value string) AOption

   Passes an optional argument, in place of its default, to :go:func:`~testservice.TestClassStaticMethod`.

.. go:func:: WithB(value string) BOption

   Passes an optional argument, in place of its default, to :go:func:`~testservice.TestClassStaticMethod`.

.. go:func:: WithBytesDefaultX(value []byte) BytesDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.BytesDefault`.

.. go:func:: WithDictionaryDefaultX(value map[int32]bool) DictionaryDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.DictionaryDefault`.

.. go:func:: WithDivisor(value int32) DivisorOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Counter`.

.. go:func:: WithDoubleSpecialDefaultsInfinity(value float64) DoubleSpecialDefaultsInfinityOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.DoubleSpecialDefaults`.

.. go:func:: WithDoubleSpecialDefaultsLowest(value float64) DoubleSpecialDefaultsLowestOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.DoubleSpecialDefaults`.

.. go:func:: WithDoubleSpecialDefaultsMaximum(value float64) DoubleSpecialDefaultsMaximumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.DoubleSpecialDefaults`.

.. go:func:: WithDoubleSpecialDefaultsNan(value float64) DoubleSpecialDefaultsNanOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.DoubleSpecialDefaults`.

.. go:func:: WithDoubleSpecialDefaultsNegativeInfinity(value float64) DoubleSpecialDefaultsNegativeInfinityOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.DoubleSpecialDefaults`.

.. go:func:: WithEmptyListDefaultX(value []string) EmptyListDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.EmptyListDefault`.

.. go:func:: WithEnumDefaultX(value TestEnum) EnumDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.EnumDefault`.

.. go:func:: WithEnumListDefaultX(value []TestEnum) EnumListDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.EnumListDefault`.

.. go:func:: WithFlagsDefaultX(value TestFlags) FlagsDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FlagsDefault`.

.. go:func:: WithFloatSpecialDefaultsInfinity(value float32) FloatSpecialDefaultsInfinityOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FloatSpecialDefaults`.

.. go:func:: WithFloatSpecialDefaultsLowest(value float32) FloatSpecialDefaultsLowestOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FloatSpecialDefaults`.

.. go:func:: WithFloatSpecialDefaultsMaximum(value float32) FloatSpecialDefaultsMaximumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FloatSpecialDefaults`.

.. go:func:: WithFloatSpecialDefaultsNan(value float32) FloatSpecialDefaultsNanOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FloatSpecialDefaults`.

.. go:func:: WithFloatSpecialDefaultsNegativeInfinity(value float32) FloatSpecialDefaultsNegativeInfinityOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FloatSpecialDefaults`.

.. go:func:: WithFraction(value float32) FractionOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FloatSpecialDefaults`.

.. go:func:: WithId(value string) IdOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Counter`, :go:meth:`~testservice.Service.CounterStruct`.

.. go:func:: WithInt32SpecialDefaultsMaximum(value int32) Int32SpecialDefaultsMaximumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Int32SpecialDefaults`.

.. go:func:: WithInt32SpecialDefaultsMinimum(value int32) Int32SpecialDefaultsMinimumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Int32SpecialDefaults`.

.. go:func:: WithInt64SpecialDefaultsMaximum(value int64) Int64SpecialDefaultsMaximumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Int64SpecialDefaults`.

.. go:func:: WithInt64SpecialDefaultsMinimum(value int64) Int64SpecialDefaultsMinimumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Int64SpecialDefaults`.

.. go:func:: WithListDefaultX(value []int32) ListDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.ListDefault`.

.. go:func:: WithNamesWithDefaultsX(value float64) NamesWithDefaultsXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Names.WithDefaults`.

.. go:func:: WithNamesWithDefaultsY(value int32) NamesWithDefaultsYOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Names.WithDefaults`.

.. go:func:: WithObj(value TestClass) ObjOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.NullDefault`, :go:meth:`~testservice.Service.OptionalArguments`, :go:meth:`~testservice.TestClass.OptionalArguments`, :go:func:`~testservice.TestClassStaticOptionalArguments`.

.. go:func:: WithOptionalArgumentsY(value string) OptionalArgumentsYOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.OptionalArguments`.

.. go:func:: WithRepeats(value uint32) RepeatsOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.OnTimer`.

.. go:func:: WithScalarDefaultX(value int32) ScalarDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.ScalarDefault`.

.. go:func:: WithSetDefaultX(value map[int32]struct{}) SetDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.SetDefault`.

.. go:func:: WithStringDefaultX(value string) StringDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.StringDefault`.

.. go:func:: WithStructDefaultX(value TestStruct) StructDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.StructDefault`.

.. go:func:: WithSum(value int32) SumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.BlockingProcedure`.

.. go:func:: WithTestClassOptionalArgumentsY(value string) TestClassOptionalArgumentsYOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.TestClass.OptionalArguments`.

.. go:func:: WithTestClassStaticOptionalArgumentsY(value string) TestClassStaticOptionalArgumentsYOption

   Passes an optional argument, in place of its default, to :go:func:`~testservice.TestClassStaticOptionalArguments`.

.. go:func:: WithTupleDefaultX(value krpc.Tuple2[int32, bool]) TupleDefaultXOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.TupleDefault`.

.. go:func:: WithUint32SpecialDefaultsMaximum(value uint32) Uint32SpecialDefaultsMaximumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Uint32SpecialDefaults`.

.. go:func:: WithUint64SpecialDefaultsMaximum(value uint64) Uint64SpecialDefaultsMaximumOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.Uint64SpecialDefaults`.

.. go:func:: WithWhole(value float32) WholeOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.FloatSpecialDefaults`.

.. go:func:: WithZ(value string) ZOption

   Passes an optional argument, in place of its default, to :go:meth:`~testservice.Service.OptionalArguments`, :go:meth:`~testservice.TestClass.OptionalArguments`, :go:func:`~testservice.TestClassStaticOptionalArguments`.



.. go:type:: Bound

   A class named after the class a class with static methods nests.



.. go:func:: BoundMake(ctx context.Context, conn *krpc.Connection) (int32, error)

   A static method, which gives the class its nested class of static methods.

   :rtype: ``int32``
   






.. go:type:: ByteString

   A class named ByteString.



.. go:type:: Circle

   A class derived from :go:type:`~testservice.Shape`.

   | Base class: :go:type:`~testservice.Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :go:type:`~testservice.Shape`: :go:meth:`AreaCall <testservice.Shape.AreaCall>`, :go:meth:`Describe <testservice.Shape.Describe>`, :go:meth:`Name <testservice.Shape.Name>`, :go:meth:`SetName <testservice.Shape.SetName>`

   .. go:method:: Area(ctx context.Context) (float64, error)

      The area of the circle, whose C++ stream helper is named apart from the method of
      the base class.

      :rtype: ``float64``
   

   .. go:method:: DescribeCall(ctx context.Context) (string, error)

      The description of the circle, named as the C++ call helper of the method of
      the base class, which is named apart from it.

      :rtype: ``string``
   

   .. go:method:: Radius(ctx context.Context) (float64, error)
                  SetRadius(ctx context.Context, value float64) error

      The radius of the circle.

      :Property: Can be read or written
      :rtype: ``float64``
   



.. go:func:: CircleUnit(ctx context.Context, conn *krpc.Connection, name string) (Circle, error)

   A new circle with a radius of one.

   :param name: The name of the circle.
   :rtype: :go:type:`~testservice.Circle`
   






.. go:type:: ClassBase

   A class named ClassBase.



.. go:type:: Client

   A class named Client.



.. go:type:: ClientService

   A class named after the alias of the service in the generated JavaScript.



.. go:type:: Connection

   A class named Connection.



.. go:type:: DeprecatedClass

   .. warning:: Deprecated. Use :go:type:`~testservice.TestClass` instead.

   Deprecated class documentation string.

   .. go:method:: DeprecatedMethod(ctx context.Context) (string, error)

      .. warning:: Deprecated. Use :go:meth:`~testservice.TestClass.GetValue` instead.

      Deprecated method documentation string.

      :rtype: ``string``
   

   .. go:method:: InheritedMethod(ctx context.Context) (string, error)

      Method with no deprecation of its own documentation string.

      :rtype: ``string``
   

   .. go:method:: InheritedProperty(ctx context.Context) (string, error)
                  SetInheritedProperty(ctx context.Context, value string) error

      Property with no deprecation of its own documentation string.

      :Property: Can be read or written
      :rtype: ``string``
   



.. go:func:: DeprecatedClassInheritedStaticMethod(ctx context.Context, conn *krpc.Connection) (string, error)

   Static method with no deprecation of its own documentation string.

   :rtype: ``string``
   






.. go:type:: DocEnum

   A class named DocEnum.



.. go:type:: Encoder

   A class named Encoder.



.. go:type:: Event

   A class named Event.



.. go:type:: Exception

   A class named Exception.



.. go:type:: ExtensionMethods

   A class named after the class that reaches a service in the generated C# code.



.. go:type:: IConnection

   A class named IConnection.



.. go:type:: IEquatable

   A class named IEquatable.



.. go:type:: List

   A class named List.



.. go:type:: NamedTuple

   A class named NamedTuple.



.. go:type:: Names

   A class whose members are named after names in the generated code.


   .. go:method:: Bound(ctx context.Context) (int32, error)

      A method named after the class that holds the bound static methods of a class.

      :rtype: ``int32``
   

   .. go:method:: ClassOf(ctx context.Context) (int32, error)

      A method named after a method of a Penlight class.

      :rtype: ``int32``
   



   .. go:method:: Float(ctx context.Context) (int32, error)

      A method named after a Python builtin.

      :rtype: ``int32``
   

   .. go:method:: HashCode(ctx context.Context) (int32, error)

      A method named after a method of java.lang.Object.

      :rtype: ``int32``
   

   .. go:method:: InstanceParameters(ctx context.Context, client int32, connection int32, instance int32, returnValue int32, returnValueIsNull int32, null int32, krpc_ int32, java int32, com int32, org int32, nameof int32, self int32, cls int32, invoke int32, procedureCall int32) (int32, error)

      A method with parameters named after names in the generated code.

      :param client:
      :param connection:
      :param instance:
      :param returnValue:
      :param returnValueIsNull:
      :param null:
      :param krpc_:
      :param java:
      :param com:
      :param org:
      :param nameof:
      :param self:
      :param cls:
      :param invoke:
      :param procedureCall:
      :rtype: ``int32``
   

   .. go:method:: Krpc(ctx context.Context) (int32, error)

      A method named after the Python client package.

      :rtype: ``int32``
   



   .. go:method:: Property(ctx context.Context) (int32, error)
                  SetProperty(ctx context.Context, value int32) error

      A property named after a Python builtin.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: SetSizeCall(ctx context.Context) (int32, error)

      A method named after the C++ call helper of the setter of Size.

      :rtype: ``int32``
   

   .. go:method:: Size(ctx context.Context) (int32, error)
                  SetSize(ctx context.Context, value int32) error

      A property whose C++ helpers are named as the methods declared after it.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: SizeCall(ctx context.Context) (int32, error)

      A method named after the C++ call helper of the getter of Size.

      :rtype: ``int32``
   

   .. go:method:: ToString(ctx context.Context, value int32) (string, error)

      A method named after a method of java.lang.Object.

      :param value:
      :rtype: ``string``
   

   .. go:method:: Total(ctx context.Context) (int32, error)

      A method whose C++ helpers are named as the methods declared after it.

      :rtype: ``int32``
   

   .. go:method:: TotalCall(ctx context.Context) (int32, error)

      A method named after the C++ call helper of Total.

      :rtype: ``int32``
   

   .. go:method:: TotalCallTemplate(ctx context.Context) (int32, error)

      A method named after the C++ call template helper of Total.

      :rtype: ``int32``
   


   .. go:method:: Value(ctx context.Context) (int32, error)
                  SetValue(ctx context.Context, value int32) error

      A property declared after the property named Property.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: WithDefaults(ctx context.Context, opts ...NamesWithDefaultsOption) (float64, error)

      A method declared after methods named after Python builtins, with defaults that
      name them.

      :param x: Pass it with ``WithNamesWithDefaultsX``. Defaults to ``math.NaN()``.
      :param y: Pass it with ``WithNamesWithDefaultsY``. Defaults to ``math.MaxInt32``.
      :rtype: ``float64``
   


.. go:func:: NamesBind(ctx context.Context, conn *krpc.Connection) (int32, error)

   A static method named after the method that binds the static methods of a class
   to a connection.

   :rtype: ``int32``
   





.. go:func:: NamesCreate(ctx context.Context, conn *krpc.Connection) (int32, error)

   A static method whose C++ call helper is named as the static method declared after it.

   :rtype: ``int32``
   





.. go:func:: NamesCreateCall(ctx context.Context, conn *krpc.Connection) (int32, error)

   A static method named after the C++ call helper of Create.

   :rtype: ``int32``
   





.. go:func:: NamesMakeStruct(ctx context.Context, conn *krpc.Connection, bound int32) (NamesStruct, error)

   A structure with the given value in its field named Bound.

   :param bound: The value.
   :rtype: :go:type:`~testservice.NamesStruct`
   





.. go:func:: NamesParameters(ctx context.Context, conn *krpc.Connection, client int32, connection int32, instance int32, returnValue int32, returnValueIsNull int32, null int32, krpc_ int32, java int32, com int32, org int32, nameof int32, self int32, cls int32, invoke int32, procedureCall int32) (int32, error)

   A static method with parameters named after names in the generated code.

   :param client:
   :param connection:
   :param instance:
   :param returnValue:
   :param returnValueIsNull:
   :param null:
   :param krpc_:
   :param java:
   :param com:
   :param org:
   :param nameof:
   :param self:
   :param cls:
   :param invoke:
   :param procedureCall:
   :rtype: ``int32``
   





.. go:func:: NamesUint64T(ctx context.Context, conn *krpc.Connection) (int32, error)

   A method named after a C++ integer type.

   :rtype: ``int32``
   






.. go:type:: None

   A class named after a keyword of Python.



.. go:type:: Object

   A class named Object.

   .. go:method:: Name(ctx context.Context) (string, error)

      The name of the object.

      :Property: Read-only, cannot be set
      :rtype: ``string``
   



.. go:type:: Optional

   A class named Optional.



.. go:type:: Override

   A class named Override.



.. go:type:: RPCException

   A class named RPCException.



.. go:type:: RemoteObject

   A class named RemoteObject.



.. go:type:: Serializable

   A class named Serializable.



.. go:type:: Server

   A class named after the namespace of server forms in the generated JavaScript.



.. go:type:: Service_

   A class named after the class a generated module or namespace declares for its service.



.. go:type:: Shape

   A base class, for the inheritance requirements.

   | Derived classes: :go:type:`~testservice.Circle`, :go:type:`~testservice.Triangle`

   .. go:method:: AreaCall(ctx context.Context) (float64, error)

      A method named after the C++ call helper of :go:meth:`~testservice.Circle.Area`.

      :rtype: ``float64``
   

   .. go:method:: Describe(ctx context.Context) (string, error)

      A description of the shape.

      :rtype: ``string``
   


   .. go:method:: Name(ctx context.Context) (string, error)
                  SetName(ctx context.Context, value string) error

      The name of the shape.

      :Property: Can be read or written
      :rtype: ``string``
   


.. go:func:: ShapeKindOf(ctx context.Context, conn *krpc.Connection, shape Shape) (string, error)

   The kind of a shape.

   :param shape: The shape.
   :rtype: ``string``
   






.. go:type:: Stream

   A class named Stream.



.. go:type:: String

   A class named String.



.. go:type:: TestClass

   Class documentation string.

   .. go:method:: EchoNullableObject(ctx context.Context, value TestClass) (TestClass, error)



      :param value:
      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: FloatToString(ctx context.Context, x float32) (string, error)



      :param x:
      :rtype: ``string``
   

   .. go:method:: GetValue(ctx context.Context) (string, error)

      Method documentation string.

      :rtype: ``string``
   

   .. go:method:: IntProperty(ctx context.Context) (int32, error)
                  SetIntProperty(ctx context.Context, value int32) error

      Property documentation string.

      :Property: Can be read or written
      :rtype: ``int32``
   

   .. go:method:: ObjectProperty(ctx context.Context) (TestClass, error)
                  SetObjectProperty(ctx context.Context, value TestClass) error

      A property of the object, holding another object.

      :Property: Can be read or written
      :returns: The other object, or ``nil``.
      :rtype: :go:type:`~testservice.TestClass`
   

   .. go:method:: ObjectToString(ctx context.Context, other TestClass) (string, error)



      :param other:
      :rtype: ``string``
   

   .. go:method:: OptionalArguments(ctx context.Context, x string, opts ...TestClassOptionalArgumentsOption) (string, error)



      :param x:
      :param y: Pass it with ``WithTestClassOptionalArgumentsY``. Defaults to ``"foo"``.
      :param z: Pass it with ``WithZ``. Defaults to ``"bar"``.
      :param obj: Pass it with ``WithObj``. Defaults to ``nil``.
      :rtype: ``string``
   




   .. go:method:: SetStringPropertyPrivateGet(ctx context.Context, value string) error



      :Property: Write-only, cannot be read
      :rtype: ``string``
   

   .. go:method:: StringPropertyPrivateSet(ctx context.Context) (string, error)



      :Property: Read-only, cannot be set
      :rtype: ``string``
   


.. go:func:: TestClassStaticMethod(ctx context.Context, conn *krpc.Connection, opts ...TestClassStaticMethodOption) (string, error)

   Returns static followed by *a* and *b_*.

   :param a: The first string. Pass it with ``WithA``. Defaults to ``""``.
   :param b_: The second string. Pass it with ``WithB``. Defaults to ``""``.
   :returns: The strings joined.
   :rtype: ``string``
   





.. go:func:: TestClassStaticNullableObject(ctx context.Context, conn *krpc.Connection, value TestClass) (TestClass, error)



   :param value:
   :rtype: :go:type:`~testservice.TestClass`
   





.. go:func:: TestClassStaticOptionalArguments(ctx context.Context, conn *krpc.Connection, x string, opts ...TestClassStaticOptionalArgumentsOption) (string, error)



   :param x:
   :param y: Pass it with ``WithTestClassStaticOptionalArgumentsY``. Defaults to ``"foo"``.
   :param z: Pass it with ``WithZ``. Defaults to ``"bar"``.
   :param obj: Pass it with ``WithObj``. Defaults to ``nil``.
   :rtype: ``string``
   






.. go:type:: TestServiceConnection

   A class named after the connection type of the generated Python module.



.. go:type:: Triangle

   A second class derived from :go:type:`~testservice.Shape`.

   | Base class: :go:type:`~testservice.Shape`

   .. container:: inherited-members

      .. rubric:: Inherited Members

      * From :go:type:`~testservice.Shape`: :go:meth:`AreaCall <testservice.Shape.AreaCall>`, :go:meth:`Describe <testservice.Shape.Describe>`, :go:meth:`Name <testservice.Shape.Name>`, :go:meth:`SetName <testservice.Shape.SetName>`



.. go:type:: Tuple

   A class named Tuple.



.. go:type:: TypeSpecs

   A class named TypeSpecs.



.. go:type:: UInt64

   A class named UInt64.



.. go:type:: DeprecatedEnum int32

   .. warning:: Deprecated. Use :go:type:`~testservice.TestEnum` instead.

   Deprecated enum documentation string.


.. go:const:: DeprecatedEnumValueA

   Deprecated enum ValueA documentation string.


.. go:const:: DeprecatedEnumValueB

   .. warning:: Deprecated. Use :go:const:`~testservice.DeprecatedEnumValueA` instead.

   Deprecated enum ValueB documentation string.



.. go:type:: NamesEnum int32

   An enumeration whose values are named after names in the generated code.


.. go:const:: NamesEnumMro

   A value named after the method of a Python class that Enum reserves.


.. go:const:: NamesEnumToString

   A value named after a member of a JavaScript object.



.. go:type:: PartlyDeprecatedEnum int32

   Partly deprecated enum documentation string.


.. go:const:: PartlyDeprecatedEnumValueA

   Partly deprecated enum ValueA documentation string.


.. go:const:: PartlyDeprecatedEnumValueB

   .. warning:: Deprecated. Use :go:const:`~testservice.PartlyDeprecatedEnumValueA` instead.

   Partly deprecated enum ValueB documentation string.



.. go:type:: SparseEnum int32

   Enum with sparse, unordered and negative values.


.. go:const:: SparseEnumValueA




.. go:const:: SparseEnumValueB




.. go:const:: SparseEnumValueC





.. go:type:: TestEnum int32

   Enum documentation string.


.. go:const:: TestEnumValueA

   Enum ValueA documentation string.


.. go:const:: TestEnumValueB

   Enum ValueB documentation string.


.. go:const:: TestEnumValueC

   Enum ValueC documentation string, in :math:`\mathrm{m/s^{2}}`, equal to
   :math:`\frac{1}{2} \rho v^{2}`.



.. go:type:: TestFlags int32

   Flags documentation string.

   A flags enumeration, whose values combine with ``|``.


.. go:const:: TestFlagsNone

   Flags None documentation string.


.. go:const:: TestFlagsValueA

   Flags ValueA documentation string.


.. go:const:: TestFlagsValueAB

   Flags ValueAB documentation string.


.. go:const:: TestFlagsValueB

   Flags ValueB documentation string.


.. go:const:: TestFlagsValueC

   Flags ValueC documentation string.



.. go:type:: DeprecatedStruct struct

   .. warning:: Deprecated. Use :go:type:`~testservice.TestStruct` instead.

   Deprecated struct documentation string.


   .. go:field:: Value int32

      Deprecated struct Value documentation string.

   .. go:field:: OldValue int32

      .. warning:: Deprecated. Use :go:field:`~testservice.DeprecatedStruct.Value` instead.

      Deprecated struct OldValue documentation string.


.. go:type:: NamesStruct struct

   A structure whose fields are named after names in the generated code.


   .. go:field:: Other int32

      A value.

   .. go:field:: Result int32

      A value.

   .. go:field:: Java int32

      A value.

   .. go:field:: Krpc int32

      A value.

   .. go:field:: Class int32

      A value.

   .. go:field:: Bound int32

      A value named after the class of static methods bound to a connection.


.. go:type:: PartlyDeprecatedStruct struct

   Partly deprecated struct documentation string.


   .. go:field:: Value int32

      Partly deprecated struct Value documentation string.

   .. go:field:: OldValue int32

      .. warning:: Deprecated. Use :go:field:`~testservice.PartlyDeprecatedStruct.Value` instead.

      Partly deprecated struct OldValue documentation string.


.. go:type:: TestBranch struct

   A branch, which holds its leaves.


   .. go:field:: Name string



   .. go:field:: Leaves []TestLeaf




.. go:type:: TestFlagsStruct struct

   Flags struct documentation string.


   .. go:field:: FlagsField TestFlags




.. go:type:: TestGrid struct

   A grid of cells, each of which is a grid.


   .. go:field:: Name string



   .. go:field:: Cells [][]TestGrid




.. go:type:: TestLeaf struct

   A leaf, which holds a branch.


   .. go:field:: Value int32



   .. go:field:: Branch TestBranch




.. go:type:: TestNestedNullableStruct struct

   Nested nullable struct documentation string.


   .. go:field:: ListField []TestClass



   .. go:field:: StringField string




.. go:type:: TestNestedStruct struct

   Nested struct documentation string.


   .. go:field:: StructField TestStruct



   .. go:field:: ObjectField TestClass



   .. go:field:: StringField string




.. go:type:: TestNullableStruct struct

   Nullable struct documentation string.


   .. go:field:: IntField int32



   .. go:field:: NullableIntField *int32



   .. go:field:: NullableEnumField *TestEnum



   .. go:field:: NullableStringField *string



   .. go:field:: NullableObjectField TestClass




.. go:type:: TestStruct struct

   Struct documentation string.


   .. go:field:: IntField int32

      Struct IntField documentation string.

   .. go:field:: StringField string



   .. go:field:: EnumField TestEnum



   .. go:field:: ListField []int32




.. go:type:: TestTree struct

   A node of a tree, which holds its children.


   .. go:field:: Value int32



   .. go:field:: Children []TestTree




.. go:type:: CustomError struct



   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: DeprecatedError struct

   .. warning:: Deprecated. Use :go:type:`~testservice.CustomError` instead.

   Deprecated exception documentation string.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: RuntimeError struct

   An exception named RuntimeError.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.
