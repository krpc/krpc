## server

- Class inheritance
  - Report the base of a `KRPCClass` that derives from another `KRPCClass`, in the new `base`
    field of the `Class` message
  - Take the game scenes and required mods a class does not set from its base classes and services
  - Report an error for a member that overrides, hides or shares its name with a member of its
    base class
  - Report an error for a generic `KRPCClass`
  - Report an error for an extension member that shares its name with a member of a base or
    derived class
  - Report an error for a class whose base is in a service that derives classes from the class's
    own service
- Server side functions
  - Add `Expression.IsInstance`, which tests whether an object is an object of a class
  - Check an `Expression.Cast` of an object to a derived class when the function runs
- Protocol
  - **Breaking:** Move to protocol version 3, which a client of an earlier version fails to
    connect with
  - Send each object as an `Object` message, which names the object's own class when it is not
    the declared class
- HTTP and WebSockets
  - **Breaking:** Return an object from the HTTP gateway as `{"id", "class"}`, so a program reads
    the object's id from `id`
- Writing services
  - **Breaking:** Report an error for a `RequiresMod` that no availability check reads, such as
    one on a method without `KRPCMethod`

## client/python

- Derive each class from its base class, which carries the members it inherits
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
- Give an object returned as its base class its own class
- Compile `isinstance` of an object and a class in server side functions, narrowing the object
  where the test is true
- Accept an object where its base class is expected in server side functions

## client/csharp

- Derive each class from its base class, which carries the members it inherits
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
- Give an object returned as its base class its own class
- Compile `is` and `as` of an object and a class in server side functions
- Compile a cast of an object to a derived class in server side functions, which the server checks

## client/cpp

- Derive each class from its base class, which carries the members it inherits
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
- Keep the own class of an object returned as its base class, which `krpc::is_a` tests and
  `krpc::cast` converts to

## client/java

- Derive each class from its base class, which carries the members it inherits
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
- Give an object returned as its base class its own class
- Compare an object of a class and an object of its base class with the same id as equal
- Derive the `Bound` of a class from the `Bound` of its nearest base class with static methods

## client/lua

- Derive each class from its base class, which carries the members it inherits
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
- Give an object returned as its base class its own class

## client/js

- Derive each class from its base class, which carries the members it inherits
- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
- Give an object returned as its base class its own class
- Compile `instanceof` of an object and a class in server side functions, narrowing the object
  where the test is true
- Compare objects of a class and its base class in server side functions

## client/cnano

- **Breaking:** Use protocol version 3, so the client fails to connect to an earlier server
- **Breaking:** Regenerate the headers of other services, which send an object as an `Object`
  message

## tools/krpctools

- List the members a class inherits in docgen, one line per base class with links to their entries
  on the base class
- Report an error in clientgen for a class whose base class is missing from the definitions
- Add `java-class-index` to clientgen, for the class index a jar of generated Java services needs
- Mark inherited members on the C-nano and HTTP API pages
- Name the base of each class on the API pages

## experimental/ksa

- Mod
  - **Breaking:** Move to protocol version 3, which a client of an earlier version fails to
    connect with
  - Send each object as an `Object` message, which names the object's own class when it is not
    the declared class
  - **Breaking:** Return an object from an HTTP server as `{"id", "class"}`, so a program reads
    the object's id from `id`
  - Add `Expression.IsInstance` to server side functions, which tests whether an object is an
    object of a class
