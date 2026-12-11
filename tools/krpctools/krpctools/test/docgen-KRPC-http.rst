.. default-domain:: http
.. highlight:: json




.. _http-KRPC:

Main kRPC service, used by clients to interact with basic server functionality.


.. http:get:: /krpc/clients

   The clients that are currently connected to the server.


   :resjson list<KRPC.ClientInfo> value:




.. http:get:: /krpc/game-scene

   The current game scene. Setting this switches the game to the given
   scene, or opens/closes the corresponding facility for the pseudo-scenes.
   Scene changes happen asynchronously: setting this property returns
   immediately, and clients should poll it until it reports the requested
   scene. Setting it to ``"flight"`` resumes the save's
   active vessel, and fails if there is none. Moving between
   ``"editor_vab"`` and ``"editor_sph"``
   keeps the vessel that is being constructed, as the game's own switch
   editor button does. Leaving flight saves the game first, unless the game
   cannot be saved, e.g. while under acceleration.


   :resjson KRPC.GameScene value:

.. http:put:: /krpc/game-scene

   The current game scene. Setting this switches the game to the given
   scene, or opens/closes the corresponding facility for the pseudo-scenes.
   Scene changes happen asynchronously: setting this property returns
   immediately, and clients should poll it until it reports the requested
   scene. Setting it to ``"flight"`` resumes the save's
   active vessel, and fails if there is none. Moving between
   ``"editor_vab"`` and ``"editor_sph"``
   keeps the vessel that is being constructed, as the game's own switch
   editor button does. Leaving flight saves the game first, unless the game
   cannot be saved, e.g. while under acceleration.


   :reqjson KRPC.GameScene value: The new value.




.. http:get:: /krpc/game-state-loads

   The number of game states that have finished loading.

   .. note::

      Increases once a game load, quickload, revert or scene change has finished.


   :resjson uint32 value:




.. http:post:: /krpc/get-client-id

   Returns the identifier for the current client.


   :resjson bytes value:





.. http:post:: /krpc/get-client-name

   Returns the name of the current client.
   This is an empty string if the client has no name.


   :resjson string value:





.. http:post:: /krpc/get-status

   Returns the status of the server, with its version, settings and performance statistics.


   :resjson KRPC.ServerStatus value:





.. http:post:: /krpc/hold-tick

   Hold the game on its current physics tick until :http:post:`/krpc/release-tick` is called
   or the hold times out. Every call made in between is executed before the game
   advances, so a read, compute and write all happen in the state of one tick.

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


   :Multi-Tick: May take more than one game update to complete.





.. http:post:: /krpc/next-tick

   Let the game move on from the tick being held and hold the one after it, so that a
   program acts on consecutive physics ticks. Holds the soonest tick it can if no tick
   is currently being held.

   .. note::

      A release and a hold made as two separate calls let the game advance between them.
      This takes the next tick without that gap. Call it at the top of a loop that has to
      act on every tick, work, and come back to it.

      The game advances one tick per call, so it runs at the rate of the loop for as long
      as the loop runs. End the loop with :http:post:`/krpc/release-tick`.

      Every limit of :http:post:`/krpc/hold-tick` applies, the timeout included. A hold lost to
      the timeout is not reported, and the next call takes whatever tick it lands on.


   :Multi-Tick: May take more than one game update to complete.





.. http:get:: /krpc/paused

   Whether the game is paused.


   :resjson bool value:

.. http:put:: /krpc/paused

   Whether the game is paused.


   :reqjson bool value: The new value.




.. http:post:: /krpc/release-tick

   Let the game move on from the tick that :http:post:`/krpc/hold-tick` held it on. Does
   nothing when no tick is held, which is the case once a hold has timed out.







.. http:get:: /krpc/services

   The services the server provides, with their procedures, properties, classes,
   enumerations, structures and exceptions, sorted by name.


   :resjson list<KRPC.ServiceInfo> value:









.. _http-KRPC.GameScene:

.. rubric:: GameScene

The game scene. See :http:get:`/krpc/game-scene`.

