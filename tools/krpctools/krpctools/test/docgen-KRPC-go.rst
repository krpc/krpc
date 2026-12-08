.. default-domain:: go
.. highlight:: go

.. go:package:: krpc
   :no-index:


.. go:package:: krpc

.. go:type:: Service

   Main kRPC service, used by clients to interact with basic server functionality.

   Made with ``New(conn)``.

   .. go:method:: Clients(ctx context.Context) ([]ClientInfo, error)

      The clients that are currently connected to the server.

      :Property: Read-only, cannot be set
      :rtype: ``[]ClientInfo``
   

   .. go:method:: GameScene(ctx context.Context) (GameScene, error)
                  SetGameScene(ctx context.Context, value GameScene) error

      The current game scene. Setting this switches the game to the given
      scene, or opens/closes the corresponding facility for the pseudo-scenes.
      Scene changes happen asynchronously: setting this property returns
      immediately, and clients should poll it until it reports the requested
      scene. Setting it to :go:const:`~krpc.GameSceneFlight` resumes the save's
      active vessel, and fails if there is none. Moving between
      :go:const:`~krpc.GameSceneEditorVAB` and :go:const:`~krpc.GameSceneEditorSPH`
      keeps the vessel that is being constructed, as the game's own switch
      editor button does. Leaving flight saves the game first, unless the game
      cannot be saved, e.g. while under acceleration.

      :Property: Can be read or written
      :rtype: :go:type:`~krpc.GameScene`
   

   .. go:method:: GameStateLoads(ctx context.Context) (uint32, error)

      The number of game states that have finished loading.

      :Property: Read-only, cannot be set
      :rtype: ``uint32``
   

      .. note::

         Increases once a game load, quickload, revert or scene change has finished.

   .. go:method:: GetClientID(ctx context.Context) ([]byte, error)

      Returns the identifier for the current client.

      :rtype: ``[]byte``
   

   .. go:method:: GetClientName(ctx context.Context) (string, error)

      Returns the name of the current client.
      This is an empty string if the client has no name.

      :rtype: ``string``
   

   .. go:method:: GetStatus(ctx context.Context) (ServerStatus, error)

      Returns the status of the server, with its version, settings and performance statistics.

      :rtype: :go:type:`~krpc.ServerStatus`
   

   .. go:method:: HoldTick(ctx context.Context) error

      Hold the game on its current physics tick until :go:meth:`~krpc.Service.ReleaseTick` is called
      or the hold times out. Every call made in between is executed before the game
      advances, so a read, compute and write all happen in the state of one tick.

   
      :Multi-Tick: May take more than one game update to complete.

      .. note::

         The game renders no frame, takes no input and runs no physics while the tick is
         held. Keep a hold as short as possible, and release it even when the code between
         the two calls fails.

         A tick is held once, so this waits for the next tick when the current one has
         already been released. One client holds the tick at a time, and only a client
         making a call can hold it: a stream or an event cannot.

         A hold ends by itself when it times out, when the client disconnects, and when the
         client calls a procedure that takes more than one tick to finish, such as staging
         or warping. Stream updates are sent once the tick is released, so waiting for a
         stream or an event inside a hold waits out the timeout.

   .. go:method:: NextTick(ctx context.Context) error

      Let the game move on from the tick being held and hold the one after it, so that a
      program acts on consecutive physics ticks. Holds the soonest tick it can if no tick
      is currently being held.

   
      :Multi-Tick: May take more than one game update to complete.

      .. note::

         A release and a hold made as two separate calls let the game advance between them.
         This takes the next tick without that gap. Call it at the top of a loop that has to
         act on every tick, work, and come back to it.

         The game advances one tick per call, so it runs at the rate of the loop for as long
         as the loop runs. End the loop with :go:meth:`~krpc.Service.ReleaseTick`.

         Every limit of :go:meth:`~krpc.Service.HoldTick` applies, the timeout included. A hold lost to
         the timeout is not reported, and the next call takes whatever tick it lands on.

   .. go:method:: Paused(ctx context.Context) (bool, error)
                  SetPaused(ctx context.Context, value bool) error

      Whether the game is paused.

      :Property: Can be read or written
      :rtype: ``bool``
   

   .. go:method:: ReleaseTick(ctx context.Context) error

      Let the game move on from the tick that :go:meth:`~krpc.Service.HoldTick` held it on. Does
      nothing when no tick is held, which is the case once a hold has timed out.

   

   .. go:method:: Services(ctx context.Context) ([]ServiceInfo, error)

      The services the server provides, with their procedures, properties, classes,
      enumerations, structures and exceptions, sorted by name.

      :Property: Read-only, cannot be set
      :rtype: ``[]ServiceInfo``
   



.. go:type:: Expression

   A server side expression.

   .. note::

      Numeric operands of differing types are converted to a common type.
































































   .. go:method:: HasReturnType(ctx context.Context) (bool, error)

      Whether the expression evaluates to a value.

      :Property: Read-only, cannot be set
      :rtype: ``bool``
   

      .. note::

         An expression with no value has no :go:meth:`~krpc.Expression.ReturnType`. An empty
         collection and no value both encode to an empty sequence of bytes.

























   .. go:method:: ParameterTypes(ctx context.Context) ([]Type, error)

      The types of the function's parameters.

      :Property: Read-only, cannot be set
      :rtype: ``[]Type``
   

      .. note::

         Empty for a function that is not created with :go:func:`~krpc.ExpressionLambda`.






   .. go:method:: ReturnType(ctx context.Context) (Type, error)

      The type of the value the expression evaluates to. Throws an exception if the
      value cannot be sent to a client.

      :Property: Read-only, cannot be set
      :rtype: :go:type:`~krpc.Type`
   

      .. note::

         A function created with :go:func:`~krpc.ExpressionLambda` evaluates to the value it returns. A
         lazily evaluated collection, such as from :go:func:`~krpc.ExpressionSelect`, is sent once
         converted by :go:func:`~krpc.ExpressionToList` or :go:func:`~krpc.ExpressionToSet`.












































