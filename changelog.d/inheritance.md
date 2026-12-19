## experimental/ksa

- Mod
  - **Breaking:** Move to protocol version 3, which a client of an earlier version fails to
    connect with (#1459)
  - Send each object as an `Object` message, which names the object's own class when it is not
    the declared class (#1459)
  - **Breaking:** Return an object from an HTTP server as `{"id", "class"}`, so a program reads
    the object's id from `id` (#1459)
  - Add `Expression.IsInstance` to server side functions, which tests whether an object is an
    object of a class (#1459)
