## [v0.9.0] - unreleased

- Add a Go client, which connects over TCP/IP or a local socket, with a package of stubs for each
  service
- Pass the arguments that have defaults as options, such as `WithReferenceFrame`
- Embed the base class of each class, which carries the members the class inherits
- Convert an object returned as a base class to its own class with `krpc.As`