Passed and returned as the name of one of its values:


``"administration"``
   The administration facility. This is a pseudo-scene, shown when the
   administration facility is open within the space center scene.


``"astronaut_complex"``
   The astronaut complex. This is a pseudo-scene, shown when the
   astronaut complex facility is open within the space center scene.


``"editor_sph"``
   The Space Plane Hangar.


``"editor_vab"``
   The Vehicle Assembly Building.


``"flight"``
   The game scene showing a vessel in flight (or on the launchpad/runway).


``"mission_builder"``
   The mission builder.


``"mission_control"``
   Mission control. This is a pseudo-scene, shown when the
   mission control facility is open within the space center scene.


``"research_and_development"``
   Research and development. This is a pseudo-scene, shown when the
   research and development facility is open within the space center scene.


``"space_center"``
   The game scene showing the Kerbal Space Center buildings.


``"tracking_station"``
   The tracking station.



.. _http-KRPC.TypeCode:

.. rubric:: TypeCode

The kind of a type, with the values of the communication protocol's type codes.

Passed and returned as the name of one of its values:


``"bool"``
   A boolean.


``"bytes"``
   A sequence of bytes.


``"class"``
   A class defined by a service.


``"dictionary"``
   A dictionary, with the types of its keys and values in ``Type.Types``.


``"double"``
   A double precision floating point number.


``"enumeration"``
   An enumeration defined by a service.


``"event"``
   An event.


``"float"``
   A single precision floating point number.


``"list"``
   A list, with the type of its values in ``Type.Types``.


``"procedure_call"``
   A call of a procedure.


``"sint32"``
   A signed 32-bit integer.


``"sint64"``
   A signed 64-bit integer.


``"set"``
   A set, with the type of its values in ``Type.Types``.


``"string"``
   A string.


``"struct"``
   A structure defined by a service.


``"tuple"``
   A tuple, with the types of its values in ``Type.Types``.


``"uint32"``
   An unsigned 32-bit integer.


``"uint64"``
   An unsigned 64-bit integer.



.. _http-KRPC.AccessorInfo:

.. rubric:: AccessorInfo

The getter or setter of a property.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``procedure`` (``string``)
   The name of the procedure, which a call gives, such as ``Vessel_get_Name``.


``id`` (``uint32``)
   The id of the procedure in its service.


``game_scenes`` (``list<KRPC.GameScene>``)
   The game scenes the accessor is available in, or an empty list for every scene.


``deprecated`` (``bool``)
   Whether the accessor is deprecated.


``deprecated_reason`` (``string``)
   The reason the accessor is deprecated, or an empty string.


``multi_tick`` (``bool``)
   Whether a call of the accessor can run over several game ticks.


``required_mods`` (``list<KRPC.ModRequirementInfo>``)
   The mods the accessor requires.


``not_streamable`` (``bool``)
   Whether a stream cannot call the accessor.



.. _http-KRPC.ClassInfo:

.. rubric:: ClassInfo

A class of a service.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the class.


``id`` (``uint32``)
   The id of the class in its service.


``base`` (``KRPC.TypeInfo?``)
   The base class, or ``null`` for a class with no base.


``methods`` (``list<KRPC.ProcedureInfo>``)
   The methods, inherited ones included.


``static_methods`` (``list<KRPC.ProcedureInfo>``)
   The static methods.


``properties`` (``list<KRPC.PropertyInfo>``)
   The properties, inherited ones included.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the class is deprecated.


``deprecated_reason`` (``string``)
   The reason the class is deprecated, or an empty string.



.. _http-KRPC.ClientInfo:

.. rubric:: ClientInfo

A client connected to the server.

.. note::

   See :http:get:`/krpc/clients`.


Passed and returned as an object with these fields:


``id`` (``bytes``)
   The identifier of the client.


``name`` (``string``)
   The name of the client, or an empty string if it has no name.


``address`` (``string``)
   The address of the client.



.. _http-KRPC.EnumerationInfo:

.. rubric:: EnumerationInfo

An enumeration of a service.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the enumeration.


