Messaging
=========

A client and the server exchange Protocol Buffers messages. The file
:download:`krpc.proto </communication-protocols/krpc.proto>` defines them. This page describes the
messages and what they mean. The :doc:`client specification </client-spec>` states the precise
behavior of a client, such as how it handles a refused connection or a failed one.

.. _communication-protocol-message:

Messages
--------

Every message sent to or from the server is a ``Message``, which holds one of the following:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Message {
   :end-before: message Disconnect {

A client sends ``request``, ``connection_request`` and ``disconnect`` messages, and the server sends
``response``, ``stream_update``, ``connection_response`` and ``disconnect`` messages.

Each protocol frames the messages in its own way, as its page describes. For example,
:doc:`tcpip` sends the length of each encoded message as a varint, followed by the message bytes.

.. _communication-protocol-handshake:

Connection Handshake
^^^^^^^^^^^^^^^^^^^^

A client connects by sending a ``connection_request`` as its first ``Message``, and reading the
server's ``connection_response``. The following Python code connects over TCP/IP:

.. literalinclude:: /scripts/communication-protocols/tcpip/RPC.py
   :start-at: # Send a connection request
   :end-at: print("Connected to the server")

The two messages are:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message ConnectionRequest {
   :end-before: // Messages for calling remote procedures

Set ``protocol_version`` to 3. The ``client_name`` field can be set to the name of the client to
display on the in-game UI. The ``connection_response`` holds one of the following statuses:

.. list-table::
   :header-rows: 1

   * - Status
     - Meaning
   * - ``OK``
     - The connection is established.
   * - ``MALFORMED_MESSAGE``
     - The first message failed to parse, was not a ``connection_request``, or was over
       64 KiB.
   * - ``TIMEOUT``
     - The ``connection_request`` did not arrive in time.
   * - ``WRONG_PROTOCOL_VERSION``
     - The server does not support the protocol version. See :ref:`communication-protocol-version`.
   * - ``DENIED``
     - The player, or a mod, denied the connection.

The ``message`` field describes a refusal. On success, ``protocol_version`` holds the version the
server accepted, and ``client_identifier`` holds 16 bytes identifying the client. The identifier is
the value that procedure ``KRPC.GetClientID`` returns.

The client specification states how a client connects, and how it reports a refused connection.
See :doc:`/client-spec/connection`.

.. _communication-protocol-disconnect:

Disconnecting
^^^^^^^^^^^^^

Either side ends a connection by sending a ``disconnect``:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Disconnect {
   :end-before: // Messages for connecting to the server

The reasons are:

.. list-table::
   :header-rows: 1

   * - Reason
     - Sent when
   * - ``CLOSED``
     - The client closes the connection.
   * - ``SERVER_STOPPED``
     - The server stops.
   * - ``REMOVED``
     - The player removes the client from the server window.
   * - ``MALFORMED_MESSAGE``
     - A message fails to parse.
   * - ``PROTOCOL_ERROR``
     - A message arrives in the wrong direction, or a response carries an id that matches no
       waiting or abandoned request.
   * - ``TIMEOUT``
     - A message stops arriving partway.

The reason and the ``message`` field are informational. The following Python code closes a
connection over TCP/IP:

.. literalinclude:: /scripts/communication-protocols/tcpip/RPC.py
   :start-at: # End the connection

The client specification states the closing sequence, and how a client handles a connection that
ends. See :doc:`/client-spec/connection`.

Invoking Remote Procedures
--------------------------

Remote procedures are grouped into *services*. Each service has a unique name, and each procedure
has a :ref:`unique name <communication-protocol-procedure-names>` within its service.

A client sends a ``Request`` holding one or more procedure calls. The server replies with a
``Response`` holding each call's return value or error.

Each request carries an ``id``, which the server copies onto the response to it. The procedure
calls in a request run in order, and the results in the response are in the same order as the calls.
The client specification states how a client numbers and matches requests. See
:doc:`/client-spec/calls`.

A client may send requests without waiting for the responses to earlier ones. The server runs a
client's requests one at a time, in the order they were sent, so their responses arrive in that
order too. A call that waits on the game holds up the requests behind it. The server reads up to
16 requests ahead, and leaves the rest to the transport's flow control, which holds the client's
writes until the server catches up.

.. _communication-protocol-unread-limit:

A client must also read what the server sends. The server ends the connection of a client that
leaves more than 16 MB of responses and stream updates unread.

.. _communication-protocol-anatomy-of-a-request:

Anatomy of a Request
^^^^^^^^^^^^^^^^^^^^

A request is a ``Request`` message:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Request {
   :end-before: message Response {

The fields of a procedure call are:

* ``service`` - The name of the service that defines the procedure.

* ``procedure`` - The name of the procedure.

* ``service_id`` - The integer identifier of the service that defines the procedure.

* ``procedure_id`` - The integer identifier of the procedure.

* ``arguments`` - A list of ``Argument`` messages holding the values of the procedure's
  arguments. The fields of an argument are:

  * ``position`` - The zero-indexed position of the argument in the procedure's signature.

  * ``value`` - The value of the argument, :ref:`encoded <communication-protocol-protobuf-encoding>`
    according to the parameter's type. Ignored when ``is_null`` is set.

  * ``is_null`` - Whether the argument's value is null. When set, ``value`` is unset. Only
    permitted for parameters that accept null. See :ref:`why null has a flag of its own
    <communication-protocol-null-values>`.

A call names its service with ``service`` or ``service_id``, and its procedure with ``procedure``
or ``procedure_id``. The integer identifiers make both the messages and the client code smaller,
which suits a client on a microcontroller.

An identifier is the first 4 bytes of the SHA-256 hash of the UTF-8 name, read as a little-endian
integer. The procedure name is the one the request carries, e.g. ``Vessel_get_Name``. An
identifier is as stable as the name it comes from.

A service or procedure can also set its identifier by hand, to resolve a clash.
:ref:`communication-protocol-get-services` reports every identifier, hashed or set by hand.
Service identifiers 1 to 255 are reserved for the services that ship with kRPC, which keeps them
short on the wire.

The classes, enumerations, structures and exceptions of a service have identifiers by the same
rule, from the type's name. They share one identifier space per service, apart from the
procedures. An error and a ``Type`` message carry the identifiers next to the names.

A parameter can have a default value, listed in the procedure's
:ref:`description <communication-protocol-service-description-message>`. A call can leave out the
``Argument`` for such a parameter, and the procedure runs with the default. The ``position`` field
says which parameter each of the remaining arguments is for.

.. _communication-protocol-anatomy-of-a-response:

Anatomy of a Response
^^^^^^^^^^^^^^^^^^^^^

A response is a ``Response`` message:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Response {
   :end-before: // Messages for receiving stream updates

A response holds the id of the request it answers, and one result per call. The ``value`` field of
a result holds the procedure's return value,
:ref:`encoded <communication-protocol-protobuf-encoding>` according to its return type.

The ``is_null`` field marks a null return value. When it is set, ``value`` is unset. It is only
set for procedures whose return value is nullable. See :ref:`null values
<communication-protocol-null-values>`.

A call that fails sets the ``error`` field of its result. This includes a call with an argument
the server cannot decode, an argument position past the procedure's last parameter, or two
arguments at one position. The other calls in the request still run. A request that fails as a
whole sets the ``error`` field of the response, and the response holds no results.

The fields of an error are:

* ``service`` - The service that defines the exception type, when the error is one of the
  exceptions a service lists. Empty otherwise.

* ``exception`` - The name of that exception type. Empty otherwise.

* ``service_id`` - The identifier of that service. 0 otherwise.

* ``exception_id`` - The identifier of that exception type. 0 otherwise.

* ``description`` - A description of the error.

* ``stack_trace`` - The stack trace on the server. Empty unless the server's verbose errors
  setting is on.

Example Invocation
^^^^^^^^^^^^^^^^^^

The following Python code invokes ``KRPC.GetStatus`` over an open connection ``conn``:

.. literalinclude:: /scripts/communication-protocols/tcpip/RPC.py
   :start-at: # Invoke the KRPC.GetStatus RPC
   :end-before: # End the connection

``KRPC`` is the module the Protocol Buffers compiler generates from ``krpc.proto``, imported from
``krpc.schema.KRPC_pb2``. The ``send_message`` and ``recv_message`` helpers are defined earlier in
the script, shown under :doc:`tcpip`.

.. _communication-protocol-protobuf-encoding:

Protocol Buffers Encoding
^^^^^^^^^^^^^^^^^^^^^^^^^

An argument or a return value is encoded according to its
:ref:`type <communication-protocol-type>`, using the `Protocol Buffers encoding
<https://protobuf.dev/programming-guides/encoding/>`_ of a single value with no field tag:

.. list-table::
   :header-rows: 1

   * - Type code
     - Encoding
   * - ``DOUBLE``, ``FLOAT``
     - Little-endian IEEE 754, in 8 and 4 bytes.
   * - ``SINT32``, ``SINT64``
     - A zigzag encoded varint.
   * - ``UINT32``, ``UINT64``, ``BOOL``
     - A varint.
   * - ``STRING``
     - The length of its UTF-8 bytes as a varint, then the bytes.
   * - ``BYTES``
     - The length as a varint, then the bytes.
   * - ``ENUMERATION``
     - The value, encoded as a ``SINT32``.
   * - ``CLASS``
     - An ``Object`` message. See :ref:`communication-protocol-proxy-objects`.
   * - ``STREAM``, ``EVENT``
     - The stream's identifier, encoded as a ``UINT64``. See :ref:`communication-protocol-streams`.
   * - ``STRUCT``
     - A ``Tuple`` message. See :ref:`communication-protocol-structures`.
   * - ``TUPLE``, ``LIST``, ``SET``, ``DICTIONARY``
     - The ``Tuple``, ``List``, ``Set`` or ``Dictionary`` message, with each item encoded according
       to its own type.
   * - ``PROCEDURE_CALL``, ``SERVICES``
     - The serialized message of the same name.

An argument's encoding fills its bytes exactly. The call fails with an error if:

* Bytes are left over after a value, or a value is cut short.
* A ``TUPLE``, ``LIST``, ``SET``, ``DICTIONARY`` or ``STRUCT`` message holds an unknown field.
* A ``SINT32``, ``UINT32`` or ``ENUMERATION`` value is out of its 32-bit range.
* An ``ENUMERATION`` value is one the enumeration does not declare. For a flags enumeration, it
  is a value holding a bit outside the union of the values the enumeration declares.
* A ``BOOL`` value is not 0 or 1.
* A ``TUPLE`` has the wrong number of items.

.. _communication-protocol-null-values:

Null Values
^^^^^^^^^^^

The ``is_null`` field on the ``Argument`` or ``ProcedureResult`` message marks a null value of any
type. When it is set, the ``value`` field is unset.

A separate flag lets every type carry null in the same way. A zero-length ``value`` cannot stand
for null, as it is already the encoding of an empty collection. Reserving a value of each type for
null would take that value away from the type.

A value nested inside another value has no flag of its own. A nullable list element, tuple item,
dictionary value or structure field carries a presence bool before its value instead. For example,
a ``LIST`` of nullable ``SINT32`` holding 42 and null::

   List.items[0] = 01 54         present, then the SINT32 42
   List.items[1] = 00            null

The bool is one byte, encoded as a ``BOOL`` value. The value's encoding follows it when the bool is
true. A position that is not nullable is encoded as its value alone, and a null in one is an error.

.. _communication-protocol-streams:

Streams
-------

A stream runs a remote procedure on every update, and sends its result to the client. The client
receives the values without a call for each one.

:ref:`communication-protocol-add-stream` adds a stream of a remote procedure, and
:ref:`communication-protocol-add-function-stream` adds a stream of a server side function. Both
return a ``STREAM`` value, which is the stream's identifier as a ``UINT64``. An
:ref:`event <communication-protocol-events>` is also a stream.

Each stream belongs to the client that created it. :ref:`communication-protocol-remove-stream`
removes a stream, and the server removes a client's streams when the client disconnects.
Removing a stream, or setting its rate, does nothing once the stream has ended. An identifier the
server never issued is an error.

A stream runs on every physics tick, unless :ref:`communication-protocol-set-stream-rate` gives it
a lower target rate. The results of a tick's streams are sent in one ``stream_update``. A stream's
first result is sent in the update after it is added. A later result that has not changed since
the last update is left out.

The client specification states how a client delivers stream values, and how updates are ordered
relative to responses. See :doc:`/client-spec/streams`.

Anatomy of a Stream Update
^^^^^^^^^^^^^^^^^^^^^^^^^^

A stream update is a ``StreamUpdate`` message:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message StreamUpdate {
   :end-before: message StreamResult {

A ``StreamUpdate`` holds one ``StreamResult`` for each of the client's streams whose result
changed:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message StreamResult {
   :end-before: // Messages for receiving information about the server

The fields are:

* ``id`` - The identifier of the stream, from the ``STREAM`` or ``EVENT`` value that added it.

* ``result`` - The result of the stream's procedure, as the same ``ProcedureResult`` a call to it
  returns. See :ref:`communication-protocol-anatomy-of-a-response`.

A result with its ``error`` field set is the last result for that stream. See
:ref:`streams-error-ends-the-stream <spec-streams-error-ends-the-stream>` in the client
specification.

.. _communication-protocol-events:

Events
------

An event is a stream of a ``bool``, and fires when the stream's value is true. An event is created
by :ref:`communication-protocol-add-event`, or by another procedure with an event return type. The
procedure returns an ``EVENT`` value, which is the identifier of the event's stream as a
``UINT64``. After its first value, the stream holds only firings, as the server sends a value only
when the event fires.

.. _communication-protocol-krpc-service:

KRPC Service
------------

The server provides a core service called ``KRPC``. Its procedures give clients the basic
functionality they build on: the definitions of the server's services, and streams and server side
functions. A client library calls these procedures for the program using it. They are described
below.

The service also has members for programs to use directly, such as the ``GetStatus`` and
``HoldTick`` procedures and the ``GameScene``, ``Paused`` and ``Clients`` properties. A program
calls them through its client library, like the members of any other service. They are listed in
each client's API reference, such as the :doc:`Python one </python/api/krpc/krpc>`.

.. _communication-protocol-get-services:

GetServices
^^^^^^^^^^^

The internal ``GetServices`` procedure describes every service the server provides. The Python, Lua
and JavaScript clients call it to build their API when they connect. The C++ and Java clients call
it to find the procedures that return a stream or an event. It returns a ``Services``
message, described under
:ref:`communication-protocol-service-description-message`.

.. _communication-protocol-add-stream:

AddStream
^^^^^^^^^

The ``AddStream`` procedure adds a stream of a remote procedure. Its argument is the call, as a
``ProcedureCall`` message. See :ref:`communication-protocol-anatomy-of-a-request`. It returns the
stream's identifier, described under :ref:`communication-protocol-streams`.

A procedure with no return value runs on each update for its effects. Its first run sends a
result with an empty value. Later runs send nothing, unless an error ends the stream.

.. _communication-protocol-add-function-stream:

AddFunctionStream
^^^^^^^^^^^^^^^^^

The ``AddFunctionStream`` procedure adds a stream that evaluates a server side function on
each update. Its argument is the function, built using the ``KRPC.Expression`` class.

The procedure returns the stream's identifier. The stream's values have the type given by the
function's ``ReturnType`` property. The function must take no parameters. Any exception from the
function ends the stream with that error. A function with no value runs for its effects, and
sends results as a procedure with no return value does.

.. _communication-protocol-add-event:

AddEvent
^^^^^^^^

The ``AddEvent`` procedure adds an event that fires when a server side function evaluates to true.
Its argument is the function, built using the ``KRPC.Expression`` class. The function must take no
parameters and return a ``bool``.

The procedure returns the identifier of the event's stream. The function is evaluated on each
stream update, and the event fires on every update it returns true. Any exception from the
function ends the event's stream with that error.

.. _communication-protocol-run-function:

RunFunction
^^^^^^^^^^^

The ``RunFunction`` procedure evaluates a server side function once, in one game update. A function
that waits spans several updates. Its first argument is the function, built using the
``KRPC.Expression`` class.

The second argument is a list of the function's arguments, one per parameter of a function built
with ``Expression.Lambda``. Each is :ref:`encoded <communication-protocol-protobuf-encoding>`
according to the type given by the function's ``ParameterTypes`` property, and is null for a null
value. A function that is not a lambda takes no arguments, and the list defaults to empty.

The result is a ``bytes`` value, holding the function's value encoded according to its
``ReturnType``. A null value sets ``is_null``. A function with no value returns empty bytes, which
``HasReturnType`` tells apart from an empty collection.

The client specification states how a client builds and runs functions. See
:doc:`/client-spec/functions`.

.. _communication-protocol-compile-function:

CompileFunction
^^^^^^^^^^^^^^^

The ``CompileFunction`` procedure compiles a server side function in advance, and returns nothing.
This keeps the compile time of a large function out of its first run.

.. _communication-protocol-set-stream-rate:

SetStreamRate
^^^^^^^^^^^^^

The ``SetStreamRate`` procedure sets the target update rate of a stream, in hertz. Its arguments
are the identifier of the stream and the rate, as a ``float``. A rate of zero, the default, updates
the stream on every physics tick. A negative rate, or one that is not a number, fails with an
``ArgumentException`` and leaves the stream's rate unchanged.

.. _communication-protocol-remove-stream:

RemoveStream
^^^^^^^^^^^^

The ``RemoveStream`` procedure removes a stream. Its argument is the stream's identifier, from
:ref:`communication-protocol-add-stream`, :ref:`communication-protocol-add-function-stream` or an
``EVENT`` value.

.. _communication-protocol-service-description-message:

Service Description Message
---------------------------

The :ref:`GetServices procedure <communication-protocol-get-services>` returns a ``Services``
message, holding a ``Service`` message for each service the server provides:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Services {
   :end-before: message Procedure {

The fields of a ``Service`` are:

* ``name`` - The name of the service.

* ``id`` - The identifier of the service, for the ``service_id`` field of a call.

* ``procedures`` - A list of ``Procedure`` messages, one for each procedure defined by the service
  and its classes, named as a call names it.

* ``service_procedures`` - A list of ``Procedure`` messages, one for each procedure of the service
  itself, named as a member.

* ``properties`` - A list of ``Property`` messages, one for each property of the service.

* ``classes`` - A list of ``Class`` messages, one for each :cs:attr:`KRPCClass` defined by the
  service.

* ``enumerations`` - A list of ``Enumeration`` messages, one for each :cs:attr:`KRPCEnum`
  defined by the service.

* ``structs`` - A list of ``Struct`` messages, one for each :cs:attr:`KRPCStruct`
  defined by the service.

* ``exceptions`` - A list of ``Exception`` messages, one for each :cs:attr:`KRPCException`
  defined by the service.

* ``documentation`` - Documentation for the service.

* ``deprecated`` - Whether the service is deprecated.

* ``deprecated_reason`` - The reason for the deprecation.

The ``documentation`` field of each description message holds `C# XML documentation
<https://learn.microsoft.com/dotnet/csharp/language-reference/xmldoc/>`_, with the markup described
under :ref:`service-api-documentation`. A member marked ``deprecated`` still works, and its
``deprecated_reason`` may be empty.

.. seealso:: :ref:`extending`, for :cs:attr:`KRPCClass`, :cs:attr:`KRPCEnum`, :cs:attr:`KRPCStruct`
   and :cs:attr:`KRPCException`.

Procedures
^^^^^^^^^^

Details about a procedure are given by a ``Procedure`` message, with the format:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Procedure {
   :end-at: repeated ModRequirement required_mods = 12;
   :append: }

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Parameter {
   :end-before: message Class {

The fields are:

* ``name`` - The name of the procedure in the ``procedures`` list of a service, and the name of
  the member elsewhere. See :ref:`communication-protocol-procedure-names` for more information.

* ``procedure`` - The name of the procedure, as a call names it.

* ``id`` - The identifier of the procedure, for the ``procedure_id`` field of a call.

* ``parameters`` - A list of ``Parameter`` messages containing details of the
  procedure's parameters, with the following fields:

  * ``name`` - The name of the parameter, to allow parameter passing by name.

  * ``type`` - The :ref:`type <communication-protocol-type>` of the parameter. Its ``nullable``
    field says whether null can be passed as the argument for this parameter.

  * ``has_default_value`` - Whether the parameter has a default value. When it is not set, the
    parameter is required and ``default_value`` and ``default_value_is_null`` are unset.

  * ``default_value`` - The default value of the parameter, :ref:`encoded
    <communication-protocol-protobuf-encoding>` according to the parameter's type. Set only when
    ``has_default_value`` is set and ``default_value_is_null`` is not. A zero-length value is a
    valid default, for example an empty collection.

  * ``default_value_is_null`` - Whether the default value is null. Set only when ``has_default_value``
    is set, in which case ``default_value`` is unset.

  The presence and nullability of the default value are given by these three fields as follows:

  .. list-table::
     :header-rows: 1

     * - Default value
       - ``has_default_value``
       - ``default_value_is_null``
       - ``default_value``
     * - none (required parameter)
       - unset
       - unset
       - unset
     * - a value (including an empty collection)
       - set
       - unset
       - encoded bytes (may be zero-length)
     * - null
       - set
       - set
       - unset

* ``return_type`` - The :ref:`return type <communication-protocol-type>` of the procedure. If the
  procedure does not return anything the field is unset, so its ``code`` reads as ``NONE``. Its
  ``nullable`` field says
  whether the procedure can return null.

* ``game_scenes`` - The :ref:`game scenes <communication-protocol-game-scene>` that the procedure is
  available in. If this repeated field is empty, the procedure is available in all game scenes.

* ``documentation`` - Documentation for the procedure.

* ``deprecated`` - Whether the procedure is deprecated.

* ``deprecated_reason`` - The reason for the deprecation.

* ``internal`` - Whether the procedure is for client libraries only, which call it to implement
  streams, events and server side functions. The services a client library exposes leave it out.

* ``multi_tick`` - Whether the procedure may take more than one game update to complete. Such a
  call can complete in a later update than the one it starts in.

* ``required_mods`` - The mods the procedure needs, as alternatives. A call succeeds when every
  mod of any one alternative is available. If this repeated field is empty, the procedure needs no
  mod. Each alternative is a ``ModRequirement`` message, with the format:

  .. literalinclude:: /communication-protocols/krpc.proto
     :language: protobuf
     :start-at: message ModRequirement {
     :end-at: }

  ``mods`` holds the names of the mods, such as ``FAR``.

Properties
^^^^^^^^^^

Details about a property are given by a ``Property`` message, with the format:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Property {
   :end-before: message ModRequirement {

The fields are:

* ``name`` - The name of the property.

* ``type`` - The :ref:`type <communication-protocol-type>` of the property's value.

* ``documentation`` - Documentation for the property.

* ``getter`` and ``setter`` - The procedures that get and set the property, as ``Accessor``
  messages. Each is unset for a property without one. The fields of an ``Accessor`` are those of
  a ``Procedure`` of the same names, with ``procedure`` the name a call uses.

Classes
^^^^^^^

Details about each :cs:attr:`KRPCClass` are specified in a ``Class`` message, with the format:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Class {
   :end-before: message Enumeration {

The fields are:

* ``name`` - The name of the class.

* ``id`` - The identifier of the class.

* ``base`` - The name of the base class, qualified by its service, such as ``EVA.Marker``. Empty for
  a class with no base.

* ``base_type`` - The :ref:`type <communication-protocol-type>` of the base class. Unset for a
  class with no base.

* ``methods``, ``static_methods`` and ``properties`` - The members of the class, as ``Procedure``
  and ``Property`` messages, including those it inherits. A method's ``parameters`` leave out the
  instance.

* ``documentation`` - Documentation for the class.

* ``deprecated`` - Whether the class is deprecated.

* ``deprecated_reason`` - The reason for the deprecation.

Enumerations
^^^^^^^^^^^^

Details about each :cs:attr:`KRPCEnum` are specified in an ``Enumeration`` message, with the
format:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Enumeration {
   :end-before: message Exception {

The fields are:

* ``name`` - The name of the enumeration.

* ``id`` - The identifier of the enumeration.

* ``values`` - A list of ``EnumerationValue`` messages, indicating the values that the enumeration
  can be assigned. The fields are:

  * ``name`` - The name associated with the value for the enumeration.

  * ``value`` - The possible value for the enumeration as a 32-bit integer.

  * ``documentation`` - Documentation for the enumeration value.

  * ``deprecated`` - Whether the enumeration value is deprecated.

  * ``deprecated_reason`` - The reason for the deprecation.

* ``documentation`` - Documentation for the enumeration.

* ``deprecated`` - Whether the enumeration is deprecated.

* ``deprecated_reason`` - The reason for the deprecation.

* ``flags`` - Whether the enumeration is a flags enumeration. A value of one is any combination of
  its values: a number holding no bit outside the union of the values it declares. A value of any
  other enumeration is one of the values it declares.

.. _communication-protocol-structures:

Structures
^^^^^^^^^^

A structure is a compound value with named fields, sent as the values of its fields. Details about
each :cs:attr:`KRPCStruct` are specified in a ``Struct`` message, with the format:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Struct {
   :end-before: message Type {

The fields are:

* ``name`` - The name of the structure.

* ``id`` - The identifier of the structure.

* ``fields`` - A list of ``StructField`` messages, one for each field of the structure, in the
  order their values are encoded in. The fields are:

  * ``name`` - The name of the field.

  * ``type`` - The type of the field, as a :ref:`Type message
    <communication-protocol-type>`. A field may have any type a parameter or return value may
    have, including a class, a collection or another structure. Its ``nullable`` field says
    whether the field can be null.

  * ``documentation`` - Documentation for the field.

  * ``deprecated`` - Whether the field is deprecated.

  * ``deprecated_reason`` - The reason for the deprecation.

* ``documentation`` - Documentation for the structure.

* ``deprecated`` - Whether the structure is deprecated.

* ``deprecated_reason`` - The reason for the deprecation.

A value of a structure type is encoded as a ``Tuple`` message whose items are the encoded values of
the structure's fields, in the order the ``fields`` list gives them. This is the encoding of a tuple
of the field types. The field names appear only in the definition above.

A nullable field carries a presence bool, as described under
:ref:`communication-protocol-null-values`. ``is_null`` on the enclosing ``Argument`` or
``ProcedureResult`` applies to the whole structure.

Exceptions
^^^^^^^^^^

Details about each :cs:attr:`KRPCException` are specified in an ``Exception`` message, with the
format:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Exception {
   :end-before: message Struct {

The fields are:

* ``name`` - The name of the exception type.

* ``id`` - The identifier of the exception type, as in the ``exception_id`` field of an error.

* ``documentation`` - Documentation for the exception.

* ``deprecated`` - Whether the exception is deprecated.

* ``deprecated_reason`` - The reason for the deprecation.

* ``mapped_type`` - The full name of the .NET exception the server reports as this exception, for
  example ``System.ArgumentException``. Empty if there is none.

.. _communication-protocol-procedure-names:

Procedure Names
---------------

Procedure names are CamelCase. Whether a procedure is a service procedure, class method, class
property, and what class (if any) it belongs to is determined by its name:

* ``ProcedureName`` - a standard procedure that is just part of a service.
* ``get_PropertyName`` - a procedure that returns the value of a property in a service.
* ``set_PropertyName`` - a procedure that sets the value of a property in a service.
* ``ClassName_MethodName`` - a class method.
* ``ClassName_static_StaticMethodName`` - a static class method.
* ``ClassName_get_PropertyName`` - a class property getter.
* ``ClassName_set_PropertyName`` - a class property setter.

Only letters and numbers are permitted in class, method and property names. Underscores can
therefore be used to split the name into its constituent parts.

A class also has a method, getter and setter procedure for each one it inherits from its base
class. For example, a ``Flag`` derived from ``Marker`` has both ``Marker_get_Label`` and
``Flag_get_Label``. A client that models the base class calls ``Marker_get_Label`` on a ``Flag``,
and leaves ``Flag_get_Label`` out of its ``Flag`` class. Static class methods are not inherited.
An extension member, which a mod adds to a base class, has a procedure of the base class alone.

.. _communication-protocol-type:

Type
----

The ``GetServices`` procedure returns type information about parameters, return values and others as
``Type`` messages. The format of these messages is as follows:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Type {
   :end-before: // Collection data structures

The ``code`` field specifies the type. ``NONE`` is the code of an unset type, such as the return
type of a procedure that returns no value.

For ``CLASS``, ``ENUMERATION`` and ``STRUCT`` types the ``service`` and ``name`` fields specify the
service that defines the class, enumeration or structure and its name. The ``service_id`` and
``id`` fields hold their identifiers. For all other types the names are empty and the identifiers
are 0.

For collection types the ``types`` repeated field will contain the sub-types:

* ``TUPLE`` types contain one or more types in the ``types`` field.
* ``LIST`` and ``SET`` types contain a single type in the ``types`` field.
* ``DICTIONARY`` types contain two types in the ``types`` field: the key type, then the value type.

For all other types the ``types`` field is empty. A ``STRUCT`` type carries only the name of its
structure, and its field types are in the :ref:`Struct message <communication-protocol-structures>`
of the service that defines it.

The ``nullable`` field says whether the position the type describes can hold null. It is a
property of that position rather than of the type, so the same type is nullable in one place and
not in another. The positions that can be nullable are a parameter, a return value, a
:ref:`structure field <communication-protocol-structures>`, a list element, a tuple item and a
dictionary value. A dictionary key and a set element cannot.

How the null itself is carried depends on the position. An argument, a result and a default value
each have a flag of their own, ``Argument.is_null``, ``ProcedureResult.is_null`` and
``Parameter.default_value_is_null``. A value nested inside another value has no such flag, and
carries a leading presence bool instead, as described under
:ref:`communication-protocol-null-values`.

.. _communication-protocol-game-scene:

GameScene
---------

A procedure's ``game_scenes`` field lists the ``GameScene`` values it is available in. An empty
list means every scene:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: enum GameScene {
   :end-at: };
   :dedent:

``ASTRONAUT_COMPLEX`` through ``ADMINISTRATION`` each name a facility open within ``SPACE_CENTER``.

.. _communication-protocol-proxy-objects:

Proxy Objects
-------------

kRPC allows procedures to create objects on the server, and pass a unique identifier for them to the
client. This allows the client to create a *proxy* object for the actual object, whose methods and
properties make remote procedure calls to the server. Object identifiers have type ``uint64``.

When a procedure returns a proxy object or takes one as a parameter, the type code is ``CLASS``.
The value is an ``Object`` message:

.. literalinclude:: /communication-protocols/krpc.proto
   :language: protobuf
   :start-at: message Object {
   :end-at: }

``id`` is the object's identifier. A procedure may return an object of a class derived from the
class it declares. The server then sets ``service_id`` and ``class_id`` to the ids of the
object's own class, the nearest class a service exposes. A client builds the object as an object
of that class, if it knows the class, and of the declared class otherwise. A known class that does
not derive from the declared class is an encoding error. A client sends the identifier alone,
and the server ignores the class ids an argument carries.

The ``is_null`` field of the ``ProcedureResult`` or ``Argument`` message signals a null object
reference, as it does a null value of any other type. The object identifier is never used to
represent null on the wire.

The server never issues the object identifier 0, and clients can rely on this. The C++ and C-nano
clients represent an object that refers to nothing in their own APIs as an object with identifier
0, so 0 must never become a valid identifier.
