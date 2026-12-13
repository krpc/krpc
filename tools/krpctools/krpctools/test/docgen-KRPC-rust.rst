.. default-domain:: rust
.. highlight:: rust

.. rust:module:: krpc::krpc


.. rust:struct:: Krpc

   Main kRPC service, used by clients to interact with basic server functionality.

   Made with ``Krpc::new(&conn)``. A member also has a ``_call`` form, for
   :ref:`async code <rust-client-async>` and :ref:`streams <rust-client-streams>`, and a
   ``_call_template`` form for :ref:`server side functions <rust-client-functions>`.

   .. rust:fn:: clients(&self) -> krpc::Result<Vec<ClientInfo>>

      The clients that are currently connected to the server.

      :Property: Read-only, cannot be set
   

   .. rust:fn:: game_scene(&self) -> krpc::Result<GameScene>
              set_game_scene(&self, value: GameScene) -> krpc::Result<()>

      The current game scene. Setting this switches the game to the given
      scene, or opens/closes the corresponding facility for the pseudo-scenes.
      Scene changes happen asynchronously: setting this property returns
      immediately, and clients should poll it until it reports the requested
      scene. Setting it to :rust:variant:`~krpc::krpc::GameScene::Flight` resumes the save's
      active vessel, and fails if there is none. Moving between
      :rust:variant:`~krpc::krpc::GameScene::EditorVab` and :rust:variant:`~krpc::krpc::GameScene::EditorSph`
      keeps the vessel that is being constructed, as the game's own switch
      editor button does. Leaving flight saves the game first, unless the game
      cannot be saved, e.g. while under acceleration.

      :Property: Can be read or written
   

   .. rust:fn:: game_state_loads(&self) -> krpc::Result<u32>

      The number of game states that have finished loading.

      :Property: Read-only, cannot be set
   

      .. note::

         Increases once a game load, quickload, revert or scene change has finished.

   .. rust:fn:: get_client_id(&self) -> krpc::Result<Vec<u8>>

      Returns the identifier for the current client.

   

   .. rust:fn:: get_client_name(&self) -> krpc::Result<String>

      Returns the name of the current client.
      This is an empty string if the client has no name.

   

   .. rust:fn:: get_status(&self) -> krpc::Result<ServerStatus>

      Returns the status of the server, with its version, settings and performance statistics.

   

   .. rust:fn:: hold_tick(&self) -> krpc::Result<()>

      Hold the game on its current physics tick until :rust:fn:`~krpc::krpc::Krpc::release_tick` is called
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

   .. rust:fn:: next_tick(&self) -> krpc::Result<()>

      Let the game move on from the tick being held and hold the one after it, so that a
      program acts on consecutive physics ticks. Holds the soonest tick it can if no tick
      is currently being held.

   
      :Multi-Tick: May take more than one game update to complete.

      .. note::

         A release and a hold made as two separate calls let the game advance between them.
         This takes the next tick without that gap. Call it at the top of a loop that has to
         act on every tick, work, and come back to it.

         The game advances one tick per call, so it runs at the rate of the loop for as long
         as the loop runs. End the loop with :rust:fn:`~krpc::krpc::Krpc::release_tick`.

         Every limit of :rust:fn:`~krpc::krpc::Krpc::hold_tick` applies, the timeout included. A hold lost to
         the timeout is not reported, and the next call takes whatever tick it lands on.

   .. rust:fn:: paused(&self) -> krpc::Result<bool>
              set_paused(&self, value: bool) -> krpc::Result<()>

      Whether the game is paused.

      :Property: Can be read or written
   

   .. rust:fn:: release_tick(&self) -> krpc::Result<()>

      Let the game move on from the tick that :rust:fn:`~krpc::krpc::Krpc::hold_tick` held it on. Does
      nothing when no tick is held, which is the case once a hold has timed out.

   

   .. rust:fn:: services(&self) -> krpc::Result<Vec<ServiceInfo>>

      The services the server provides, with their procedures, properties, classes,
      enumerations, structures and exceptions, sorted by name.

      :Property: Read-only, cannot be set
   