``id`` (``uint32``)
   The id of the enumeration in its service.


``values`` (``list<KRPC.EnumerationValueInfo>``)
   The values, in the order they are declared.


``flags`` (``bool``)
   Whether the values are flags, which combine.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the enumeration is deprecated.


``deprecated_reason`` (``string``)
   The reason the enumeration is deprecated, or an empty string.



.. _http-KRPC.EnumerationValueInfo:

.. rubric:: EnumerationValueInfo

A value of an enumeration.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the value.


``value`` (``int32``)
   The number of the value.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the value is deprecated.


``deprecated_reason`` (``string``)
   The reason the value is deprecated, or an empty string.



.. _http-KRPC.ExceptionInfo:

.. rubric:: ExceptionInfo

An exception of a service.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the exception.


``id`` (``uint32``)
   The id of the exception in its service.


``mapped_type`` (``string``)
   The name of the .NET exception the server sends as this one, or an empty string.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the exception is deprecated.


``deprecated_reason`` (``string``)
   The reason the exception is deprecated, or an empty string.



.. _http-KRPC.ModRequirementInfo:

.. rubric:: ModRequirementInfo

A requirement of a procedure, for one of the named mods to be installed.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``mods`` (``list<string>``)
   The names of the mods, one of which must be installed.



.. _http-KRPC.ParameterInfo:

.. rubric:: ParameterInfo

A parameter of a procedure.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the parameter.


``type`` (``KRPC.TypeInfo``)
   The type of the parameter.


``has_default_value`` (``bool``)
   Whether the parameter has a default value.


``default_value`` (``bytes``)
   The default value, encoded as an argument of the parameter's type.


``default_value_is_null`` (``bool``)
   Whether the default value is null.



.. _http-KRPC.ProcedureInfo:

.. rubric:: ProcedureInfo

A procedure of a service, or a method or static method of a class.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the member.


``procedure`` (``string``)
   The name of the procedure, which a call gives, such as ``Vessel_GetPosition``.


``id`` (``uint32``)
   The id of the procedure in its service.


``parameters`` (``list<KRPC.ParameterInfo>``)
   The parameters, without the instance of a method.


``return_type`` (``KRPC.TypeInfo?``)
   The type of the return value, or ``null`` for none.


``game_scenes`` (``list<KRPC.GameScene>``)
   The game scenes the procedure is available in, or an empty list for every scene.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the procedure is deprecated.


``deprecated_reason`` (``string``)
   The reason the procedure is deprecated, or an empty string.


``internal`` (``bool``)
   Whether the procedure is for client libraries only.


``multi_tick`` (``bool``)
   Whether a call of the procedure can run over several game ticks.


``required_mods`` (``list<KRPC.ModRequirementInfo>``)
   The mods the procedure requires.


``not_streamable`` (``bool``)
   Whether a stream cannot call the procedure.



.. _http-KRPC.PropertyInfo:

.. rubric:: PropertyInfo

A property of a service or a class.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the property.


``type`` (``KRPC.TypeInfo``)
   The type of the property.


``documentation`` (``string``)
   The documentation, as XML.


``getter`` (``KRPC.AccessorInfo?``)
   The getter, or ``null`` for a property that cannot be read.


``setter`` (``KRPC.AccessorInfo?``)
   The setter, or ``null`` for a property that cannot be set.



.. _http-KRPC.ServerSettings:

.. rubric:: ServerSettings

The settings that control how the server executes calls.

.. note::

   See ``settings``.


Passed and returned as an object with these fields:


``adaptive_rate_control`` (``bool``)
   Whether the server adapts its time per frame to hold the frame rate at
   ``target_frame_rate``.


``target_frame_rate`` (``uint32``)
   The lowest frame rate the server's work pushes the game to, in frames per second.


``max_time_per_frame`` (``uint32``)
   The server's budget per frame, or its ceiling with adaptive rate control, in microseconds.


``max_call_wait`` (``uint32``)
   The longest the server waits for a client's next call, in microseconds.


``tick_hold_timeout`` (``uint32``)
   The longest time a client may hold the game on one physics tick, in microseconds.