.. go:func:: ExpressionAdd(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Numerical addition.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionAggregate(ctx context.Context, conn *Connection, arg Expression, func_ Expression) (Expression, error)

   The result of applying an accumulator function over a collection.

   :param arg: The collection.
   :param func_: The accumulator function.
   :returns: The accumulated value.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty.





.. go:func:: ExpressionAggregateWithSeed(ctx context.Context, conn *Connection, arg Expression, seed Expression, func_ Expression) (Expression, error)

   The result of applying an accumulator function over a collection, starting from a seed.

   :param arg: The collection.
   :param seed: The seed value.
   :param func_: The accumulator function.
   :returns: The accumulated value.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The seed widens to the type of the accumulated value, the function's result.





.. go:func:: ExpressionAll(ctx context.Context, conn *Connection, arg Expression, predicate Expression) (Expression, error)

   Whether a predicate function returns true for every value of a collection.

   :param arg: The collection.
   :param predicate: The predicate function.
   :returns: Whether all items satisfy the predicate.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionAnd(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Logical or bitwise and, which evaluates both operands.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Also takes two values of a flags enumeration, and gives the values they share.





.. go:func:: ExpressionAny(ctx context.Context, conn *Connection, arg Expression, predicate Expression) (Expression, error)

   Whether a predicate function returns true for any value of a collection.

   :param arg: The collection.
   :param predicate: The predicate function.
   :returns: Whether any item satisfies the predicate.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionAppend(ctx context.Context, conn *Connection, collection Expression, value Expression) (Expression, error)

   A statement adding a value to a list or a set.

   :param collection: The list or set to add to.
   :param value: The value to add.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The value goes on the end of a list. A set holding the value is left unchanged.





.. go:func:: ExpressionAssign(ctx context.Context, conn *Connection, variable Expression, value Expression) (Expression, error)

   An assignment to a local variable, state variable or function parameter.

   :param variable: The variable to assign to.
   :param value: The value to assign.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The value's type must be assignable to the variable's type. A numeric value of a
      different type is widened, and narrowing it requires a cast.





.. go:func:: ExpressionAverage(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The average of the values of a collection.

   :param arg: The list or set.
   :returns: The average of the elements in the collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty and its values are not nullable.





.. go:func:: ExpressionBlock(ctx context.Context, conn *Connection, statements []Expression) (Expression, error)

   A block of statements, whose value is that of its last statement.

   :param statements: The statements.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionBlockWithVariables(ctx context.Context, conn *Connection, variables []Expression, statements []Expression) (Expression, error)

   A block of statements with local variables.

   :param variables: The local variables of the block.
   :param statements: The statements.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The value of the block is that of its last statement. The variables are in scope
      for the statements of the block, including within nested functions.





.. go:func:: ExpressionBreak(ctx context.Context, conn *Connection) (Expression, error)

   A break statement, which ends the enclosing loop or :go:func:`~krpc.ExpressionSwitch`.

   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionBuildDictionary(ctx context.Context, conn *Connection, arg Expression, keyFunc Expression, valueFunc Expression) (Expression, error)

   A dictionary built from a collection, with a key and a value computed from each
   element.

   :param arg: The list or set.
   :param keyFunc: The function computing an element's key.
   :param valueFunc: The function computing an element's value.
   :returns: The dictionary.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A repeated key takes the last of its values.





.. go:func:: ExpressionCall(ctx context.Context, conn *Connection, call Procedure) (Expression, error)

   An RPC call.

   :param call: The procedure call.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The instance the call is made on, and the values of its arguments, are fixed
      when the expression is created. A call to a procedure with no return value is
      evaluated for its effects, as a statement in a :go:func:`~krpc.ExpressionBlock`. A collection the
      procedure returns is copied, as a client would receive it.





.. go:func:: ExpressionCallWithArguments(ctx context.Context, conn *Connection, call Procedure, args_ map[int32]Expression) (Expression, error)

   An RPC call, with its arguments computed by expressions.

   :param call: The call template.
   :param args_: Expressions computing the call's arguments, by position.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The call is a call template, which names the procedure and carries no arguments.
      Position 0 is the instance of a class method or property. A position with no
      expression takes the parameter's default. A collection the procedure returns is
      copied, as a client would receive it. Throws an exception if the call carries an
      argument.





.. go:func:: ExpressionCast(ctx context.Context, conn *Connection, arg Expression, type_ Type) (Expression, error)

   A value cast to the given type.

   :param arg: The value to cast.
   :param type_: Type to cast the argument to.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A tuple or collection is cast element by element, and each object in it to its own
      class or a base class. A single object cast to a class derived from its class throws
      an exception when the function runs, unless it is an object of that class or of a class
      derived from it.





.. go:func:: ExpressionClear(ctx context.Context, conn *Connection, collection Expression) (Expression, error)

   A statement removing every value from a list or a set, or every entry from a dictionary.

   :param collection: The list, set or dictionary.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConcat(ctx context.Context, conn *Connection, arg1 Expression, arg2 Expression) (Expression, error)

   The values of one collection followed by those of another.

   :param arg1: The first collection.
   :param arg2: The second collection.
   :returns: The first collection followed by the second.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionConditional(ctx context.Context, conn *Connection, condition Expression, ifTrue Expression, ifFalse Expression) (Expression, error)

   The second argument if the condition is true, and the third argument otherwise.

   :param condition: The boolean condition.
   :param ifTrue: The value when the condition is true.
   :param ifFalse: The value when the condition is false.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the two values have no common type.





.. go:func:: ExpressionConditionalAnd(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Logical and, which evaluates the second operand only when the first is true.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConditionalOr(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Logical or, which evaluates the second operand only when the first is false.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantBool(ctx context.Context, conn *Connection, value bool) (Expression, error)

   A constant value of boolean type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantBytes(ctx context.Context, conn *Connection, value []byte) (Expression, error)

   A constant value of bytes type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantDouble(ctx context.Context, conn *Connection, value float64) (Expression, error)

   A constant value of double precision floating point type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantEnum(ctx context.Context, conn *Connection, service string, name string, value int32) (Expression, error)

   A constant value of an enumeration a service defines.

   :param service: The name of the service the enumeration is defined in.
   :param name: The name of the enumeration.
   :param value: The value of the member of the enumeration.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantEnumById(ctx context.Context, conn *Connection, serviceId uint32, enumerationId uint32, value int32) (Expression, error)

   A constant value of an enumeration a service defines, named by ids.

   :param serviceId: The id of the service the enumeration is defined in.
   :param enumerationId: The id of the enumeration.
   :param value: The value of the member of the enumeration.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantFloat(ctx context.Context, conn *Connection, value float32) (Expression, error)

   A constant value of single precision floating point type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantInt(ctx context.Context, conn *Connection, value int32) (Expression, error)

   A constant value of integer type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantLong(ctx context.Context, conn *Connection, value int64) (Expression, error)

   A constant value of long integer type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantNull(ctx context.Context, conn *Connection, type_ Type) (Expression, error)

   A null constant of the given type.

   :param type_: The type of the value.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The type is made nullable, as by :go:func:`~krpc.TypeNullableType`.





.. go:func:: ExpressionConstantObject(ctx context.Context, conn *Connection, value uint64) (Expression, error)

   A constant object, an instance of a class a service defines.

   :param value: The object identifier of the object.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The object is given by its object identifier.





.. go:func:: ExpressionConstantString(ctx context.Context, conn *Connection, value string) (Expression, error)

   A constant value of string type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantUInt(ctx context.Context, conn *Connection, value uint32) (Expression, error)

   A constant value of unsigned integer type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConstantULong(ctx context.Context, conn *Connection, value uint64) (Expression, error)

   A constant value of unsigned long integer type.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionContains(ctx context.Context, conn *Connection, arg Expression, value Expression) (Expression, error)

   Whether a collection contains a value.

   :param arg: The collection.
   :param value: The value to look for.
   :returns: Whether the collection contains the value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionContainsKey(ctx context.Context, conn *Connection, dictionary Expression, key Expression) (Expression, error)

   Whether a dictionary contains a key.

   :param dictionary: The dictionary.
   :param key: The key to look for.
   :returns: Whether the dictionary contains the key.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionContinue(ctx context.Context, conn *Connection) (Expression, error)

   A continue statement, which skips to the next iteration of the enclosing loop.

   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionConvertToString(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The string representation of a value.

   :param arg: The value to convert.
   :returns: The string representation of the value.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A value other than a number, boolean, string or enumeration converts as .NET
      formats it, which for a collection is the name of its type. Throws an exception if
      the value is null.





.. go:func:: ExpressionCount(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The number of values in a collection.

   :param arg: The list, set or dictionary.
   :returns: The number of elements in the collection.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionCreateDictionary(ctx context.Context, conn *Connection, keys []Expression, values []Expression) (Expression, error)

   A dictionary of the given keys and corresponding values, with numbers widened to
   their common type. Throws an exception if there are no keys, the counts differ, the
   keys are not of a valid key type, or a key is null.

   :param keys: The keys.
   :param values: The values.
   :returns: The dictionary.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A repeated key takes the last of its values.





.. go:func:: ExpressionCreateEmptyDictionary(ctx context.Context, conn *Connection, keyType Type, valueType Type) (Expression, error)

   An empty dictionary of the given key and value types. Throws an exception if the
   key type is nullable or not a valid key type.

   :param keyType: The type of the dictionary's keys.
   :param valueType: The type of the dictionary's values.
   :returns: The empty dictionary.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionCreateEmptyList(ctx context.Context, conn *Connection, valueType Type) (Expression, error)

   An empty list of the given value type.

   :param valueType: The type of the values the list holds.
   :returns: The empty list.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionCreateEmptySet(ctx context.Context, conn *Connection, valueType Type) (Expression, error)

   An empty set of the given value type. Throws an exception if the value type is
   nullable.

   :param valueType: The type of the values the set holds.
   :returns: The empty set.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionCreateList(ctx context.Context, conn *Connection, values []Expression) (Expression, error)

   A list of the given values, with numbers widened to their common type. Throws an
   exception if there are no values.

   :param values: The values.
   :returns: The list.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionCreateSet(ctx context.Context, conn *Connection, values map[Expression]struct{}) (Expression, error)

   A set of the given values, with numbers widened to their common type. Throws an
   exception if there are no values, or a value is null.

   :param values: The values.
   :returns: The set.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The values are evaluated in an unspecified order.





.. go:func:: ExpressionCreateStruct(ctx context.Context, conn *Connection, type_ Type, fieldValues []Expression) (Expression, error)

   A structure with the given field values. Throws an exception if the field values do
   not match its fields.

   :param type_: The type of the structure.
   :param fieldValues: The values of the structure's fields, in the order the structure declares them.
   :returns: The structure.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionCreateTuple(ctx context.Context, conn *Connection, elements []Expression) (Expression, error)

   A tuple of the given elements. Throws an exception if there are no elements or more
   than seven.

   :param elements: The elements.
   :returns: The tuple.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionDictionaryKeys(ctx context.Context, conn *Connection, dictionary Expression) (Expression, error)

   The keys of a dictionary, as a list.

   :param dictionary: The dictionary.
   :returns: The keys of the dictionary.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The collection operations take the keys of a dictionary from here, and its values
      from :go:func:`~krpc.ExpressionDictionaryValues`.





.. go:func:: ExpressionDictionaryValues(ctx context.Context, conn *Connection, dictionary Expression) (Expression, error)

   The values of a dictionary, as a list.

   :param dictionary: The dictionary.
   :returns: The values of the dictionary.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionDistinct(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The values of a collection with duplicates removed, keeping the first
   occurrence of each.

   :param arg: The collection.
   :returns: The distinct values of the collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionDivide(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Numerical division.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionElementAt(ctx context.Context, conn *Connection, arg Expression, index Expression) (Expression, error)

   The value at the given position in a collection.

   :param arg: The collection.
   :param index: The position of the value, counting from zero.
   :returns: The value at the given position.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the index is out of range.





.. go:func:: ExpressionEqual(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Equality comparison.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Collections, tuples, bytes and structures compare by their contents. Throws an
      exception if the operands are of unrelated types.





.. go:func:: ExpressionExcept(ctx context.Context, conn *Connection, arg1 Expression, arg2 Expression) (Expression, error)

   The values of the first collection that are not in the second, with
   duplicates removed.

   :param arg1: The first collection.
   :param arg2: The second collection.
   :returns: The difference between the two collections.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionExclusiveOr(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Logical or bitwise exclusive or.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Also takes two values of a flags enumeration, and gives the values in only one of them.





.. go:func:: ExpressionFirst(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The first value of a collection.

   :param arg: The collection.
   :returns: The first value.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty.





.. go:func:: ExpressionForEach(ctx context.Context, conn *Connection, variable Expression, collection Expression, body Expression) (Expression, error)

   A loop that evaluates the body once for each value of a collection.

   :param variable: The loop variable.
   :param collection: The collection to iterate over.
   :param body: The statement evaluated on each iteration.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The loop variable is a local variable declared by an enclosing
      :go:func:`~krpc.ExpressionBlockWithVariables`, or a parameter of an enclosing :go:func:`~krpc.ExpressionLambda`.
      A :go:func:`~krpc.ExpressionBreak` or :go:func:`~krpc.ExpressionContinue` in the body applies to this loop.





.. go:func:: ExpressionGet(ctx context.Context, conn *Connection, arg Expression, index Expression) (Expression, error)

   An element of a tuple, list or dictionary.

   :param arg: The tuple, list or dictionary.
   :param index: The index or key of the element.
   :returns: The element.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A tuple takes a constant integer index, a list a zero indexed integer and a
      dictionary a key. Throws an exception if the index is out of range or the key is
      missing, and for a tuple when the expression is created.





.. go:func:: ExpressionGetField(ctx context.Context, conn *Connection, arg Expression, name string) (Expression, error)

   The value of a field of a structure. Throws an exception if the value is not a
   structure, or has no field of the given name.

   :param arg: The structure.
   :param name: The name of the field to access.
   :returns: The value of the field.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionGetFieldByIndex(ctx context.Context, conn *Connection, arg Expression, index int32) (Expression, error)

   The value of a field of a structure, named by its position. Throws an exception if
   the value is not a structure, or the index is out of range.

   :param arg: The structure.
   :param index: The position of the field to access.
   :returns: The value of the field.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The fields are numbered from 0, in the order the structure defines them.





.. go:func:: ExpressionGreaterThan(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Greater than numerical comparison.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionGreaterThanOrEqual(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Greater than or equal numerical comparison.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionGroupBy(ctx context.Context, conn *Connection, arg Expression, key Expression) (Expression, error)

   The values of a collection grouped by the key a function produces for each of them.

   :param arg: The collection.
   :param key: A function producing the key to group values by.
   :returns: A dictionary of each key to the values that produced it.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionIfThen(ctx context.Context, conn *Connection, condition Expression, body Expression) (Expression, error)

   An if statement, with no value.

   :param condition: The boolean condition.
   :param body: The statement evaluated when the condition is true.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Use :go:func:`~krpc.ExpressionConditional` for an if-then-else that produces a value.





.. go:func:: ExpressionIfThenElse(ctx context.Context, conn *Connection, condition Expression, body Expression, elseBody Expression) (Expression, error)

   An if-else statement, with no value.

   :param condition: The boolean condition.
   :param body: The statement evaluated when the condition is true.
   :param elseBody: The statement evaluated when the condition is false.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Use :go:func:`~krpc.ExpressionConditional` for an if-then-else that produces a value.





.. go:func:: ExpressionIntersect(ctx context.Context, conn *Connection, arg1 Expression, arg2 Expression) (Expression, error)

   The values in both of two collections, with duplicates removed.

   :param arg1: The first collection.
   :param arg2: The second collection.
   :returns: The intersection of the two collections.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionInvoke(ctx context.Context, conn *Connection, function Expression, args_ map[string]Expression) (Expression, error)

   A function call.

   :param function: The function to call.
   :param args_: The arguments to call the function with.
   :returns: A function call.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionIsInstance(ctx context.Context, conn *Connection, value Expression, type_ Type) (Expression, error)

   Whether a value is an object of a class, or of a class derived from it.

   :param value: The value.
   :param type_: The class.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A null value is not. Throws an exception if the value is not an object, or if no object
      of its class can be an object of the given class.





.. go:func:: ExpressionIsNull(ctx context.Context, conn *Connection, value Expression) (Expression, error)

   Whether a value is null. Throws an exception if the type of the value cannot be null.

   :param value: The value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionLambda(ctx context.Context, conn *Connection, parameters []Expression, body Expression) (Expression, error)

   A function with the given parameters and body.

   :param parameters: The parameters of the function.
   :param body: The body of the function.
   :returns: A function.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The body is an expression or a block of statements, and a body with no value is
      evaluated for its effects. A :go:func:`~krpc.ExpressionReturn` or :go:func:`~krpc.ExpressionReturnNothing`
      statement ends the evaluation.





.. go:func:: ExpressionLast(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The last value of a collection.

   :param arg: The collection.
   :returns: The last value.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty.





.. go:func:: ExpressionLeftShift(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Bitwise left shift.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Only the low 5 bits of the count are used for a 32-bit value, and the low 6 bits
      for a 64-bit value.





.. go:func:: ExpressionLessThan(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Less than numerical comparison.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionLessThanOrEqual(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Less than or equal numerical comparison.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionMatch(ctx context.Context, conn *Connection, value Expression, cases [][]Expression, bodies []Expression) (Expression, error)

   A match statement, which evaluates the first matching case.

   :param value: The value to match.
   :param cases: The test values of each case.
   :param bodies: The statement of each case.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Test values compare as for :go:func:`~krpc.ExpressionEqual`, and a case with none is the default.
      A :go:func:`~krpc.ExpressionBreak` in a body ends the enclosing loop.





.. go:func:: ExpressionMax(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The largest value of a collection.

   :param arg: The list or set.
   :returns: The largest value in the collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty and its values are not nullable.





.. go:func:: ExpressionMaxBy(ctx context.Context, conn *Connection, arg Expression, key Expression) (Expression, error)

   The value of a collection with the largest key.

   :param arg: The collection.
   :param key: A function producing the key to compare values by.
   :returns: The value with the largest key.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty.





.. go:func:: ExpressionMin(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The smallest value of a collection.

   :param arg: The list or set.
   :returns: The smallest value in the collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty and its values are not nullable.





.. go:func:: ExpressionMinBy(ctx context.Context, conn *Connection, arg Expression, key Expression) (Expression, error)

   The value of a collection with the smallest key.

   :param arg: The collection.
   :param key: A function producing the key to compare values by.
   :returns: The value with the smallest key.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the collection is empty.





.. go:func:: ExpressionModulo(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Numerical modulo operator.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :returns: The remainder of arg0 divided by arg1
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionMultiply(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Numerical multiplication.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionNegate(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   Numerical negation, which negates a uint as a long.

   :param arg: The operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionNot(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   Logical or bitwise negation.

   :param arg: The operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Also takes a value of a flags enumeration, and gives the declared values it does not hold.





.. go:func:: ExpressionNotEqual(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Inequality comparison.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Collections, tuples, bytes and structures compare by their contents. Throws an
      exception if the operands are of unrelated types.





.. go:func:: ExpressionOr(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Logical or bitwise or, which evaluates both operands.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Also takes two values of a flags enumeration, and gives their combination.





.. go:func:: ExpressionOrderBy(ctx context.Context, conn *Connection, arg Expression, key Expression) (Expression, error)

   The values of a collection ordered by the key a function produces for each of them.

   :param arg: The collection to order.
   :param key: A function producing the key to order values by.
   :returns: The ordered collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionParameter(ctx context.Context, conn *Connection, name string, type_ Type) (Expression, error)

   A named parameter of a function.

   :param name: The name of the parameter.
   :param type_: The type of the parameter.
   :returns: A named parameter.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A value is bound to it by name with :go:func:`~krpc.ExpressionInvoke`, or by its position in
      the parameters of a :go:func:`~krpc.ExpressionLambda`.





.. go:func:: ExpressionPower(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Numerical power operator.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :returns: arg0 raised to the power of arg1, at the common type of the operands
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionRemove(ctx context.Context, conn *Connection, collection Expression, value Expression) (Expression, error)

   A removal of a value from a list or a set, or of an entry from a dictionary.

   :param collection: The list, set or dictionary.
   :param value: The value to remove, or the key of the entry to remove.
   :returns: Whether the collection held the value.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The first occurrence is removed from a list.





.. go:func:: ExpressionRemoveAt(ctx context.Context, conn *Connection, list Expression, index Expression) (Expression, error)

   A statement removing the element at an index of a list.

   :param list: The list.
   :param index: The index of the element, counting from zero.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the index is out of range.





.. go:func:: ExpressionReturn(ctx context.Context, conn *Connection, value Expression) (Expression, error)

   A return statement, which ends the enclosing function with a value.

   :param value: The value to return.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionReturnNothing(ctx context.Context, conn *Connection) (Expression, error)

   A return statement, which ends the enclosing function with no value.

   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionReverse(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The values of a collection in the opposite order.

   :param arg: The collection.
   :returns: The reversed collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionRightShift(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Bitwise right shift.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Only the low 5 bits of the count are used for a 32-bit value, and the low 6 bits
      for a 64-bit value.





.. go:func:: ExpressionSelect(ctx context.Context, conn *Connection, arg Expression, func_ Expression) (Expression, error)

   The result of a function for each value of a collection.

   :param arg: The list or set.
   :param func_: The function, taking an element of the collection.
   :returns: The collection of function results.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionSelectMany(ctx context.Context, conn *Connection, arg Expression, func_ Expression) (Expression, error)

   The values of the collections a function returns for each value of a collection,
   flattened into one.

   :param arg: The list or set.
   :param func_: The function, taking an element of the collection and returning a collection.
   :returns: The flattened collection of function results.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionSet(ctx context.Context, conn *Connection, collection Expression, index Expression, value Expression) (Expression, error)

   A statement setting an element of a list, or an entry of a dictionary.

   :param collection: The list or dictionary.
   :param index: The index of the element, counting from zero, or the key of the entry.
   :param value: The value to set.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A key the dictionary does not hold is added. Throws an exception if the index
      is out of range for the list.





.. go:func:: ExpressionSkip(ctx context.Context, conn *Connection, arg Expression, count Expression) (Expression, error)

   A collection without its first count values.

   :param arg: The collection.
   :param count: The number of values to skip.
   :returns: The collection without its first count values.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionStateVariable(ctx context.Context, conn *Connection, name string, initialValue Expression) (Expression, error)

   A variable that keeps its value between evaluations of a function.

   :param name: The name of the variable.
   :param initialValue: The initial value of the variable.
   :returns: A state variable.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The initial value is evaluated once, when the variable is created, and gives the
      variable its type. The value belongs to the variable, so every function that
      contains it shares it.





.. go:func:: ExpressionStringConcat(ctx context.Context, conn *Connection, args_ []Expression) (Expression, error)

   The concatenation of strings.

   :param args_: The strings to concatenate, in order.
   :returns: The concatenated string.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Use :go:func:`~krpc.ExpressionConvertToString` to convert other values to strings.





.. go:func:: ExpressionStringContains(ctx context.Context, conn *Connection, arg Expression, value Expression) (Expression, error)

   Whether one string occurs within another.

   :param arg: The string to search.
   :param value: The string to search for.
   :returns: Whether the value occurs in the string.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringEndsWith(ctx context.Context, conn *Connection, arg Expression, value Expression) (Expression, error)

   Whether a string ends with another.

   :param arg: The string to test.
   :param value: The string to test for.
   :returns: Whether the string ends with the value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringGet(ctx context.Context, conn *Connection, arg Expression, index Expression) (Expression, error)

   The character at the given position in a string, as a string of length one.

   :param arg: The string.
   :param index: The position of the character, counting from zero.
   :returns: The character at the given position.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the index is out of range.





.. go:func:: ExpressionStringIndexOf(ctx context.Context, conn *Connection, arg Expression, value Expression) (Expression, error)

   The position of the first occurrence of one string within another.

   :param arg: The string to search.
   :param value: The string to search for.
   :returns: The position of the value, counting from zero, or -1 if it does not occur.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringJoin(ctx context.Context, conn *Connection, separator Expression, values Expression) (Expression, error)

   Strings joined together, separated by another string.

   :param separator: The string to put between the values.
   :param values: The strings to join.
   :returns: The joined string.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringLength(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The number of characters in a string.

   :param arg: The string.
   :returns: The length of the string.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringReplace(ctx context.Context, conn *Connection, arg Expression, oldValue Expression, newValue Expression) (Expression, error)

   A string with every occurrence of one string replaced by another.

   :param arg: The string to search.
   :param oldValue: The string to replace.
   :param newValue: The string to replace it with.
   :returns: The string with the replacements made.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the string to replace is empty.





.. go:func:: ExpressionStringSplit(ctx context.Context, conn *Connection, arg Expression, separator Expression) (Expression, error)

   The parts of a string separated by another string.

   :param arg: The string to split.
   :param separator: The string that separates the parts.
   :returns: The parts of the string.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringStartsWith(ctx context.Context, conn *Connection, arg Expression, value Expression) (Expression, error)

   Whether a string starts with another.

   :param arg: The string to test.
   :param value: The string to test for.
   :returns: Whether the string starts with the value.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringSubstring(ctx context.Context, conn *Connection, arg Expression, start Expression, length Expression) (Expression, error)

   Part of a string.

   :param arg: The string.
   :param start: The position to start at, counting from zero.
   :param length: The number of characters to take.
   :returns: The substring.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if the start or the length is out of range.





.. go:func:: ExpressionStringToLower(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   A string in lower case, independently of the game's language.

   :param arg: The string.
   :returns: The string in lower case.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringToUpper(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   A string in upper case, independently of the game's language.

   :param arg: The string.
   :returns: The string in upper case.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringTrim(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   A string with white space removed from both ends.

   :param arg: The string.
   :returns: The trimmed string.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringTrimEnd(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   A string with white space removed from its end.

   :param arg: The string.
   :returns: The trimmed string.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionStringTrimStart(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   A string with white space removed from its start.

   :param arg: The string.
   :returns: The trimmed string.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionSubtract(ctx context.Context, conn *Connection, arg0 Expression, arg1 Expression) (Expression, error)

   Numerical subtraction.

   :param arg0: The first operand.
   :param arg1: The second operand.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionSum(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   The sum of the values of a collection.

   :param arg: The list or set.
   :returns: The sum of the elements in the collection.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionSwitch(ctx context.Context, conn *Connection, value Expression, cases [][]Expression, bodies []Expression) (Expression, error)

   A switch statement, which evaluates from the first matching case on.

   :param value: The value to match.
   :param cases: The test values of each case.
   :param bodies: The statement of each case.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Test values compare as for :go:func:`~krpc.ExpressionEqual`, and a case with none is the default.
      A :go:func:`~krpc.ExpressionBreak` in a body ends the switch.





.. go:func:: ExpressionTake(ctx context.Context, conn *Connection, arg Expression, count Expression) (Expression, error)

   The first count values of a collection.

   :param arg: The collection.
   :param count: The number of values to take.
   :returns: The first count values of the collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionThrow(ctx context.Context, conn *Connection, service string, name string, message Expression) (Expression, error)

   A throw statement, which raises the named exception.

   :param service: The name of the service the exception is defined in.
   :param name: The name of the exception.
   :param message: The message of the exception.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The client receives the exception as an error from the function, or from the stream
      or event evaluating it. For example, the service ``KRPC`` and the name
      ``Error`` raise :go:type:`~krpc.Error`. Throws an exception if the service does not
      declare it.





.. go:func:: ExpressionThrowById(ctx context.Context, conn *Connection, serviceId uint32, exceptionId uint32, message Expression) (Expression, error)

   A throw statement, which raises the exception with the given ids.

   :param serviceId: The id of the service the exception is defined in.
   :param exceptionId: The id of the exception.
   :param message: The message of the exception.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Raises the exception as :go:func:`~krpc.ExpressionThrow` does. Throws an exception if the
      service does not declare it.





.. go:func:: ExpressionToList(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   A collection as a list.

   :param arg: The collection.
   :returns: The collection as a list.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionToSet(ctx context.Context, conn *Connection, arg Expression) (Expression, error)

   A collection as a set.

   :param arg: The collection.
   :returns: The collection as a set.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Throws an exception if a value is null.





.. go:func:: ExpressionTryCatch(ctx context.Context, conn *Connection, body Expression, service string, name string, message Expression, handler Expression) (Expression, error)

   A try-catch statement that handles the named exception.

   :param body: The statement to evaluate.
   :param service: The name of the service the exception is defined in.
   :param name: The name of the exception.
   :param message: A string variable assigned the exception's message, or null.
   :param handler: The statement evaluated when the exception is caught.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Only an exception a service declares can be named, and :go:func:`~krpc.ExpressionTryCatchAll`
      handles any exception. Throws an exception if the service does not declare it.





.. go:func:: ExpressionTryCatchAll(ctx context.Context, conn *Connection, body Expression, message Expression, handler Expression) (Expression, error)

   A try-catch statement that handles any exception.

   :param body: The statement to evaluate.
   :param message: A string variable assigned the exception's message, or null.
   :param handler: The statement evaluated when an exception is caught.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionTryCatchById(ctx context.Context, conn *Connection, body Expression, serviceId uint32, exceptionId uint32, message Expression, handler Expression) (Expression, error)

   A try-catch statement that handles the exception with the given ids.

   :param body: The statement to evaluate.
   :param serviceId: The id of the service the exception is defined in.
   :param exceptionId: The id of the exception.
   :param message: A string variable assigned the exception's message, or null.
   :param handler: The statement evaluated when the exception is caught.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      Handles the exception as :go:func:`~krpc.ExpressionTryCatch` does. Throws an exception if the
      service does not declare it.





.. go:func:: ExpressionTryFinally(ctx context.Context, conn *Connection, body Expression, finalizer Expression) (Expression, error)

   A try-finally statement.

   :param body: The statement to evaluate.
   :param finalizer: The statement evaluated after the body.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The finalizer is evaluated after the body, whether or not the body raises an
      exception. A break, continue or return cannot leave the finalizer.





.. go:func:: ExpressionUnion(ctx context.Context, conn *Connection, arg1 Expression, arg2 Expression) (Expression, error)

   The values in either of two collections, with duplicates removed.

   :param arg1: The first collection.
   :param arg2: The second collection.
   :returns: The union of the two collections.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionVariable(ctx context.Context, conn *Connection, name string, type_ Type) (Expression, error)

   A local variable, declared by :go:func:`~krpc.ExpressionBlockWithVariables`.

   :param name: The name of the variable.
   :param type_: The type of the variable.
   :returns: A local variable.
   :rtype: :go:type:`~krpc.Expression`
   





.. go:func:: ExpressionWaitTicks(ctx context.Context, conn *Connection, ticks Expression) (Expression, error)

   A statement that waits for the given number of ticks.

   :param ticks: The number of ticks, an integer.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A paused update does not count. Throws an exception if the number of ticks is
      negative.





.. go:func:: ExpressionWaitUntil(ctx context.Context, conn *Connection, condition Expression, timeoutTicks Expression) (Expression, error)

   A statement that waits until a condition holds.

   :param condition: The boolean condition, evaluated at once and then in each update. It cannot itself wait.
   :param timeoutTicks: The number of ticks to wait before failing, an integer, or 0 for no timeout.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The timeout is evaluated once, when the wait starts. Throws an exception if the
      condition has not held within the timeout.





.. go:func:: ExpressionWhere(ctx context.Context, conn *Connection, arg Expression, func_ Expression) (Expression, error)

   The values of a collection for which a predicate function returns true.

   :param arg: The list or set.
   :param func_: The predicate function, taking an element of the collection.
   :returns: The filtered collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is lazily evaluated. :go:func:`~krpc.ExpressionToList` makes it concrete.





.. go:func:: ExpressionWhile(ctx context.Context, conn *Connection, condition Expression, body Expression) (Expression, error)

   A while loop, which evaluates the body while the condition is true.

   :param condition: The boolean condition.
   :param body: The statement evaluated on each iteration.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      A :go:func:`~krpc.ExpressionBreak` or :go:func:`~krpc.ExpressionContinue` in the body applies to this loop.





.. go:func:: ExpressionZip(ctx context.Context, conn *Connection, arg1 Expression, arg2 Expression, func_ Expression) (Expression, error)

   The results of a function applied to the values of two collections in pairs.

   :param arg1: The first collection.
   :param arg2: The second collection.
   :param func_: A function combining a value from each collection.
   :returns: The combined collection.
   :rtype: :go:type:`~krpc.Expression`
   

   .. note::

      The result is as long as the shorter of the two collections. It is lazily
      evaluated, and :go:func:`~krpc.ExpressionToList` makes it concrete.






.. go:type:: Type

   The type of a value a procedure takes or returns.





   .. go:method:: Code(ctx context.Context) (TypeCode, error)

      The kind of the type.

      :Property: Read-only, cannot be set
      :rtype: :go:type:`~krpc.TypeCode`
   









   .. go:method:: Name(ctx context.Context) (string, error)

      The name of a class, enumeration or structure type, or an empty string.

      :Property: Read-only, cannot be set
      :rtype: ``string``
   

   .. go:method:: Nullable(ctx context.Context) (bool, error)

      Whether a value of the type may be null.

      :Property: Read-only, cannot be set
      :rtype: ``bool``
   

      .. note::

         Any type can be nullable. A string or class value of a type that is not nullable
         is never null.


   .. go:method:: Service(ctx context.Context) (string, error)

      The service a class, enumeration or structure type is defined in, or an empty string.

      :Property: Read-only, cannot be set
      :rtype: ``string``
   






   .. go:method:: Types(ctx context.Context) ([]Type, error)

      The types of the elements of a tuple, list, set or dictionary type.

      :Property: Read-only, cannot be set
      :rtype: ``[]Type``
   

      .. note::

         The value types of a tuple, the value type of a list or set, or the key and value
         types of a dictionary. An empty list for any other type.




.. go:func:: TypeBool(ctx context.Context, conn *Connection) (Type, error)

   A boolean type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeBytes(ctx context.Context, conn *Connection) (Type, error)

   A byte sequence type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeClassType(ctx context.Context, conn *Connection, service string, name string) (Type, error)

   The type of a class defined by a service.

   :param service: The name of the service the class is defined in.
   :param name: The name of the class.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeClassTypeById(ctx context.Context, conn *Connection, serviceId uint32, classId uint32) (Type, error)

   The type of a class defined by a service, named by ids.

   :param serviceId: The id of the service the class is defined in.
   :param classId: The id of the class.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeDictionaryType(ctx context.Context, conn *Connection, keyType Type, valueType Type) (Type, error)

   A dictionary type. Throws an exception if the key type is nullable or not a valid
   key type.

   :param keyType: The type of the keys of the dictionary.
   :param valueType: The type of the values of the dictionary.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeDouble(ctx context.Context, conn *Connection) (Type, error)

   A double precision floating point number type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeEnumerationType(ctx context.Context, conn *Connection, service string, name string) (Type, error)

   The type of an enumeration defined by a service.

   :param service: The name of the service the enumeration is defined in.
   :param name: The name of the enumeration.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeEnumerationTypeById(ctx context.Context, conn *Connection, serviceId uint32, enumerationId uint32) (Type, error)

   The type of an enumeration defined by a service, named by ids.

   :param serviceId: The id of the service the enumeration is defined in.
   :param enumerationId: The id of the enumeration.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeFloat(ctx context.Context, conn *Connection) (Type, error)

   A single precision floating point number type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeInt(ctx context.Context, conn *Connection) (Type, error)

   A signed 32-bit integer type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeListType(ctx context.Context, conn *Connection, valueType Type) (Type, error)

   A list type.

   :param valueType: The type of the elements of the list.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeLong(ctx context.Context, conn *Connection) (Type, error)

   A signed 64-bit integer type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeNullableType(ctx context.Context, conn *Connection, valueType Type) (Type, error)

   A nullable type, holding a value of the given type or null.

   :param valueType: The type of the value.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeSetType(ctx context.Context, conn *Connection, valueType Type) (Type, error)

   A set type. Throws an exception if the element type is nullable.

   :param valueType: The type of the elements of the set.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeString(ctx context.Context, conn *Connection) (Type, error)

   A string type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeStructType(ctx context.Context, conn *Connection, service string, name string) (Type, error)

   The type of a structure defined by a service.

   :param service: The name of the service the structure is defined in.
   :param name: The name of the structure.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeStructTypeById(ctx context.Context, conn *Connection, serviceId uint32, structId uint32) (Type, error)

   The type of a structure defined by a service, named by ids.

   :param serviceId: The id of the service the structure is defined in.
   :param structId: The id of the structure.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeTupleType(ctx context.Context, conn *Connection, valueTypes []Type) (Type, error)

   A tuple type. Throws an exception if there are no element types or more than seven.

   :param valueTypes: The types of the elements of the tuple.
   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeUInt(ctx context.Context, conn *Connection) (Type, error)

   An unsigned 32-bit integer type.

   :rtype: :go:type:`~krpc.Type`
   





.. go:func:: TypeULong(ctx context.Context, conn *Connection) (Type, error)

   An unsigned 64-bit integer type.

   :rtype: :go:type:`~krpc.Type`
   






.. go:type:: GameScene int32

   The game scene. See :go:meth:`~krpc.Service.GameScene`.


.. go:const:: GameSceneAdministration

   The administration facility. This is a pseudo-scene, shown when the
   administration facility is open within the space center scene.


.. go:const:: GameSceneAstronautComplex

   The astronaut complex. This is a pseudo-scene, shown when the
   astronaut complex facility is open within the space center scene.


.. go:const:: GameSceneEditorSPH

   The Space Plane Hangar.


.. go:const:: GameSceneEditorVAB

   The Vehicle Assembly Building.


.. go:const:: GameSceneFlight

   The game scene showing a vessel in flight (or on the launchpad/runway).


.. go:const:: GameSceneMissionBuilder

   The mission builder.


.. go:const:: GameSceneMissionControl

   Mission control. This is a pseudo-scene, shown when the
   mission control facility is open within the space center scene.


.. go:const:: GameSceneResearchAndDevelopment

   Research and development. This is a pseudo-scene, shown when the
   research and development facility is open within the space center scene.


.. go:const:: GameSceneSpaceCenter

   The game scene showing the Kerbal Space Center buildings.


.. go:const:: GameSceneTrackingStation

   The tracking station.



.. go:type:: TypeCode int32

   The kind of a type, with the values of the communication protocol's type codes.


.. go:const:: TypeCodeBool

   A boolean.


.. go:const:: TypeCodeBytes

   A sequence of bytes.


.. go:const:: TypeCodeClass

   A class defined by a service.


.. go:const:: TypeCodeDictionary

   A dictionary, with the types of its keys and values in :go:meth:`~krpc.Type.Types`.


.. go:const:: TypeCodeDouble

   A double precision floating point number.


.. go:const:: TypeCodeEnumeration

   An enumeration defined by a service.


.. go:const:: TypeCodeEvent

   An event.


.. go:const:: TypeCodeFloat

   A single precision floating point number.


.. go:const:: TypeCodeList

   A list, with the type of its values in :go:meth:`~krpc.Type.Types`.


.. go:const:: TypeCodeProcedureCall

   A call of a procedure.


.. go:const:: TypeCodeSInt32

   A signed 32-bit integer.


.. go:const:: TypeCodeSInt64

   A signed 64-bit integer.


.. go:const:: TypeCodeSet

   A set, with the type of its values in :go:meth:`~krpc.Type.Types`.


.. go:const:: TypeCodeString

   A string.


.. go:const:: TypeCodeStruct

   A structure defined by a service.


.. go:const:: TypeCodeTuple

   A tuple, with the types of its values in :go:meth:`~krpc.Type.Types`.


.. go:const:: TypeCodeUInt32

   An unsigned 32-bit integer.


.. go:const:: TypeCodeUInt64

   An unsigned 64-bit integer.



.. go:type:: AccessorInfo struct

   The getter or setter of a property.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Procedure string

      The name of the procedure, which a call gives, such as ``Vessel_get_Name``.

   .. go:field:: Id uint32

      The id of the procedure in its service.

   .. go:field:: GameScenes []GameScene

      The game scenes the accessor is available in, or an empty list for every scene.

   .. go:field:: Deprecated bool

      Whether the accessor is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the accessor is deprecated, or an empty string.

   .. go:field:: MultiTick bool

      Whether a call of the accessor can run over several game ticks.

   .. go:field:: RequiredMods []ModRequirementInfo

      The mods the accessor requires.

   .. go:field:: NotStreamable bool

      Whether a stream cannot call the accessor.


.. go:type:: ClassInfo struct

   A class of a service.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the class.

   .. go:field:: Id uint32

      The id of the class in its service.

   .. go:field:: Base *TypeInfo

      The base class, or ``nil`` for a class with no base.

   .. go:field:: Methods []ProcedureInfo

      The methods, inherited ones included.

   .. go:field:: StaticMethods []ProcedureInfo

      The static methods.

   .. go:field:: Properties []PropertyInfo

      The properties, inherited ones included.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the class is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the class is deprecated, or an empty string.


.. go:type:: ClientInfo struct

   A client connected to the server.

   .. note::

      See :go:meth:`~krpc.Service.Clients`.


   .. go:field:: Id []byte

      The identifier of the client.

   .. go:field:: Name string

      The name of the client, or an empty string if it has no name.

   .. go:field:: Address string

      The address of the client.


.. go:type:: EnumerationInfo struct

   An enumeration of a service.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the enumeration.

   .. go:field:: Id uint32

      The id of the enumeration in its service.

   .. go:field:: Values []EnumerationValueInfo

      The values, in the order they are declared.

   .. go:field:: Flags bool

      Whether the values are flags, which combine.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the enumeration is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the enumeration is deprecated, or an empty string.


.. go:type:: EnumerationValueInfo struct

   A value of an enumeration.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the value.

   .. go:field:: Value int32

      The number of the value.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the value is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the value is deprecated, or an empty string.


.. go:type:: ExceptionInfo struct

   An exception of a service.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the exception.

   .. go:field:: Id uint32

      The id of the exception in its service.

   .. go:field:: MappedType string

      The name of the .NET exception the server sends as this one, or an empty string.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the exception is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the exception is deprecated, or an empty string.


.. go:type:: ModRequirementInfo struct

   A requirement of a procedure, for one of the named mods to be installed.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Mods []string

      The names of the mods, one of which must be installed.


.. go:type:: ParameterInfo struct

   A parameter of a procedure.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the parameter.

   .. go:field:: Type TypeInfo

      The type of the parameter.

   .. go:field:: HasDefaultValue bool

      Whether the parameter has a default value.

   .. go:field:: DefaultValue []byte

      The default value, encoded as an argument of the parameter's type.

   .. go:field:: DefaultValueIsNull bool

      Whether the default value is null.


.. go:type:: ProcedureInfo struct

   A procedure of a service, or a method or static method of a class.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the member.

   .. go:field:: Procedure string

      The name of the procedure, which a call gives, such as ``Vessel_GetPosition``.

   .. go:field:: Id uint32

      The id of the procedure in its service.

   .. go:field:: Parameters []ParameterInfo

      The parameters, without the instance of a method.

   .. go:field:: ReturnType *TypeInfo

      The type of the return value, or ``nil`` for none.

   .. go:field:: GameScenes []GameScene

      The game scenes the procedure is available in, or an empty list for every scene.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the procedure is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the procedure is deprecated, or an empty string.

   .. go:field:: Internal bool

      Whether the procedure is for client libraries only.

   .. go:field:: MultiTick bool

      Whether a call of the procedure can run over several game ticks.

   .. go:field:: RequiredMods []ModRequirementInfo

      The mods the procedure requires.

   .. go:field:: NotStreamable bool

      Whether a stream cannot call the procedure.


.. go:type:: PropertyInfo struct

   A property of a service or a class.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the property.

   .. go:field:: Type TypeInfo

      The type of the property.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Getter *AccessorInfo

      The getter, or ``nil`` for a property that cannot be read.

   .. go:field:: Setter *AccessorInfo

      The setter, or ``nil`` for a property that cannot be set.


.. go:type:: ServerSettings struct

   The settings that control how the server executes calls.

   .. note::

      See :go:field:`~krpc.ServerStatus.Settings`.


   .. go:field:: AdaptiveRateControl bool

      Whether the server adapts its time per frame to hold the frame rate at
      :go:field:`~krpc.ServerSettings.TargetFrameRate`.

   .. go:field:: TargetFrameRate uint32

      The lowest frame rate the server's work pushes the game to, in frames per second.

   .. go:field:: MaxTimePerFrame uint32

      The server's budget per frame, or its ceiling with adaptive rate control, in microseconds.

   .. go:field:: MaxCallWait uint32

      The longest the server waits for a client's next call, in microseconds.

   .. go:field:: TickHoldTimeout uint32

      The longest time a client may hold the game on one physics tick, in microseconds.


.. go:type:: ServerStatistics struct

   The performance statistics of the server.

   .. note::

      See :go:field:`~krpc.ServerStatus.Statistics`.


   .. go:field:: BytesRead uint64

      The number of bytes received from clients.

   .. go:field:: BytesWritten uint64

      The number of bytes sent to clients.

   .. go:field:: BytesReadRate float32

      The rate bytes are received from clients, in bytes per second.

   .. go:field:: BytesWrittenRate float32

      The rate bytes are sent to clients, in bytes per second.

   .. go:field:: RpcsExecuted uint64

      The number of calls executed.

   .. go:field:: RpcRate float32

      The number of calls executed per second.

   .. go:field:: FrameRate float32

      The game's frame rate, in frames per second.

   .. go:field:: TimePerFrame float32

      The server's time per frame, in seconds: executing calls, waiting for them and
      updating streams.

   .. go:field:: ExecTimePerFrame float32

      The time spent executing calls per frame, in seconds.

   .. go:field:: WaitTimePerFrame float32

      The time spent waiting for calls per frame, in seconds.

   .. go:field:: StreamTimePerFrame float32

      The time spent updating streams per frame, in seconds.

   .. go:field:: BudgetPerFrame float32

      The time the server may spend per frame, in seconds.

   .. go:field:: MedianTurnaround float32

      The median time between a response and the client's next call, over the
      clients' recent calls, in seconds.

   .. go:field:: DeferredCalls uint32

      The number of calls left for the next update, because the update ran out of time
      or the call takes several ticks.

   .. go:field:: Streams uint32

      The number of open streams, events included.

   .. go:field:: StreamEvaluations uint64

      The number of stream evaluations, one per stream per update.

   .. go:field:: StreamEvaluationRate float32

      The number of stream evaluations per second.

   .. go:field:: StreamUpdatesSent uint64

      The number of stream updates sent to clients.


.. go:type:: ServerStatus struct

   The status of the server.

   .. note::

      See :go:meth:`~krpc.Service.GetStatus`.


   .. go:field:: Version string

      The version of the server, or ``unknown``.

   .. go:field:: ProtocolVersion uint32

      The protocol version of the connection.

   .. go:field:: Settings ServerSettings

      The settings of the server.

   .. go:field:: Statistics ServerStatistics

      The performance statistics of the server.


.. go:type:: ServiceInfo struct

   A service, with its procedures, properties, classes, enumerations, structures and
   exceptions.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the service.

   .. go:field:: Id uint32

      The id of the service.

   .. go:field:: Procedures []ProcedureInfo

      The procedures of the service, internal ones included.

   .. go:field:: Properties []PropertyInfo

      The properties of the service.

   .. go:field:: Classes []ClassInfo

      The classes.

   .. go:field:: Enumerations []EnumerationInfo

      The enumerations.

   .. go:field:: Structs []StructInfo

      The structures.

   .. go:field:: Exceptions []ExceptionInfo

      The exceptions.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the service is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the service is deprecated, or an empty string.


.. go:type:: StructFieldInfo struct

   A field of a structure.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the field.

   .. go:field:: Type TypeInfo

      The type of the field.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the field is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the field is deprecated, or an empty string.


.. go:type:: StructInfo struct

   A structure of a service.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Name string

      The name of the structure.

   .. go:field:: Id uint32

      The id of the structure in its service.

   .. go:field:: Fields []StructFieldInfo

      The fields, in the order they are declared and sent in.

   .. go:field:: Documentation string

      The documentation, as XML.

   .. go:field:: Deprecated bool

      Whether the structure is deprecated.

   .. go:field:: DeprecatedReason string

      The reason the structure is deprecated, or an empty string.


.. go:type:: TypeInfo struct

   A type in a service definition.

   .. note::

      See :go:meth:`~krpc.Service.Services`.


   .. go:field:: Kind TypeCode

      The kind of the type.

   .. go:field:: Service string

      The service of a class, enumeration or structure, or an empty string.

   .. go:field:: Name string

      The name of a class, enumeration or structure, or an empty string.

   .. go:field:: ServiceId uint32

      The id of the service of a class, enumeration or structure, or 0.

   .. go:field:: Id uint32

      The id of a class, enumeration or structure in its service, or 0.

   .. go:field:: Nullable bool

      Whether a value of the type may be null.

   .. go:field:: Types []TypeInfo

      The value types of a tuple, list, set or dictionary.


.. go:type:: ArgumentError struct

   A method was invoked where at least one of the passed arguments does not
   meet the parameter specification of the method.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: ArgumentNullError struct

   A null reference was passed to a method that does not accept it as a valid argument.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: ArgumentOutOfRangeError struct

   The value of an argument is outside the allowable range of values as defined by the invoked method.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: DivideByZeroError struct

   An integer was divided by zero.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: Error struct

   A general error, described by its message.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: IndexOutOfRangeError struct

   An index was outside the bounds of a collection, string or array.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: InvalidOperationError struct

   A method call was made to a method that is invalid
   given the current state of the object.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: KeyNotFoundError struct

   A key was not found in a dictionary.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: NotSupportedError struct

   A method was invoked that is not supported.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: NullReferenceError struct

   A value was null where its type does not allow one.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: ObjectDestroyedError struct

   The game object that a service object refers to no longer exists,
   so the object cannot be used. For example, the part it represents
   was destroyed, or the vessel it belongs to was recovered.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.

   .. note::

      See :go:type:`~krpc.ObjectNotLoadedError` for a game object that exists but is not
      loaded.

.. go:type:: ObjectNotLoadedError struct

   The game object that a service object refers to exists, but is not loaded.
   For example, the game is loading, or the vessel carrying the part is unloaded.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.

   .. note::

      See :go:type:`~krpc.ObjectDestroyedError` for a game object that no longer exists.

.. go:type:: OverflowError struct

   An arithmetic or conversion operation overflowed.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: StreamRemovedError struct

   A stream was removed by the server, e.g. an event that has finished.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: TimeoutError struct

   An operation did not complete in the time allotted to it.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.



.. go:type:: UnsupportedSceneError struct

   The procedure is not available in the current game scene.

   Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches.
