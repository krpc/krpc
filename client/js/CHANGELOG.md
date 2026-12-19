## [v0.9.0]
- Suffix a member named after a member of `Object`, such as `toString`, with an underscore (#1413)
- Suffix a static method named `name`, `length` or `prototype` with an underscore (#1413)
- Suffix a type named `Service`, `Server` or `ClientService` with an underscore (#1413)
- Suffix a service named as a member of the connection, such as `Close`, with an underscore, as
  `conn.close_` (#1413)
- Derive each class from its base class, which carries the members it inherits (#1459)
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- Give an object returned as its base class its own class (#1459)
- Compile `instanceof` of an object and a class in server side functions, narrowing the object
  where the test is true (#1459)
- Compare objects of a class and its base class in server side functions (#1459)

- Server side functions
  - Add `waitTicks` and `waitUntil`, for a function to wait on the server (#1470)
  - **Breaking:** Return a `Call` from `Connection.getCall`, and a `CallTemplate` from
    `getCallTemplate`, in place of the `ProcedureCall` message (#1486)
  - **Breaking:** Take a `Procedure`, which `Call` and `CallTemplate` extend, in
    `KRPC.Expression.call` and `callWithArguments` (#1486)

- **Breaking:** Stop exporting the `schema` protobuf types (#1488)
- Raise `ConnectionError` when the service definitions do not parse (#1489)

## [v0.8.0]

- Add a JavaScript client, for web pages and Node.js, that connects over WebSockets (#1346)
- Export each service's enumerations, structures and exceptions from the package, for use without a
  connection (#1346)
- Add streams, with `Connection.addStream`, and events, each with callbacks (#1346)
- Add server side functions built with the expression API, run with `Connection.run`, or
  streamed with `Connection.addStream` and `Connection.addEvent` (#1346)
- Compile a JavaScript function into a server side function, with its captured values, and type
  its body in TypeScript (#1346)