.. _http-KRPC.ServerStatistics:

.. rubric:: ServerStatistics

The performance statistics of the server.

.. note::

   See ``statistics``.


Passed and returned as an object with these fields:


``bytes_read`` (``uint64``)
   The number of bytes received from clients.


``bytes_written`` (``uint64``)
   The number of bytes sent to clients.


``bytes_read_rate`` (``float``)
   The rate bytes are received from clients, in bytes per second.


``bytes_written_rate`` (``float``)
   The rate bytes are sent to clients, in bytes per second.


``rpcs_executed`` (``uint64``)
   The number of calls executed.


``rpc_rate`` (``float``)
   The number of calls executed per second.


``frame_rate`` (``float``)
   The game's frame rate, in frames per second.


``time_per_frame`` (``float``)
   The server's time per frame, in seconds: executing calls, waiting for them and
   updating streams.


``exec_time_per_frame`` (``float``)
   The time spent executing calls per frame, in seconds.


``wait_time_per_frame`` (``float``)
   The time spent waiting for calls per frame, in seconds.


``stream_time_per_frame`` (``float``)
   The time spent updating streams per frame, in seconds.


``budget_per_frame`` (``float``)
   The time the server may spend per frame, in seconds.


``median_turnaround`` (``float``)
   The median time between a response and the client's next call, over the
   clients' recent calls, in seconds.


``deferred_calls`` (``uint32``)
   The number of calls left for the next update, because the update ran out of time
   or the call takes several ticks.


``streams`` (``uint32``)
   The number of open streams, events included.


``stream_evaluations`` (``uint64``)
   The number of stream evaluations, one per stream per update.


``stream_evaluation_rate`` (``float``)
   The number of stream evaluations per second.


``stream_updates_sent`` (``uint64``)
   The number of stream updates sent to clients.



.. _http-KRPC.ServerStatus:

.. rubric:: ServerStatus

The status of the server.

.. note::

   See :http:post:`/krpc/get-status`.


Passed and returned as an object with these fields:


``version`` (``string``)
   The version of the server, or ``unknown``.


``protocol_version`` (``uint32``)
   The protocol version of the connection.


``settings`` (``KRPC.ServerSettings``)
   The settings of the server.


``statistics`` (``KRPC.ServerStatistics``)
   The performance statistics of the server.



.. _http-KRPC.ServiceInfo:

.. rubric:: ServiceInfo

A service, with its procedures, properties, classes, enumerations, structures and
exceptions.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the service.


``id`` (``uint32``)
   The id of the service.


``procedures`` (``list<KRPC.ProcedureInfo>``)
   The procedures of the service, internal ones included.


``properties`` (``list<KRPC.PropertyInfo>``)
   The properties of the service.


``classes`` (``list<KRPC.ClassInfo>``)
   The classes.


``enumerations`` (``list<KRPC.EnumerationInfo>``)
   The enumerations.


``structs`` (``list<KRPC.StructInfo>``)
   The structures.


``exceptions`` (``list<KRPC.ExceptionInfo>``)
   The exceptions.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the service is deprecated.


``deprecated_reason`` (``string``)
   The reason the service is deprecated, or an empty string.



.. _http-KRPC.StructFieldInfo:

.. rubric:: StructFieldInfo

A field of a structure.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the field.


``type`` (``KRPC.TypeInfo``)
   The type of the field.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the field is deprecated.


``deprecated_reason`` (``string``)
   The reason the field is deprecated, or an empty string.



.. _http-KRPC.StructInfo:

.. rubric:: StructInfo

A structure of a service.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``name`` (``string``)
   The name of the structure.


``id`` (``uint32``)
   The id of the structure in its service.


``fields`` (``list<KRPC.StructFieldInfo>``)
   The fields, in the order they are declared and sent in.


``documentation`` (``string``)
   The documentation, as XML.


``deprecated`` (``bool``)
   Whether the structure is deprecated.


``deprecated_reason`` (``string``)
   The reason the structure is deprecated, or an empty string.



