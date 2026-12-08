## [v0.9.0] - unreleased

- Add a Rust client, which connects over TCP/IP or a local socket
- Make each call with a member of a service, which blocks until its result arrives and takes an
  `Option` for each argument with a default, such as `vessel.flight(None)`
- Add streams, which a call adds with `stream()`, such as `mean_altitude_call().stream()`, and
  events
- Give each exception a service lists a type in the service's module, matched with `Error::is`
  and `Error::downcast`
- Add server side functions: an `Expression` runs, streams and adds an event at a Rust type that
  is checked against its value, and each member has a call template
- Add an async API on tokio: `Connection::connect_async`, the `_call` form of each member, awaited
  for its value, and an `_async` form of each method of the client that blocks
- Reach the members of a base class through `Deref`, and convert an object to its own class
  with `krpc::cast`
- Ship the stubs of every service, each service of the game behind a cargo feature that is on by
  default
