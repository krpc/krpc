## [v0.9.0] - unreleased

- Add a Go client, which connects over TCP/IP or a local socket, with a package of stubs for each
  service (#1504)
- Pass the arguments that have defaults as options, such as `WithReferenceFrame` (#1504)
- Embed the base class of each class, which carries the members the class inherits (#1504)
- Convert an object returned as a base class to its own class with `krpc.As` (#1504)
- Return each exception a service lists as a type of its package, such as
  `krpc.InvalidOperationError` (#1504)
- Add streams, with `krpc.AddStream` and the `Call` form of each member, and events, each with a
  channel of its updates (#1504)
- Add server side functions, built with the `KRPC.Expression` API and run, streamed or turned into
  an event with `krpc.Run`, `krpc.AddFunctionStream` and `krpc.AddEvent` (#1504)