.. _http-KRPC.TypeInfo:

.. rubric:: TypeInfo

A type in a service definition.

.. note::

   See :http:get:`/krpc/services`.


Passed and returned as an object with these fields:


``kind`` (``KRPC.TypeCode``)
   The kind of the type.


``service`` (``string``)
   The service of a class, enumeration or structure, or an empty string.


``name`` (``string``)
   The name of a class, enumeration or structure, or an empty string.


``service_id`` (``uint32``)
   The id of the service of a class, enumeration or structure, or 0.


``id`` (``uint32``)
   The id of a class, enumeration or structure in its service, or 0.


``nullable`` (``bool``)
   Whether a value of the type may be null.


``types`` (``list<KRPC.TypeInfo>``)
   The value types of a tuple, list, set or dictionary.



.. _http-KRPC.ArgumentException:

.. rubric:: ArgumentException

A method was invoked where at least one of the passed arguments does not
meet the parameter specification of the method.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"ArgumentException"``.



.. _http-KRPC.ArgumentNullException:

.. rubric:: ArgumentNullException

A null reference was passed to a method that does not accept it as a valid argument.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"ArgumentNullException"``.



.. _http-KRPC.ArgumentOutOfRangeException:

.. rubric:: ArgumentOutOfRangeException

The value of an argument is outside the allowable range of values as defined by the invoked method.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"ArgumentOutOfRangeException"``.



.. _http-KRPC.DivideByZeroException:

.. rubric:: DivideByZeroException

An integer was divided by zero.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"DivideByZeroException"``.



.. _http-KRPC.Error:

.. rubric:: Error

A general error, described by its message.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"Error"``.



.. _http-KRPC.IndexOutOfRangeException:

.. rubric:: IndexOutOfRangeException

An index was outside the bounds of a collection, string or array.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"IndexOutOfRangeException"``.



.. _http-KRPC.InvalidOperationException:

.. rubric:: InvalidOperationException

A method call was made to a method that is invalid
given the current state of the object.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"InvalidOperationException"``.



.. _http-KRPC.KeyNotFoundException:

.. rubric:: KeyNotFoundException

A key was not found in a dictionary.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"KeyNotFoundException"``.



.. _http-KRPC.NotSupportedException:

.. rubric:: NotSupportedException

A method was invoked that is not supported.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"NotSupportedException"``.



.. _http-KRPC.NullReferenceException:

.. rubric:: NullReferenceException

A value was null where its type does not allow one.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"NullReferenceException"``.



.. _http-KRPC.ObjectDestroyedException:

.. rubric:: ObjectDestroyedException

The game object that a service object refers to no longer exists,
so the object cannot be used. For example, the part it represents
was destroyed, or the vessel it belongs to was recovered.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"ObjectDestroyedException"``.

.. note::

   See :ref:`ObjectNotLoadedException <http-KRPC.ObjectNotLoadedException>` for a game object that exists but is not
   loaded.




.. _http-KRPC.ObjectNotLoadedException:

.. rubric:: ObjectNotLoadedException

The game object that a service object refers to exists, but is not loaded.
For example, the game is loading, or the vessel carrying the part is unloaded.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"ObjectNotLoadedException"``.

.. note::

   See :ref:`ObjectDestroyedException <http-KRPC.ObjectDestroyedException>` for a game object that no longer exists.




.. _http-KRPC.OverflowException:

.. rubric:: OverflowException

An arithmetic or conversion operation overflowed.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"OverflowException"``.



.. _http-KRPC.StreamRemovedException:

.. rubric:: StreamRemovedException

A stream was removed by the server, e.g. an event that has finished.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"StreamRemovedException"``.



.. _http-KRPC.TimeoutException:

.. rubric:: TimeoutException

An operation did not complete in the time allotted to it.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"TimeoutException"``.



.. _http-KRPC.UnsupportedSceneException:

.. rubric:: UnsupportedSceneException

The procedure is not available in the current game scene.

Returned as an error whose ``service`` and ``name`` are ``"KRPC"`` and ``"UnsupportedSceneException"``.
