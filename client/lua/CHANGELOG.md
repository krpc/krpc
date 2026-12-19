## [v0.9.0]

- Connections
  - **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
    (#1459)
  - Close a connection held in a to-be-closed variable, on Lua 5.4 (#1523)
  - Fix the connection ending when an event that a call returned fires (#1523)

- Services and types
  - Derive each class from its base class, which carries the members it inherits (#1459)
  - Give an object returned as its base class its own class (#1459)
  - Raise an error when assigning to a property that has no setter, which stored the value in
    the client (#1523)
  - Suffix a member named `is_a` or `class_of` with an underscore (#1413)
  - Suffix a service named as a member of the connection, such as `Close`, with an underscore,
    as `conn.close_` (#1413)

- Server side functions
  - **Breaking:** Return a `krpc.Call` from `Connection:get_call`, and a `krpc.CallTemplate`
    from `get_call_template`, in place of the `ProcedureCall` message table (#1486)
  - **Breaking:** Take a `krpc.Procedure`, which `Call` and `CallTemplate` derive from, in
    `KRPC.Expression.call` and `call_with_arguments` (#1486)

- Packaging
  - **Breaking:** Remove `krpc.platform.sleep`. Use luasocket's `socket.sleep` (#1502)
  - Leave the client's tests out of the package (#1443)

## [v0.8.0]

- Connections
  - **Breaking:** Connect with protocol version 2, and fail to connect to a server from before
    0.8 (#1219)
  - Add a `handshake_timeout` parameter to `connect` and `connect_local`, and raise an error for
    one that is not positive (#1219, #1377)
  - Tell the server when the connection closes (#1219)
  - **Deprecated:** `krpc.platform.sleep`, in favor of luasocket's `socket.sleep`. It now sleeps
    without holding a CPU core, and for fractions of a second (#1323)

- Services and types
  - **Breaking:** Return `nil` for a null result, in place of `Types.none`, and pass a `nil`
    argument as null (#1278)
  - **Breaking:** Convert names with `UInt`, `FoV`, a plural acronym or digits next to an
    acronym as written, e.g. `Type.uint`, `Camera.fov` and `MapFilterType.evas` (#1339)
  - **Breaking:** Leave internal procedures, such as `KRPC.add_stream`, out of the services
    (#1269)
  - **Breaking:** Return `get_status` as a struct (#1244)
  - **Breaking:** Return a stream or an event as the id of its stream (#1266)
  - Add `union`, `intersection`, `difference` and `contains` to the values of a flags
    enumeration (#1311)
  - Order remote objects by id with `<` (#1377)
  - Warn once per member on standard error on a use of a deprecated member, including through
    `get_call` (#1322)
  - Deprecate each member of a deprecated service, class or enumeration (#1322)
  - Fix a `nil` argument dropping the arguments after it (#1278)
  - Fix a returned enumeration value comparing unequal to the same named value (#1377)

- Errors
  - **Breaking:** Raise errors as objects of the new classes `krpc.RemoteError`,
    `krpc.ConnectionError`, `krpc.ServerError` and `krpc.EncodingError`, in place of strings.
    An argument the client rejects still raises a string (#1333)
  - **Breaking:** Drop the source position and the `Service.Name:` prefix from the message of an
    error, which the error's fields now carry (#1333)
  - **Breaking:** Raise `ConnectionError` for malformed service definitions, and
    `bad argument #2 to 'connect_local'` for a local socket path that is too long (#1333)

- Server side functions
  - **Breaking:** Replace `KRPC.compile_function` and `KRPC.run_function` with `Client:compile`
    and `Client:run` (#1267)
  - Add `Connection:get_call`, for `KRPC.Expression.call` (#1267)
  - Add `Connection:get_call_template`, and take a procedure such as `Engine.get_has_fuel` as
    its call template, for `Expression.call_with_arguments` (#1352)

## [v0.7.0]
- **Breaking:** Support `Types.none` for any nullable type, including a structure field, list
  element, tuple item and dictionary value (#1017, #1091)
- **Breaking:** Return messages, such as the server status, as plain tables (#1142)
- **Breaking:** Rename `conn.li_dar` to `conn.lidar`, for the `LIDAR` service (#1149)
- **Breaking:** Send protocol version 1 when connecting, and fail to connect to a server from
  before 0.7 (#1162)
- Support Lua 5.3 and 5.4, where 64-bit values decode to exact integers (#1142)
- Depend on `lua-protobuf` in place of `protobuf`, and require luasocket 3.0 or later
  (#1142, #1060)
- Add `krpc.connect_local`, which connects to a server on the same machine over a unix domain
  socket, on Linux and macOS (#1065)
- Support structure types, built from their field values in order with named access (#1066)
- Skip a service member naming an unknown type with a warning, and connect (#1066)
- Add `krpc.limits`, the extremes of the numeric types kRPC carries, such as
  `krpc.limits.SINT32_MAX` (#1045)
- Add `krpc.get_object_id`, which returns the id of a remote object for
  `Expression.constant_object` (#1160)
- Reduce the cost of a remote procedure call (#1056)
- Fix a service failing to load when a default value names an enumeration of a service not yet
  loaded (#1044)
- Fix a type occasionally being built twice, leaving an enumeration or class type unusable
  (#1068)
- Fix the client assigning global variables, such as `data` and `typ` (#1142)

## [v0.6.0]
- Fix `attributes` module to always return boolean for `is_a_class_member` and `is_a_class_property_accessor` (#850)
- Fix service, method and property names being converted to snake case using the machine's locale (#993)
- Calling a procedure with an argument that needs coercing no longer leaves a global named
  `ok` behind (#1003)
- Remove `encoder.client_name`; a leftover from before the protocol used protocol buffers (#1003)

## [v0.5.0]
- Update to protobuf v3.22.0

## [v0.4.8]
- Update to protobuf v3.6.1

## [v0.4.5]
- Update to protobuf v3.5.1

## [v0.4.0]
- Updated protocol in line with server changes

## [v0.3.10]
- Update to protobuf v3.4.0

## [v0.3.9]
- Update to protobuf v3.3.0

## [v0.3.8]
- Update to protobuf v3.2.0

## [v0.2.2]
- Remove support for protobuf enumeration and custom protobuf messages

## [v0.2.1]
- None

## [v0.2.0]
- Update to protobuf 3.0.0-beta-2

## [v0.1.12]
- None, bumped version number

## [v0.1.11]
- Initial version
