## [v0.9.0] - unreleased

- Add a Go client, which connects over TCP/IP or a local socket, with a package of stubs for each
  service
- Pass the arguments that have defaults as options, such as `WithReferenceFrame`
- Embed the base class of each class, which carries the members the class inherits
- Convert an object returned as a base class to its own class with `krpc.As`
- Return each exception a service lists as a type of its package, such as
  `krpc.InvalidOperationError`
- Add streams, with `krpc.AddStream` and the `Call` form of each member, and events, each with a
  channel of its updates
- Add server side functions, built with the `KRPC.Expression` API and run, streamed or turned
  into an event with `krpc.Run`, `krpc.AddFunctionStream` and `krpc.AddEvent`
