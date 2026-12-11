## server

- Class inheritance
  - Report the base of a `KRPCClass` that derives from another `KRPCClass`, in the new `base`
    field of the `Class` message (#1459)
  - Take the game scenes and required mods a class does not set from its base classes and services (#1459)
  - Report an error for a member that overrides, hides or shares its name with a member of its
    base class (#1459)
  - Report an error for a generic `KRPCClass` (#1459)
  - Report an error for an extension member that shares its name with a member of a base or
    derived class (#1459)
  - Report an error for a class whose base is in a service that derives classes from the class's
    own service (#1459)
- Server side functions
  - Add `Expression.IsInstance`, which tests whether an object is an object of a class (#1459)
  - Check an `Expression.Cast` of an object to a derived class when the function runs (#1459)
- Protocol
  - **Breaking:** Move to protocol version 3, which a client of an earlier version fails to
    connect with (#1459)
  - Send each object as an `Object` message, which names the object's own class when it is not
    the declared class (#1459)
- HTTP and WebSockets
  - **Breaking:** Return an object from the HTTP gateway as `{"id", "class"}`, so a program reads
    the object's id from `id` (#1459)
- Writing services
  - **Breaking:** Report an error for a `KRPCRequiresMod` that no availability check reads, such as
    one on a method without `KRPCMethod` (#1459)

## client/python

- Derive each class from its base class, which carries the members it inherits (#1459)
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- Give an object returned as its base class its own class (#1459)
- Compile `isinstance` of an object and a class in server side functions, narrowing the object
  where the test is true (#1459)
- Accept an object where its base class is expected in server side functions (#1459)

## client/csharp

- Derive each class from its base class, which carries the members it inherits (#1459)
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- Give an object returned as its base class its own class (#1459)
- Compile `is` and `as` of an object and a class in server side functions (#1459)
- Compile a cast of an object to a derived class in server side functions, which the server checks (#1459)

## client/cpp

- Derive each class from its base class, which carries the members it inherits (#1459)
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- Keep the own class of an object returned as its base class, which `krpc::is_a` tests and
  `krpc::cast` converts to (#1459)

## client/java

- Derive each class from its base class, which carries the members it inherits (#1459)
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- Give an object returned as its base class its own class (#1459)
- Compare an object of a class and an object of its base class with the same id as equal (#1459)
- Derive the `Bound` of a class from the `Bound` of its nearest base class with static methods (#1459)

## client/lua

- Derive each class from its base class, which carries the members it inherits (#1459)
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- Give an object returned as its base class its own class (#1459)

## client/js

- Derive each class from its base class, which carries the members it inherits (#1459)
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- Give an object returned as its base class its own class (#1459)
- Compile `instanceof` of an object and a class in server side functions, narrowing the object
  where the test is true (#1459)
- Compare objects of a class and its base class in server side functions (#1459)

## client/cnano

- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server (#1459)
- **Breaking:** Regenerate the headers of other services, which send an object as an `Object`
  message (#1459)

## tools/krpctools

- List the members a class inherits in docgen, one line per base class with links to their entries
  on the base class (#1459)
- Report an error in clientgen for a class whose base class is missing from the definitions (#1459)
- Add `java-class-index` to clientgen, for the class index a jar of generated Java services needs (#1459)
- Mark inherited members on the C-nano and HTTP API pages (#1459)
- Name the base of each class on the API pages (#1459)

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