.. rust:struct:: Expression

   A server side expression.

   .. note::

      Numeric operands of differing types are converted to a common type.

   .. rust:fn:: add(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Numerical addition.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: aggregate(connection: &krpc::Connection, arg: &Expression, func: &Expression) -> krpc::Result<Expression>

      The result of applying an accumulator function over a collection.

      :param arg: The collection.
      :param func: The accumulator function.
      :returns: The accumulated value.
   

      .. note::

         Throws an exception if the collection is empty.

   .. rust:fn:: aggregate_with_seed(connection: &krpc::Connection, arg: &Expression, seed: &Expression, func: &Expression) -> krpc::Result<Expression>

      The result of applying an accumulator function over a collection, starting from a seed.

      :param arg: The collection.
      :param seed: The seed value.
      :param func: The accumulator function.
      :returns: The accumulated value.
   

      .. note::

         The seed widens to the type of the accumulated value, the function's result.

   .. rust:fn:: all(connection: &krpc::Connection, arg: &Expression, predicate: &Expression) -> krpc::Result<Expression>

      Whether a predicate function returns true for every value of a collection.

      :param arg: The collection.
      :param predicate: The predicate function.
      :returns: Whether all items satisfy the predicate.
   

   .. rust:fn:: and(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Logical or bitwise and, which evaluates both operands.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

      .. note::

         Also takes two values of a flags enumeration, and gives the values they share.

   .. rust:fn:: any(connection: &krpc::Connection, arg: &Expression, predicate: &Expression) -> krpc::Result<Expression>

      Whether a predicate function returns true for any value of a collection.

      :param arg: The collection.
      :param predicate: The predicate function.
      :returns: Whether any item satisfies the predicate.
   

   .. rust:fn:: append(connection: &krpc::Connection, collection: &Expression, value: &Expression) -> krpc::Result<Expression>

      A statement adding a value to a list or a set.

      :param collection: The list or set to add to.
      :param value: The value to add.
   

      .. note::

         The value goes on the end of a list. A set holding the value is left unchanged.

   .. rust:fn:: assign(connection: &krpc::Connection, variable: &Expression, value: &Expression) -> krpc::Result<Expression>

      An assignment to a local variable, state variable or function parameter.

      :param variable: The variable to assign to.
      :param value: The value to assign.
   

      .. note::

         The value's type must be assignable to the variable's type. A numeric value of a
         different type is widened, and narrowing it requires a cast.

   .. rust:fn:: average(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The average of the values of a collection.

      :param arg: The list or set.
      :returns: The average of the elements in the collection.
   

      .. note::

         Throws an exception if the collection is empty and its values are not nullable.

   .. rust:fn:: block(connection: &krpc::Connection, statements: &[Expression]) -> krpc::Result<Expression>

      A block of statements, whose value is that of its last statement.

      :param statements: The statements.
   

   .. rust:fn:: block_with_variables(connection: &krpc::Connection, variables: &[Expression], statements: &[Expression]) -> krpc::Result<Expression>

      A block of statements with local variables.

      :param variables: The local variables of the block.
      :param statements: The statements.
   

      .. note::

         The value of the block is that of its last statement. The variables are in scope
         for the statements of the block, including within nested functions.

   .. rust:fn:: break_(connection: &krpc::Connection) -> krpc::Result<Expression>

      A break statement, which ends the enclosing loop or :rust:fn:`~krpc::krpc::Expression::switch`.

   

   .. rust:fn:: build_dictionary(connection: &krpc::Connection, arg: &Expression, key_func: &Expression, value_func: &Expression) -> krpc::Result<Expression>

      A dictionary built from a collection, with a key and a value computed from each
      element.

      :param arg: The list or set.
      :param key_func: The function computing an element's key.
      :param value_func: The function computing an element's value.
      :returns: The dictionary.
   

      .. note::

         A repeated key takes the last of its values.

   .. rust:fn:: call(connection: &krpc::Connection, call: &impl krpc::Procedure) -> krpc::Result<Expression>

      An RPC call.

      :param call: The procedure call.
   

      .. note::

         The instance the call is made on, and the values of its arguments, are fixed
         when the expression is created. A call to a procedure with no return value is
         evaluated for its effects, as a statement in a :rust:fn:`~krpc::krpc::Expression::block`. A collection the
         procedure returns is copied, as a client would receive it.

   .. rust:fn:: call_with_arguments(connection: &krpc::Connection, call: &impl krpc::Procedure, args: &HashMap<i32, Expression>) -> krpc::Result<Expression>

      An RPC call, with its arguments computed by expressions.

      :param call: The call template.
      :param args: Expressions computing the call's arguments, by position.
   

      .. note::

         The call is a call template, which names the procedure and carries no arguments.
         Position 0 is the instance of a class method or property. A position with no
         expression takes the parameter's default. A collection the procedure returns is
         copied, as a client would receive it. Throws an exception if the call carries an
         argument.

   .. rust:fn:: cast(connection: &krpc::Connection, arg: &Expression, type_: &Type) -> krpc::Result<Expression>

      A value cast to the given type.

      :param arg: The value to cast.
      :param type_: Type to cast the argument to.
   

      .. note::

         A tuple or collection is cast element by element, and each object in it to its own
         class or a base class. A single object cast to a class derived from its class throws
         an exception when the function runs, unless it is an object of that class or of a class
         derived from it.

   .. rust:fn:: clear(connection: &krpc::Connection, collection: &Expression) -> krpc::Result<Expression>

      A statement removing every value from a list or a set, or every entry from a dictionary.

      :param collection: The list, set or dictionary.
   

   .. rust:fn:: concat(connection: &krpc::Connection, arg1: &Expression, arg2: &Expression) -> krpc::Result<Expression>

      The values of one collection followed by those of another.

      :param arg1: The first collection.
      :param arg2: The second collection.
      :returns: The first collection followed by the second.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: conditional(connection: &krpc::Connection, condition: &Expression, if_true: &Expression, if_false: &Expression) -> krpc::Result<Expression>

      The second argument if the condition is true, and the third argument otherwise.

      :param condition: The boolean condition.
      :param if_true: The value when the condition is true.
      :param if_false: The value when the condition is false.
   

      .. note::

         Throws an exception if the two values have no common type.

   .. rust:fn:: conditional_and(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Logical and, which evaluates the second operand only when the first is true.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: conditional_or(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Logical or, which evaluates the second operand only when the first is false.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: constant_bool(connection: &krpc::Connection, value: bool) -> krpc::Result<Expression>

      A constant value of boolean type.

      :param value: The value.
   

   .. rust:fn:: constant_bytes(connection: &krpc::Connection, value: &[u8]) -> krpc::Result<Expression>

      A constant value of bytes type.

      :param value: The value.
   

   .. rust:fn:: constant_double(connection: &krpc::Connection, value: f64) -> krpc::Result<Expression>

      A constant value of double precision floating point type.

      :param value: The value.
   

   .. rust:fn:: constant_enum(connection: &krpc::Connection, service: &str, name: &str, value: i32) -> krpc::Result<Expression>

      A constant value of an enumeration a service defines.

      :param service: The name of the service the enumeration is defined in.
      :param name: The name of the enumeration.
      :param value: The value of the member of the enumeration.
   

   .. rust:fn:: constant_enum_by_id(connection: &krpc::Connection, service_id: u32, enumeration_id: u32, value: i32) -> krpc::Result<Expression>

      A constant value of an enumeration a service defines, named by ids.

      :param service_id: The id of the service the enumeration is defined in.
      :param enumeration_id: The id of the enumeration.
      :param value: The value of the member of the enumeration.
   

   .. rust:fn:: constant_float(connection: &krpc::Connection, value: f32) -> krpc::Result<Expression>

      A constant value of single precision floating point type.

      :param value: The value.
   

   .. rust:fn:: constant_int(connection: &krpc::Connection, value: i32) -> krpc::Result<Expression>

      A constant value of integer type.

      :param value: The value.
   

   .. rust:fn:: constant_long(connection: &krpc::Connection, value: i64) -> krpc::Result<Expression>

      A constant value of long integer type.

      :param value: The value.
   

   .. rust:fn:: constant_null(connection: &krpc::Connection, type_: &Type) -> krpc::Result<Expression>

      A null constant of the given type.

      :param type_: The type of the value.
   

      .. note::

         The type is made nullable, as by :rust:fn:`~krpc::krpc::Type::nullable_type`.

   .. rust:fn:: constant_object(connection: &krpc::Connection, value: u64) -> krpc::Result<Expression>

      A constant object, an instance of a class a service defines.

      :param value: The object identifier of the object.
   

      .. note::

         The object is given by its object identifier.

   .. rust:fn:: constant_string(connection: &krpc::Connection, value: &str) -> krpc::Result<Expression>

      A constant value of string type.

      :param value: The value.
   

   .. rust:fn:: constant_uint(connection: &krpc::Connection, value: u32) -> krpc::Result<Expression>

      A constant value of unsigned integer type.

      :param value: The value.
   

   .. rust:fn:: constant_ulong(connection: &krpc::Connection, value: u64) -> krpc::Result<Expression>

      A constant value of unsigned long integer type.

      :param value: The value.
   

   .. rust:fn:: contains(connection: &krpc::Connection, arg: &Expression, value: &Expression) -> krpc::Result<Expression>

      Whether a collection contains a value.

      :param arg: The collection.
      :param value: The value to look for.
      :returns: Whether the collection contains the value.
   

   .. rust:fn:: contains_key(connection: &krpc::Connection, dictionary: &Expression, key: &Expression) -> krpc::Result<Expression>

      Whether a dictionary contains a key.

      :param dictionary: The dictionary.
      :param key: The key to look for.
      :returns: Whether the dictionary contains the key.
   

   .. rust:fn:: continue_(connection: &krpc::Connection) -> krpc::Result<Expression>

      A continue statement, which skips to the next iteration of the enclosing loop.

   

   .. rust:fn:: convert_to_string(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The string representation of a value.

      :param arg: The value to convert.
      :returns: The string representation of the value.
   

      .. note::

         A value other than a number, boolean, string or enumeration converts as .NET
         formats it, which for a collection is the name of its type. Throws an exception if
         the value is null.

   .. rust:fn:: count(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The number of values in a collection.

      :param arg: The list, set or dictionary.
      :returns: The number of elements in the collection.
   

   .. rust:fn:: create_dictionary(connection: &krpc::Connection, keys: &[Expression], values: &[Expression]) -> krpc::Result<Expression>

      A dictionary of the given keys and corresponding values, with numbers widened to
      their common type. Throws an exception if there are no keys, the counts differ, the
      keys are not of a valid key type, or a key is null.

      :param keys: The keys.
      :param values: The values.
      :returns: The dictionary.
   

      .. note::

         A repeated key takes the last of its values.

   .. rust:fn:: create_empty_dictionary(connection: &krpc::Connection, key_type: &Type, value_type: &Type) -> krpc::Result<Expression>

      An empty dictionary of the given key and value types. Throws an exception if the
      key type is nullable or not a valid key type.

      :param key_type: The type of the dictionary's keys.
      :param value_type: The type of the dictionary's values.
      :returns: The empty dictionary.
   

   .. rust:fn:: create_empty_list(connection: &krpc::Connection, value_type: &Type) -> krpc::Result<Expression>

      An empty list of the given value type.

      :param value_type: The type of the values the list holds.
      :returns: The empty list.
   

   .. rust:fn:: create_empty_set(connection: &krpc::Connection, value_type: &Type) -> krpc::Result<Expression>

      An empty set of the given value type. Throws an exception if the value type is
      nullable.

      :param value_type: The type of the values the set holds.
      :returns: The empty set.
   

   .. rust:fn:: create_list(connection: &krpc::Connection, values: &[Expression]) -> krpc::Result<Expression>

      A list of the given values, with numbers widened to their common type. Throws an
      exception if there are no values.

      :param values: The values.
      :returns: The list.
   

   .. rust:fn:: create_set(connection: &krpc::Connection, values: &HashSet<Expression>) -> krpc::Result<Expression>

      A set of the given values, with numbers widened to their common type. Throws an
      exception if there are no values, or a value is null.

      :param values: The values.
      :returns: The set.
   

      .. note::

         The values are evaluated in an unspecified order.

   .. rust:fn:: create_struct(connection: &krpc::Connection, type_: &Type, field_values: &[Expression]) -> krpc::Result<Expression>

      A structure with the given field values. Throws an exception if the field values do
      not match its fields.

      :param type_: The type of the structure.
      :param field_values: The values of the structure's fields, in the order the structure declares them.
      :returns: The structure.
   

   .. rust:fn:: create_tuple(connection: &krpc::Connection, elements: &[Expression]) -> krpc::Result<Expression>

      A tuple of the given elements. Throws an exception if there are no elements or more
      than seven.

      :param elements: The elements.
      :returns: The tuple.
   

   .. rust:fn:: dictionary_keys(connection: &krpc::Connection, dictionary: &Expression) -> krpc::Result<Expression>

      The keys of a dictionary, as a list.

      :param dictionary: The dictionary.
      :returns: The keys of the dictionary.
   

      .. note::

         The collection operations take the keys of a dictionary from here, and its values
         from :rust:fn:`~krpc::krpc::Expression::dictionary_values`.

   .. rust:fn:: dictionary_values(connection: &krpc::Connection, dictionary: &Expression) -> krpc::Result<Expression>

      The values of a dictionary, as a list.

      :param dictionary: The dictionary.
      :returns: The values of the dictionary.
   

   .. rust:fn:: distinct(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The values of a collection with duplicates removed, keeping the first
      occurrence of each.

      :param arg: The collection.
      :returns: The distinct values of the collection.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: divide(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Numerical division.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: element_at(connection: &krpc::Connection, arg: &Expression, index: &Expression) -> krpc::Result<Expression>

      The value at the given position in a collection.

      :param arg: The collection.
      :param index: The position of the value, counting from zero.
      :returns: The value at the given position.
   

      .. note::

         Throws an exception if the index is out of range.

   .. rust:fn:: equal(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Equality comparison.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

      .. note::

         Collections, tuples, bytes and structures compare by their contents. Throws an
         exception if the operands are of unrelated types.

   .. rust:fn:: except(connection: &krpc::Connection, arg1: &Expression, arg2: &Expression) -> krpc::Result<Expression>

      The values of the first collection that are not in the second, with
      duplicates removed.

      :param arg1: The first collection.
      :param arg2: The second collection.
      :returns: The difference between the two collections.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: exclusive_or(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Logical or bitwise exclusive or.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

      .. note::

         Also takes two values of a flags enumeration, and gives the values in only one of them.

   .. rust:fn:: first(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The first value of a collection.

      :param arg: The collection.
      :returns: The first value.
   

      .. note::

         Throws an exception if the collection is empty.

   .. rust:fn:: for_each(connection: &krpc::Connection, variable: &Expression, collection: &Expression, body: &Expression) -> krpc::Result<Expression>

      A loop that evaluates the body once for each value of a collection.

      :param variable: The loop variable.
      :param collection: The collection to iterate over.
      :param body: The statement evaluated on each iteration.
   

      .. note::

         The loop variable is a local variable declared by an enclosing
         :rust:fn:`~krpc::krpc::Expression::block_with_variables`, or a parameter of an enclosing :rust:fn:`~krpc::krpc::Expression::lambda`.
         A :rust:fn:`~krpc::krpc::Expression::break_` or :rust:fn:`~krpc::krpc::Expression::continue_` in the body applies to this loop.

   .. rust:fn:: get(connection: &krpc::Connection, arg: &Expression, index: &Expression) -> krpc::Result<Expression>

      An element of a tuple, list or dictionary.

      :param arg: The tuple, list or dictionary.
      :param index: The index or key of the element.
      :returns: The element.
   

      .. note::

         A tuple takes a constant integer index, a list a zero indexed integer and a
         dictionary a key. Throws an exception if the index is out of range or the key is
         missing, and for a tuple when the expression is created.

   .. rust:fn:: get_field(connection: &krpc::Connection, arg: &Expression, name: &str) -> krpc::Result<Expression>

      The value of a field of a structure. Throws an exception if the value is not a
      structure, or has no field of the given name.

      :param arg: The structure.
      :param name: The name of the field to access.
      :returns: The value of the field.
   

   .. rust:fn:: get_field_by_index(connection: &krpc::Connection, arg: &Expression, index: i32) -> krpc::Result<Expression>

      The value of a field of a structure, named by its position. Throws an exception if
      the value is not a structure, or the index is out of range.

      :param arg: The structure.
      :param index: The position of the field to access.
      :returns: The value of the field.
   

      .. note::

         The fields are numbered from 0, in the order the structure defines them.

   .. rust:fn:: greater_than(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Greater than numerical comparison.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: greater_than_or_equal(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Greater than or equal numerical comparison.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: group_by(connection: &krpc::Connection, arg: &Expression, key: &Expression) -> krpc::Result<Expression>

      The values of a collection grouped by the key a function produces for each of them.

      :param arg: The collection.
      :param key: A function producing the key to group values by.
      :returns: A dictionary of each key to the values that produced it.
   

   .. rust:fn:: has_return_type(&self) -> krpc::Result<bool>

      Whether the expression evaluates to a value.

      :Property: Read-only, cannot be set
   

      .. note::

         An expression with no value has no :rust:fn:`~krpc::krpc::Expression::return_type`. An empty
         collection and no value both encode to an empty sequence of bytes.

   .. rust:fn:: if_then(connection: &krpc::Connection, condition: &Expression, body: &Expression) -> krpc::Result<Expression>

      An if statement, with no value.

      :param condition: The boolean condition.
      :param body: The statement evaluated when the condition is true.
   

      .. note::

         Use :rust:fn:`~krpc::krpc::Expression::conditional` for an if-then-else that produces a value.

   .. rust:fn:: if_then_else(connection: &krpc::Connection, condition: &Expression, body: &Expression, else_body: &Expression) -> krpc::Result<Expression>

      An if-else statement, with no value.

      :param condition: The boolean condition.
      :param body: The statement evaluated when the condition is true.
      :param else_body: The statement evaluated when the condition is false.
   

      .. note::

         Use :rust:fn:`~krpc::krpc::Expression::conditional` for an if-then-else that produces a value.

   .. rust:fn:: intersect(connection: &krpc::Connection, arg1: &Expression, arg2: &Expression) -> krpc::Result<Expression>

      The values in both of two collections, with duplicates removed.

      :param arg1: The first collection.
      :param arg2: The second collection.
      :returns: The intersection of the two collections.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: invoke(connection: &krpc::Connection, function: &Expression, args: &HashMap<String, Expression>) -> krpc::Result<Expression>

      A function call.

      :param function: The function to call.
      :param args: The arguments to call the function with.
      :returns: A function call.
   

   .. rust:fn:: is_instance(connection: &krpc::Connection, value: &Expression, type_: &Type) -> krpc::Result<Expression>

      Whether a value is an object of a class, or of a class derived from it.

      :param value: The value.
      :param type_: The class.
   

      .. note::

         A null value is not. Throws an exception if the value is not an object, or if no object
         of its class can be an object of the given class.

   .. rust:fn:: is_null(connection: &krpc::Connection, value: &Expression) -> krpc::Result<Expression>

      Whether a value is null. Throws an exception if the type of the value cannot be null.

      :param value: The value.
   

   .. rust:fn:: lambda(connection: &krpc::Connection, parameters: &[Expression], body: &Expression) -> krpc::Result<Expression>

      A function with the given parameters and body.

      :param parameters: The parameters of the function.
      :param body: The body of the function.
      :returns: A function.
   

      .. note::

         The body is an expression or a block of statements, and a body with no value is
         evaluated for its effects. A :rust:fn:`~krpc::krpc::Expression::return_` or :rust:fn:`~krpc::krpc::Expression::return_nothing`
         statement ends the evaluation.

   .. rust:fn:: last(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The last value of a collection.

      :param arg: The collection.
      :returns: The last value.
   

      .. note::

         Throws an exception if the collection is empty.

   .. rust:fn:: left_shift(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Bitwise left shift.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

      .. note::

         Only the low 5 bits of the count are used for a 32-bit value, and the low 6 bits
         for a 64-bit value.

   .. rust:fn:: less_than(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Less than numerical comparison.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: less_than_or_equal(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Less than or equal numerical comparison.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: match_(connection: &krpc::Connection, value: &Expression, cases: &[Vec<Expression>], bodies: &[Expression]) -> krpc::Result<Expression>

      A match statement, which evaluates the first matching case.

      :param value: The value to match.
      :param cases: The test values of each case.
      :param bodies: The statement of each case.
   

      .. note::

         Test values compare as for :rust:fn:`~krpc::krpc::Expression::equal`, and a case with none is the default.
         A :rust:fn:`~krpc::krpc::Expression::break_` in a body ends the enclosing loop.

   .. rust:fn:: max(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The largest value of a collection.

      :param arg: The list or set.
      :returns: The largest value in the collection.
   

      .. note::

         Throws an exception if the collection is empty and its values are not nullable.

   .. rust:fn:: max_by(connection: &krpc::Connection, arg: &Expression, key: &Expression) -> krpc::Result<Expression>

      The value of a collection with the largest key.

      :param arg: The collection.
      :param key: A function producing the key to compare values by.
      :returns: The value with the largest key.
   

      .. note::

         Throws an exception if the collection is empty.

   .. rust:fn:: min(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The smallest value of a collection.

      :param arg: The list or set.
      :returns: The smallest value in the collection.
   

      .. note::

         Throws an exception if the collection is empty and its values are not nullable.

   .. rust:fn:: min_by(connection: &krpc::Connection, arg: &Expression, key: &Expression) -> krpc::Result<Expression>

      The value of a collection with the smallest key.

      :param arg: The collection.
      :param key: A function producing the key to compare values by.
      :returns: The value with the smallest key.
   

      .. note::

         Throws an exception if the collection is empty.

   .. rust:fn:: modulo(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Numerical modulo operator.

      :param arg0: The first operand.
      :param arg1: The second operand.
      :returns: The remainder of arg0 divided by arg1
   

   .. rust:fn:: multiply(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Numerical multiplication.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: negate(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      Numerical negation, which negates a uint as a long.

      :param arg: The operand.
   

   .. rust:fn:: not(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      Logical or bitwise negation.

      :param arg: The operand.
   

      .. note::

         Also takes a value of a flags enumeration, and gives the declared values it does not hold.

   .. rust:fn:: not_equal(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Inequality comparison.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

      .. note::

         Collections, tuples, bytes and structures compare by their contents. Throws an
         exception if the operands are of unrelated types.

   .. rust:fn:: or(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Logical or bitwise or, which evaluates both operands.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

      .. note::

         Also takes two values of a flags enumeration, and gives their combination.

   .. rust:fn:: order_by(connection: &krpc::Connection, arg: &Expression, key: &Expression) -> krpc::Result<Expression>

      The values of a collection ordered by the key a function produces for each of them.

      :param arg: The collection to order.
      :param key: A function producing the key to order values by.
      :returns: The ordered collection.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: parameter(connection: &krpc::Connection, name: &str, type_: &Type) -> krpc::Result<Expression>

      A named parameter of a function.

      :param name: The name of the parameter.
      :param type_: The type of the parameter.
      :returns: A named parameter.
   

      .. note::

         A value is bound to it by name with :rust:fn:`~krpc::krpc::Expression::invoke`, or by its position in
         the parameters of a :rust:fn:`~krpc::krpc::Expression::lambda`.

   .. rust:fn:: parameter_types(&self) -> krpc::Result<Vec<Type>>

      The types of the function's parameters.

      :Property: Read-only, cannot be set
   

      .. note::

         Empty for a function that is not created with :rust:fn:`~krpc::krpc::Expression::lambda`.

   .. rust:fn:: power(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Numerical power operator.

      :param arg0: The first operand.
      :param arg1: The second operand.
      :returns: arg0 raised to the power of arg1, at the common type of the operands
   

   .. rust:fn:: remove(connection: &krpc::Connection, collection: &Expression, value: &Expression) -> krpc::Result<Expression>

      A removal of a value from a list or a set, or of an entry from a dictionary.

      :param collection: The list, set or dictionary.
      :param value: The value to remove, or the key of the entry to remove.
      :returns: Whether the collection held the value.
   

      .. note::

         The first occurrence is removed from a list.

   .. rust:fn:: remove_at(connection: &krpc::Connection, list: &Expression, index: &Expression) -> krpc::Result<Expression>

      A statement removing the element at an index of a list.

      :param list: The list.
      :param index: The index of the element, counting from zero.
   

      .. note::

         Throws an exception if the index is out of range.

   .. rust:fn:: return_(connection: &krpc::Connection, value: &Expression) -> krpc::Result<Expression>

      A return statement, which ends the enclosing function with a value.

      :param value: The value to return.
   

   .. rust:fn:: return_nothing(connection: &krpc::Connection) -> krpc::Result<Expression>

      A return statement, which ends the enclosing function with no value.

   

   .. rust:fn:: return_type(&self) -> krpc::Result<Type>

      The type of the value the expression evaluates to. Throws an exception if the
      value cannot be sent to a client.

      :Property: Read-only, cannot be set
   

      .. note::

         A function created with :rust:fn:`~krpc::krpc::Expression::lambda` evaluates to the value it returns. A
         lazily evaluated collection, such as from :rust:fn:`~krpc::krpc::Expression::select`, is sent once
         converted by :rust:fn:`~krpc::krpc::Expression::to_list` or :rust:fn:`~krpc::krpc::Expression::to_set`.

   .. rust:fn:: reverse(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The values of a collection in the opposite order.

      :param arg: The collection.
      :returns: The reversed collection.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: right_shift(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Bitwise right shift.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

      .. note::

         Only the low 5 bits of the count are used for a 32-bit value, and the low 6 bits
         for a 64-bit value.

   .. rust:fn:: select(connection: &krpc::Connection, arg: &Expression, func: &Expression) -> krpc::Result<Expression>

      The result of a function for each value of a collection.

      :param arg: The list or set.
      :param func: The function, taking an element of the collection.
      :returns: The collection of function results.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: select_many(connection: &krpc::Connection, arg: &Expression, func: &Expression) -> krpc::Result<Expression>

      The values of the collections a function returns for each value of a collection,
      flattened into one.

      :param arg: The list or set.
      :param func: The function, taking an element of the collection and returning a collection.
      :returns: The flattened collection of function results.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: set(connection: &krpc::Connection, collection: &Expression, index: &Expression, value: &Expression) -> krpc::Result<Expression>

      A statement setting an element of a list, or an entry of a dictionary.

      :param collection: The list or dictionary.
      :param index: The index of the element, counting from zero, or the key of the entry.
      :param value: The value to set.
   

      .. note::

         A key the dictionary does not hold is added. Throws an exception if the index
         is out of range for the list.

   .. rust:fn:: skip(connection: &krpc::Connection, arg: &Expression, count: &Expression) -> krpc::Result<Expression>

      A collection without its first count values.

      :param arg: The collection.
      :param count: The number of values to skip.
      :returns: The collection without its first count values.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: state_variable(connection: &krpc::Connection, name: &str, initial_value: &Expression) -> krpc::Result<Expression>

      A variable that keeps its value between evaluations of a function.

      :param name: The name of the variable.
      :param initial_value: The initial value of the variable.
      :returns: A state variable.
   

      .. note::

         The initial value is evaluated once, when the variable is created, and gives the
         variable its type. The value belongs to the variable, so every function that
         contains it shares it.

   .. rust:fn:: string_concat(connection: &krpc::Connection, args: &[Expression]) -> krpc::Result<Expression>

      The concatenation of strings.

      :param args: The strings to concatenate, in order.
      :returns: The concatenated string.
   

      .. note::

         Use :rust:fn:`~krpc::krpc::Expression::convert_to_string` to convert other values to strings.

   .. rust:fn:: string_contains(connection: &krpc::Connection, arg: &Expression, value: &Expression) -> krpc::Result<Expression>

      Whether one string occurs within another.

      :param arg: The string to search.
      :param value: The string to search for.
      :returns: Whether the value occurs in the string.
   

   .. rust:fn:: string_ends_with(connection: &krpc::Connection, arg: &Expression, value: &Expression) -> krpc::Result<Expression>

      Whether a string ends with another.

      :param arg: The string to test.
      :param value: The string to test for.
      :returns: Whether the string ends with the value.
   

   .. rust:fn:: string_get(connection: &krpc::Connection, arg: &Expression, index: &Expression) -> krpc::Result<Expression>

      The character at the given position in a string, as a string of length one.

      :param arg: The string.
      :param index: The position of the character, counting from zero.
      :returns: The character at the given position.
   

      .. note::

         Throws an exception if the index is out of range.

   .. rust:fn:: string_index_of(connection: &krpc::Connection, arg: &Expression, value: &Expression) -> krpc::Result<Expression>

      The position of the first occurrence of one string within another.

      :param arg: The string to search.
      :param value: The string to search for.
      :returns: The position of the value, counting from zero, or -1 if it does not occur.
   

   .. rust:fn:: string_join(connection: &krpc::Connection, separator: &Expression, values: &Expression) -> krpc::Result<Expression>

      Strings joined together, separated by another string.

      :param separator: The string to put between the values.
      :param values: The strings to join.
      :returns: The joined string.
   

   .. rust:fn:: string_length(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The number of characters in a string.

      :param arg: The string.
      :returns: The length of the string.
   

   .. rust:fn:: string_replace(connection: &krpc::Connection, arg: &Expression, old_value: &Expression, new_value: &Expression) -> krpc::Result<Expression>

      A string with every occurrence of one string replaced by another.

      :param arg: The string to search.
      :param old_value: The string to replace.
      :param new_value: The string to replace it with.
      :returns: The string with the replacements made.
   

      .. note::

         Throws an exception if the string to replace is empty.

   .. rust:fn:: string_split(connection: &krpc::Connection, arg: &Expression, separator: &Expression) -> krpc::Result<Expression>

      The parts of a string separated by another string.

      :param arg: The string to split.
      :param separator: The string that separates the parts.
      :returns: The parts of the string.
   

   .. rust:fn:: string_starts_with(connection: &krpc::Connection, arg: &Expression, value: &Expression) -> krpc::Result<Expression>

      Whether a string starts with another.

      :param arg: The string to test.
      :param value: The string to test for.
      :returns: Whether the string starts with the value.
   

   .. rust:fn:: string_substring(connection: &krpc::Connection, arg: &Expression, start: &Expression, length: &Expression) -> krpc::Result<Expression>

      Part of a string.

      :param arg: The string.
      :param start: The position to start at, counting from zero.
      :param length: The number of characters to take.
      :returns: The substring.
   

      .. note::

         Throws an exception if the start or the length is out of range.

   .. rust:fn:: string_to_lower(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      A string in lower case, independently of the game's language.

      :param arg: The string.
      :returns: The string in lower case.
   

   .. rust:fn:: string_to_upper(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      A string in upper case, independently of the game's language.

      :param arg: The string.
      :returns: The string in upper case.
   

   .. rust:fn:: string_trim(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      A string with white space removed from both ends.

      :param arg: The string.
      :returns: The trimmed string.
   

   .. rust:fn:: string_trim_end(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      A string with white space removed from its end.

      :param arg: The string.
      :returns: The trimmed string.
   

   .. rust:fn:: string_trim_start(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      A string with white space removed from its start.

      :param arg: The string.
      :returns: The trimmed string.
   

   .. rust:fn:: subtract(connection: &krpc::Connection, arg0: &Expression, arg1: &Expression) -> krpc::Result<Expression>

      Numerical subtraction.

      :param arg0: The first operand.
      :param arg1: The second operand.
   

   .. rust:fn:: sum(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      The sum of the values of a collection.

      :param arg: The list or set.
      :returns: The sum of the elements in the collection.
   

   .. rust:fn:: switch(connection: &krpc::Connection, value: &Expression, cases: &[Vec<Expression>], bodies: &[Expression]) -> krpc::Result<Expression>

      A switch statement, which evaluates from the first matching case on.

      :param value: The value to match.
      :param cases: The test values of each case.
      :param bodies: The statement of each case.
   

      .. note::

         Test values compare as for :rust:fn:`~krpc::krpc::Expression::equal`, and a case with none is the default.
         A :rust:fn:`~krpc::krpc::Expression::break_` in a body ends the switch.

   .. rust:fn:: take(connection: &krpc::Connection, arg: &Expression, count: &Expression) -> krpc::Result<Expression>

      The first count values of a collection.

      :param arg: The collection.
      :param count: The number of values to take.
      :returns: The first count values of the collection.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: throw(connection: &krpc::Connection, service: &str, name: &str, message: &Expression) -> krpc::Result<Expression>

      A throw statement, which raises the named exception.

      :param service: The name of the service the exception is defined in.
      :param name: The name of the exception.
      :param message: The message of the exception.
   

      .. note::

         The client receives the exception as an error from the function, or from the stream
         or event evaluating it. For example, the service ``KRPC`` and the name
         ``Error`` raise :rust:struct:`~krpc::krpc::Error`. Throws an exception if the service does not
         declare it.

   .. rust:fn:: throw_by_id(connection: &krpc::Connection, service_id: u32, exception_id: u32, message: &Expression) -> krpc::Result<Expression>

      A throw statement, which raises the exception with the given ids.

      :param service_id: The id of the service the exception is defined in.
      :param exception_id: The id of the exception.
      :param message: The message of the exception.
   

      .. note::

         Raises the exception as :rust:fn:`~krpc::krpc::Expression::throw` does. Throws an exception if the
         service does not declare it.

   .. rust:fn:: to_list(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      A collection as a list.

      :param arg: The collection.
      :returns: The collection as a list.
   

   .. rust:fn:: to_set(connection: &krpc::Connection, arg: &Expression) -> krpc::Result<Expression>

      A collection as a set.

      :param arg: The collection.
      :returns: The collection as a set.
   

      .. note::

         Throws an exception if a value is null.

   .. rust:fn:: try_catch(connection: &krpc::Connection, body: &Expression, service: &str, name: &str, message: Option<&Expression>, handler: &Expression) -> krpc::Result<Expression>

      A try-catch statement that handles the named exception.

      :param body: The statement to evaluate.
      :param service: The name of the service the exception is defined in.
      :param name: The name of the exception.
      :param message: A string variable assigned the exception's message, or null.
      :param handler: The statement evaluated when the exception is caught.
   

      .. note::

         Only an exception a service declares can be named, and :rust:fn:`~krpc::krpc::Expression::try_catch_all`
         handles any exception. Throws an exception if the service does not declare it.

   .. rust:fn:: try_catch_all(connection: &krpc::Connection, body: &Expression, message: Option<&Expression>, handler: &Expression) -> krpc::Result<Expression>

      A try-catch statement that handles any exception.

      :param body: The statement to evaluate.
      :param message: A string variable assigned the exception's message, or null.
      :param handler: The statement evaluated when an exception is caught.
   

   .. rust:fn:: try_catch_by_id(connection: &krpc::Connection, body: &Expression, service_id: u32, exception_id: u32, message: Option<&Expression>, handler: &Expression) -> krpc::Result<Expression>

      A try-catch statement that handles the exception with the given ids.

      :param body: The statement to evaluate.
      :param service_id: The id of the service the exception is defined in.
      :param exception_id: The id of the exception.
      :param message: A string variable assigned the exception's message, or null.
      :param handler: The statement evaluated when the exception is caught.
   

      .. note::

         Handles the exception as :rust:fn:`~krpc::krpc::Expression::try_catch` does. Throws an exception if the
         service does not declare it.

   .. rust:fn:: try_finally(connection: &krpc::Connection, body: &Expression, finalizer: &Expression) -> krpc::Result<Expression>

      A try-finally statement.

      :param body: The statement to evaluate.
      :param finalizer: The statement evaluated after the body.
   

      .. note::

         The finalizer is evaluated after the body, whether or not the body raises an
         exception. A break, continue or return cannot leave the finalizer.

   .. rust:fn:: union(connection: &krpc::Connection, arg1: &Expression, arg2: &Expression) -> krpc::Result<Expression>

      The values in either of two collections, with duplicates removed.

      :param arg1: The first collection.
      :param arg2: The second collection.
      :returns: The union of the two collections.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: variable(connection: &krpc::Connection, name: &str, type_: &Type) -> krpc::Result<Expression>

      A local variable, declared by :rust:fn:`~krpc::krpc::Expression::block_with_variables`.

      :param name: The name of the variable.
      :param type_: The type of the variable.
      :returns: A local variable.
   

   .. rust:fn:: wait_ticks(connection: &krpc::Connection, ticks: &Expression) -> krpc::Result<Expression>

      A statement that waits for the given number of ticks.

      :param ticks: The number of ticks, an integer.
   

      .. note::

         A paused update does not count. Throws an exception if the number of ticks is
         negative.

   .. rust:fn:: wait_until(connection: &krpc::Connection, condition: &Expression, timeout_ticks: &Expression) -> krpc::Result<Expression>

      A statement that waits until a condition holds.

      :param condition: The boolean condition, evaluated at once and then in each update. It cannot itself wait.
      :param timeout_ticks: The number of ticks to wait before failing, an integer, or 0 for no timeout.
   

      .. note::

         The timeout is evaluated once, when the wait starts. Throws an exception if the
         condition has not held within the timeout.

   .. rust:fn:: where_(connection: &krpc::Connection, arg: &Expression, func: &Expression) -> krpc::Result<Expression>

      The values of a collection for which a predicate function returns true.

      :param arg: The list or set.
      :param func: The predicate function, taking an element of the collection.
      :returns: The filtered collection.
   

      .. note::

         The result is lazily evaluated. :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.

   .. rust:fn:: while_(connection: &krpc::Connection, condition: &Expression, body: &Expression) -> krpc::Result<Expression>

      A while loop, which evaluates the body while the condition is true.

      :param condition: The boolean condition.
      :param body: The statement evaluated on each iteration.
   

      .. note::

         A :rust:fn:`~krpc::krpc::Expression::break_` or :rust:fn:`~krpc::krpc::Expression::continue_` in the body applies to this loop.

   .. rust:fn:: zip(connection: &krpc::Connection, arg1: &Expression, arg2: &Expression, func: &Expression) -> krpc::Result<Expression>

      The results of a function applied to the values of two collections in pairs.

      :param arg1: The first collection.
      :param arg2: The second collection.
      :param func: A function combining a value from each collection.
      :returns: The combined collection.
   

      .. note::

         The result is as long as the shorter of the two collections. It is lazily
         evaluated, and :rust:fn:`~krpc::krpc::Expression::to_list` makes it concrete.



.. rust:struct:: Type

   The type of a value a procedure takes or returns.

   .. rust:fn:: bool(connection: &krpc::Connection) -> krpc::Result<Type>

      A boolean type.

   

   .. rust:fn:: bytes(connection: &krpc::Connection) -> krpc::Result<Type>

      A byte sequence type.

   

   .. rust:fn:: class_type(connection: &krpc::Connection, service: &str, name: &str) -> krpc::Result<Type>

      The type of a class defined by a service.

      :param service: The name of the service the class is defined in.
      :param name: The name of the class.
   

   .. rust:fn:: class_type_by_id(connection: &krpc::Connection, service_id: u32, class_id: u32) -> krpc::Result<Type>

      The type of a class defined by a service, named by ids.

      :param service_id: The id of the service the class is defined in.
      :param class_id: The id of the class.
   

   .. rust:fn:: code(&self) -> krpc::Result<TypeCode>

      The kind of the type.

      :Property: Read-only, cannot be set
   

   .. rust:fn:: dictionary_type(connection: &krpc::Connection, key_type: &Type, value_type: &Type) -> krpc::Result<Type>

      A dictionary type. Throws an exception if the key type is nullable or not a valid
      key type.

      :param key_type: The type of the keys of the dictionary.
      :param value_type: The type of the values of the dictionary.
   

   .. rust:fn:: double(connection: &krpc::Connection) -> krpc::Result<Type>

      A double precision floating point number type.

   

   .. rust:fn:: enumeration_type(connection: &krpc::Connection, service: &str, name: &str) -> krpc::Result<Type>

      The type of an enumeration defined by a service.

      :param service: The name of the service the enumeration is defined in.
      :param name: The name of the enumeration.
   

   .. rust:fn:: enumeration_type_by_id(connection: &krpc::Connection, service_id: u32, enumeration_id: u32) -> krpc::Result<Type>

      The type of an enumeration defined by a service, named by ids.

      :param service_id: The id of the service the enumeration is defined in.
      :param enumeration_id: The id of the enumeration.
   

   .. rust:fn:: float(connection: &krpc::Connection) -> krpc::Result<Type>

      A single precision floating point number type.

   

   .. rust:fn:: int(connection: &krpc::Connection) -> krpc::Result<Type>

      A signed 32-bit integer type.

   

   .. rust:fn:: list_type(connection: &krpc::Connection, value_type: &Type) -> krpc::Result<Type>

      A list type.

      :param value_type: The type of the elements of the list.
   

   .. rust:fn:: long(connection: &krpc::Connection) -> krpc::Result<Type>

      A signed 64-bit integer type.

   

   .. rust:fn:: name(&self) -> krpc::Result<String>

      The name of a class, enumeration or structure type, or an empty string.

      :Property: Read-only, cannot be set
   

   .. rust:fn:: nullable(&self) -> krpc::Result<bool>

      Whether a value of the type may be null.

      :Property: Read-only, cannot be set
   

      .. note::

         Any type can be nullable. A string or class value of a type that is not nullable
         is never null.

   .. rust:fn:: nullable_type(connection: &krpc::Connection, value_type: &Type) -> krpc::Result<Type>

      A nullable type, holding a value of the given type or null.

      :param value_type: The type of the value.
   

   .. rust:fn:: service(&self) -> krpc::Result<String>

      The service a class, enumeration or structure type is defined in, or an empty string.

      :Property: Read-only, cannot be set
   

   .. rust:fn:: set_type(connection: &krpc::Connection, value_type: &Type) -> krpc::Result<Type>

      A set type. Throws an exception if the element type is nullable.

      :param value_type: The type of the elements of the set.
   

   .. rust:fn:: string(connection: &krpc::Connection) -> krpc::Result<Type>

      A string type.

   

   .. rust:fn:: struct_type(connection: &krpc::Connection, service: &str, name: &str) -> krpc::Result<Type>

      The type of a structure defined by a service.

      :param service: The name of the service the structure is defined in.
      :param name: The name of the structure.
   

   .. rust:fn:: struct_type_by_id(connection: &krpc::Connection, service_id: u32, struct_id: u32) -> krpc::Result<Type>

      The type of a structure defined by a service, named by ids.

      :param service_id: The id of the service the structure is defined in.
      :param struct_id: The id of the structure.
   

   .. rust:fn:: tuple_type(connection: &krpc::Connection, value_types: &[Type]) -> krpc::Result<Type>

      A tuple type. Throws an exception if there are no element types or more than seven.

      :param value_types: The types of the elements of the tuple.
   

   .. rust:fn:: types(&self) -> krpc::Result<Vec<Type>>

      The types of the elements of a tuple, list, set or dictionary type.

      :Property: Read-only, cannot be set
   

      .. note::

         The value types of a tuple, the value type of a list or set, or the key and value
         types of a dictionary. An empty list for any other type.

   .. rust:fn:: uint(connection: &krpc::Connection) -> krpc::Result<Type>

      An unsigned 32-bit integer type.

   

   .. rust:fn:: ulong(connection: &krpc::Connection) -> krpc::Result<Type>

      An unsigned 64-bit integer type.

   



.. rust:enum:: GameScene

   The game scene. See :rust:fn:`~krpc::krpc::Krpc::game_scene`.


   .. rust:variant:: Administration

      The administration facility. This is a pseudo-scene, shown when the
      administration facility is open within the space center scene.


   .. rust:variant:: AstronautComplex

      The astronaut complex. This is a pseudo-scene, shown when the
      astronaut complex facility is open within the space center scene.


   .. rust:variant:: EditorSph

      The Space Plane Hangar.


   .. rust:variant:: EditorVab

      The Vehicle Assembly Building.


   .. rust:variant:: Flight

      The game scene showing a vessel in flight (or on the launchpad/runway).


   .. rust:variant:: MissionBuilder

      The mission builder.


   .. rust:variant:: MissionControl

      Mission control. This is a pseudo-scene, shown when the
      mission control facility is open within the space center scene.


   .. rust:variant:: ResearchAndDevelopment

      Research and development. This is a pseudo-scene, shown when the
      research and development facility is open within the space center scene.


   .. rust:variant:: SpaceCenter

      The game scene showing the Kerbal Space Center buildings.


   .. rust:variant:: TrackingStation

      The tracking station.



.. rust:enum:: TypeCode

   The kind of a type, with the values of the communication protocol's type codes.


   .. rust:variant:: Bool

      A boolean.


   .. rust:variant:: Bytes

      A sequence of bytes.


   .. rust:variant:: Class

      A class defined by a service.


   .. rust:variant:: Dictionary

      A dictionary, with the types of its keys and values in :rust:fn:`~krpc::krpc::Type::types`.


   .. rust:variant:: Double

      A double precision floating point number.


   .. rust:variant:: Enumeration

      An enumeration defined by a service.


   .. rust:variant:: Event

      An event.


   .. rust:variant:: Float

      A single precision floating point number.


   .. rust:variant:: List

      A list, with the type of its values in :rust:fn:`~krpc::krpc::Type::types`.


   .. rust:variant:: ProcedureCall

      A call of a procedure.


   .. rust:variant:: Sint32

      A signed 32-bit integer.


   .. rust:variant:: Sint64

      A signed 64-bit integer.


   .. rust:variant:: Set

      A set, with the type of its values in :rust:fn:`~krpc::krpc::Type::types`.


   .. rust:variant:: String

      A string.


   .. rust:variant:: Struct

      A structure defined by a service.


   .. rust:variant:: Tuple

      A tuple, with the types of its values in :rust:fn:`~krpc::krpc::Type::types`.


   .. rust:variant:: Uint32

      An unsigned 32-bit integer.


   .. rust:variant:: Uint64

      An unsigned 64-bit integer.



.. rust:struct:: AccessorInfo

   The getter or setter of a property.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: procedure: String

      The name of the procedure, which a call gives, such as ``Vessel_get_Name``.

   .. rust:field:: id: u32

      The id of the procedure in its service.

   .. rust:field:: game_scenes: Vec<GameScene>

      The game scenes the accessor is available in, or an empty list for every scene.

   .. rust:field:: deprecated: bool

      Whether the accessor is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the accessor is deprecated, or an empty string.

   .. rust:field:: multi_tick: bool

      Whether a call of the accessor can run over several game ticks.

   .. rust:field:: required_mods: Vec<ModRequirementInfo>

      The mods the accessor requires.

   .. rust:field:: not_streamable: bool

      Whether a stream cannot call the accessor.


.. rust:struct:: ClassInfo

   A class of a service.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the class.

   .. rust:field:: id: u32

      The id of the class in its service.

   .. rust:field:: base: Option<TypeInfo>

      The base class, or ``None`` for a class with no base.

   .. rust:field:: methods: Vec<ProcedureInfo>

      The methods, inherited ones included.

   .. rust:field:: static_methods: Vec<ProcedureInfo>

      The static methods.

   .. rust:field:: properties: Vec<PropertyInfo>

      The properties, inherited ones included.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the class is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the class is deprecated, or an empty string.


.. rust:struct:: ClientInfo

   A client connected to the server.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::clients`.


   .. rust:field:: id: Vec<u8>

      The identifier of the client.

   .. rust:field:: name: String

      The name of the client, or an empty string if it has no name.

   .. rust:field:: address: String

      The address of the client.


.. rust:struct:: EnumerationInfo

   An enumeration of a service.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the enumeration.

   .. rust:field:: id: u32

      The id of the enumeration in its service.

   .. rust:field:: values: Vec<EnumerationValueInfo>

      The values, in the order they are declared.

   .. rust:field:: flags: bool

      Whether the values are flags, which combine.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the enumeration is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the enumeration is deprecated, or an empty string.


.. rust:struct:: EnumerationValueInfo

   A value of an enumeration.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the value.

   .. rust:field:: value: i32

      The number of the value.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the value is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the value is deprecated, or an empty string.


.. rust:struct:: ExceptionInfo

   An exception of a service.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the exception.

   .. rust:field:: id: u32

      The id of the exception in its service.

   .. rust:field:: mapped_type: String

      The name of the .NET exception the server sends as this one, or an empty string.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the exception is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the exception is deprecated, or an empty string.


.. rust:struct:: ModRequirementInfo

   A requirement of a procedure, for one of the named mods to be installed.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: mods: Vec<String>

      The names of the mods, one of which must be installed.


.. rust:struct:: ParameterInfo

   A parameter of a procedure.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the parameter.

   .. rust:field:: type_: TypeInfo

      The type of the parameter.

   .. rust:field:: has_default_value: bool

      Whether the parameter has a default value.

   .. rust:field:: default_value: Vec<u8>

      The default value, encoded as an argument of the parameter's type.

   .. rust:field:: default_value_is_null: bool

      Whether the default value is null.


.. rust:struct:: ProcedureInfo

   A procedure of a service, or a method or static method of a class.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the member.

   .. rust:field:: procedure: String

      The name of the procedure, which a call gives, such as ``Vessel_GetPosition``.

   .. rust:field:: id: u32

      The id of the procedure in its service.

   .. rust:field:: parameters: Vec<ParameterInfo>

      The parameters, without the instance of a method.

   .. rust:field:: return_type: Option<TypeInfo>

      The type of the return value, or ``None`` for none.

   .. rust:field:: game_scenes: Vec<GameScene>

      The game scenes the procedure is available in, or an empty list for every scene.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the procedure is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the procedure is deprecated, or an empty string.

   .. rust:field:: internal: bool

      Whether the procedure is for client libraries only.

   .. rust:field:: multi_tick: bool

      Whether a call of the procedure can run over several game ticks.

   .. rust:field:: required_mods: Vec<ModRequirementInfo>

      The mods the procedure requires.

   .. rust:field:: not_streamable: bool

      Whether a stream cannot call the procedure.


.. rust:struct:: PropertyInfo

   A property of a service or a class.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the property.

   .. rust:field:: type_: TypeInfo

      The type of the property.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: getter: Option<AccessorInfo>

      The getter, or ``None`` for a property that cannot be read.

   .. rust:field:: setter: Option<AccessorInfo>

      The setter, or ``None`` for a property that cannot be set.


.. rust:struct:: ServerSettings

   The settings that control how the server executes calls.

   .. note::

      See :rust:field:`~krpc::krpc::ServerStatus::settings`.


   .. rust:field:: adaptive_rate_control: bool

      Whether the server adapts its time per frame to hold the frame rate at
      :rust:field:`~krpc::krpc::ServerSettings::target_frame_rate`.

   .. rust:field:: target_frame_rate: u32

      The lowest frame rate the server's work pushes the game to, in frames per second.

   .. rust:field:: max_time_per_frame: u32

      The server's budget per frame, or its ceiling with adaptive rate control, in microseconds.

   .. rust:field:: max_call_wait: u32

      The longest the server waits for a client's next call, in microseconds.

   .. rust:field:: tick_hold_timeout: u32

      The longest time a client may hold the game on one physics tick, in microseconds.


.. rust:struct:: ServerStatistics

   The performance statistics of the server.

   .. note::

      See :rust:field:`~krpc::krpc::ServerStatus::statistics`.


   .. rust:field:: bytes_read: u64

      The number of bytes received from clients.

   .. rust:field:: bytes_written: u64

      The number of bytes sent to clients.

   .. rust:field:: bytes_read_rate: f32

      The rate bytes are received from clients, in bytes per second.

   .. rust:field:: bytes_written_rate: f32

      The rate bytes are sent to clients, in bytes per second.

   .. rust:field:: rpcs_executed: u64

      The number of calls executed.

   .. rust:field:: rpc_rate: f32

      The number of calls executed per second.

   .. rust:field:: frame_rate: f32

      The game's frame rate, in frames per second.

   .. rust:field:: time_per_frame: f32

      The server's time per frame, in seconds: executing calls, waiting for them and
      updating streams.

   .. rust:field:: exec_time_per_frame: f32

      The time spent executing calls per frame, in seconds.

   .. rust:field:: wait_time_per_frame: f32

      The time spent waiting for calls per frame, in seconds.

   .. rust:field:: stream_time_per_frame: f32

      The time spent updating streams per frame, in seconds.

   .. rust:field:: budget_per_frame: f32

      The time the server may spend per frame, in seconds.

   .. rust:field:: median_turnaround: f32

      The median time between a response and the client's next call, over the
      clients' recent calls, in seconds.

   .. rust:field:: deferred_calls: u32

      The number of calls left for the next update, because the update ran out of time
      or the call takes several ticks.

   .. rust:field:: streams: u32

      The number of open streams, events included.

   .. rust:field:: stream_evaluations: u64

      The number of stream evaluations, one per stream per update.

   .. rust:field:: stream_evaluation_rate: f32

      The number of stream evaluations per second.

   .. rust:field:: stream_updates_sent: u64

      The number of stream updates sent to clients.


.. rust:struct:: ServerStatus

   The status of the server.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::get_status`.


   .. rust:field:: version: String

      The version of the server, or ``unknown``.

   .. rust:field:: protocol_version: u32

      The protocol version of the connection.

   .. rust:field:: settings: ServerSettings

      The settings of the server.

   .. rust:field:: statistics: ServerStatistics

      The performance statistics of the server.


.. rust:struct:: ServiceInfo

   A service, with its procedures, properties, classes, enumerations, structures and
   exceptions.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the service.

   .. rust:field:: id: u32

      The id of the service.

   .. rust:field:: procedures: Vec<ProcedureInfo>

      The procedures of the service, internal ones included.

   .. rust:field:: properties: Vec<PropertyInfo>

      The properties of the service.

   .. rust:field:: classes: Vec<ClassInfo>

      The classes.

   .. rust:field:: enumerations: Vec<EnumerationInfo>

      The enumerations.

   .. rust:field:: structs: Vec<StructInfo>

      The structures.

   .. rust:field:: exceptions: Vec<ExceptionInfo>

      The exceptions.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the service is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the service is deprecated, or an empty string.


.. rust:struct:: StructFieldInfo

   A field of a structure.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the field.

   .. rust:field:: type_: TypeInfo

      The type of the field.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the field is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the field is deprecated, or an empty string.


.. rust:struct:: StructInfo

   A structure of a service.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: name: String

      The name of the structure.

   .. rust:field:: id: u32

      The id of the structure in its service.

   .. rust:field:: fields: Vec<StructFieldInfo>

      The fields, in the order they are declared and sent in.

   .. rust:field:: documentation: String

      The documentation, as XML.

   .. rust:field:: deprecated: bool

      Whether the structure is deprecated.

   .. rust:field:: deprecated_reason: String

      The reason the structure is deprecated, or an empty string.


.. rust:struct:: TypeInfo

   A type in a service definition.

   .. note::

      See :rust:fn:`~krpc::krpc::Krpc::services`.


   .. rust:field:: kind: TypeCode

      The kind of the type.

   .. rust:field:: service: String

      The service of a class, enumeration or structure, or an empty string.

   .. rust:field:: name: String

      The name of a class, enumeration or structure, or an empty string.

   .. rust:field:: service_id: u32

      The id of the service of a class, enumeration or structure, or 0.

   .. rust:field:: id: u32

      The id of a class, enumeration or structure in its service, or 0.

   .. rust:field:: nullable: bool

      Whether a value of the type may be null.

   .. rust:field:: types: Vec<TypeInfo>

      The value types of a tuple, list, set or dictionary.


.. rust:struct:: ArgumentError

   A method was invoked where at least one of the passed arguments does not
   meet the parameter specification of the method.

   Returned in a ``krpc::Error``, which ``error.is::<ArgumentError>()`` matches and ``error.downcast::<ArgumentError>()`` converts.



.. rust:struct:: ArgumentNullError

   A null reference was passed to a method that does not accept it as a valid argument.

   Returned in a ``krpc::Error``, which ``error.is::<ArgumentNullError>()`` matches and ``error.downcast::<ArgumentNullError>()`` converts.



.. rust:struct:: ArgumentOutOfRangeError

   The value of an argument is outside the allowable range of values as defined by the invoked method.

   Returned in a ``krpc::Error``, which ``error.is::<ArgumentOutOfRangeError>()`` matches and ``error.downcast::<ArgumentOutOfRangeError>()`` converts.



.. rust:struct:: DivideByZeroError

   An integer was divided by zero.

   Returned in a ``krpc::Error``, which ``error.is::<DivideByZeroError>()`` matches and ``error.downcast::<DivideByZeroError>()`` converts.



.. rust:struct:: Error

   A general error, described by its message.

   Returned in a ``krpc::Error``, which ``error.is::<Error>()`` matches and ``error.downcast::<Error>()`` converts.



.. rust:struct:: IndexOutOfRangeError

   An index was outside the bounds of a collection, string or array.

   Returned in a ``krpc::Error``, which ``error.is::<IndexOutOfRangeError>()`` matches and ``error.downcast::<IndexOutOfRangeError>()`` converts.



.. rust:struct:: InvalidOperationError

   A method call was made to a method that is invalid
   given the current state of the object.

   Returned in a ``krpc::Error``, which ``error.is::<InvalidOperationError>()`` matches and ``error.downcast::<InvalidOperationError>()`` converts.



.. rust:struct:: KeyNotFoundError

   A key was not found in a dictionary.

   Returned in a ``krpc::Error``, which ``error.is::<KeyNotFoundError>()`` matches and ``error.downcast::<KeyNotFoundError>()`` converts.



.. rust:struct:: NotSupportedError

   A method was invoked that is not supported.

   Returned in a ``krpc::Error``, which ``error.is::<NotSupportedError>()`` matches and ``error.downcast::<NotSupportedError>()`` converts.



.. rust:struct:: NullReferenceError

   A value was null where its type does not allow one.

   Returned in a ``krpc::Error``, which ``error.is::<NullReferenceError>()`` matches and ``error.downcast::<NullReferenceError>()`` converts.



.. rust:struct:: ObjectDestroyedError

   The game object that a service object refers to no longer exists,
   so the object cannot be used. For example, the part it represents
   was destroyed, or the vessel it belongs to was recovered.

   Returned in a ``krpc::Error``, which ``error.is::<ObjectDestroyedError>()`` matches and ``error.downcast::<ObjectDestroyedError>()`` converts.

   .. note::

      See :rust:struct:`~krpc::krpc::ObjectNotLoadedError` for a game object that exists but is not
      loaded.

.. rust:struct:: ObjectNotLoadedError

   The game object that a service object refers to exists, but is not loaded.
   For example, the game is loading, or the vessel carrying the part is unloaded.

   Returned in a ``krpc::Error``, which ``error.is::<ObjectNotLoadedError>()`` matches and ``error.downcast::<ObjectNotLoadedError>()`` converts.

   .. note::

      See :rust:struct:`~krpc::krpc::ObjectDestroyedError` for a game object that no longer exists.

.. rust:struct:: OverflowError

   An arithmetic or conversion operation overflowed.

   Returned in a ``krpc::Error``, which ``error.is::<OverflowError>()`` matches and ``error.downcast::<OverflowError>()`` converts.



.. describe:: StreamRemovedException

   A stream was removed by the server, e.g. an event that has finished.

   The client returns ``Error::Stream`` for this exception, and has no type for it.



.. rust:struct:: TimeoutError

   An operation did not complete in the time allotted to it.

   Returned in a ``krpc::Error``, which ``error.is::<TimeoutError>()`` matches and ``error.downcast::<TimeoutError>()`` converts.



.. rust:struct:: UnsupportedSceneError

   The procedure is not available in the current game scene.

   Returned in a ``krpc::Error``, which ``error.is::<UnsupportedSceneError>()`` matches and ``error.downcast::<UnsupportedSceneError>()`` converts.
