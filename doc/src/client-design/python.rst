Python Client Design
====================

The internal design of the Python client. This page builds on the :doc:`shared client design
</client-design>` and the :doc:`client specification </client-spec>`. Usage is in
the :doc:`Python guide </python>`. Paths are relative to ``client/python/``.

Services and Declarations
-------------------------

Every service is built at connect from ``GetServices``, by ``create_service``. The client then has
the members of the server it connects to, including those another mod adds to a shipped class. It
takes each method, static method and property from its group in the ``Services`` message. One walk
of each service's groups lists its members, and the deprecation pass, the class hierarchy and the
builders read that list. Each client has its own classes, in its ``Types``, so a static method is a
closure over its client.

* A connect registers the types of every service, then builds the services. The types come first as
  a procedure can use a type from any service. A parameter's default value can also be an
  enumeration value, which cannot be decoded until that enumeration is registered.
* The client clears the type identifiers from the ``Type`` messages in ``GetServices``. It names a
  type by its service and name, and keys its types on the ``Type`` messages it builds from them.
* ``clientgen`` and ``python.tmpl`` in ``krpctools`` generate a module per service. Its
  enumerations, structures and exceptions are real classes, and its classes and services are
  declarations whose members raise ``TypeError``. ``clientgen`` runs the client without the modules.
* The modules of the core's services are in ``krpc/services/``, and those of the KSP services in
  ``krpc/ksp/``. The paths match the planned split into a base package and a package per game, so
  the split changes no import. ``import krpc`` imports no module.
* A module registers its enumerations, structures and exceptions in ``krpc/declarations.py`` on
  import. A later registration replaces an earlier one.
* At connect, a client uses a generated class where the server's definition matches: an enumeration
  on its names and values, a structure on its field names in order, an exception on its name and
  the builtin it derives from. These classes hold no client, so every client shares them. A
  generated class is never changed to fit a server, as every client shares it.
* The connection type picks the module of each service it declares, from the ``<Service>Connection``
  bases in its MRO, and the first wins. Any other service takes the registered classes. A module
  generated for a newer server then applies only to the connections typed with it.
* Otherwise the client builds its own class. A value of the module's enumeration converts to the
  built one by its number, as the other clients send it, since a client and a server of different
  releases are not supported. A structure decodes using the field types the server declares in
  either case. ``except`` compares exception classes by identity, so only a shared exception class
  catches a server error.
* A built class does not derive from its declaration, which would show members a server lacks.
  ``DeclaredClass``, the metaclass of a declaration, compares the service and class names for
  ``isinstance`` and ``issubclass``.
* A class, generated or built, derives from its base class. The client builds each base before
  the classes derived from it, whatever service holds it.
* Python has no declaration merging, so a module cannot add its service to ``Connection``. It
  declares ``<Service>Connection``, a subclass of ``Connection`` with the service as an attribute. A
  program combines them, and ``connect[T]`` builds the connection as ``T``.
  ``krpc.ksp.KSPConnection`` combines the core and KSP services.
* ``Connection`` declares no service, only a ``__getattr__`` returning ``Any`` for type checkers.
  The core services, ``KRPC`` and ``StdLib``, have connection types like the others, so a module
  generated for a newer server replaces them the same way. A program with a connection type that
  lacks a service then type checks, and a misspelled service is not reported.
* The client's own calls to ``KRPC`` go through ``Connection._krpc``, a property typed with the
  shipped declaration.
* ``connect`` with no connection type connects with ``KSPConnection``, so a program written for KSP
  type checks with no connection type. It imports ``krpc.ksp`` on the first connect, which keeps
  ``import krpc`` free of generated modules.

Call Forms
----------

``add_stream`` and ``get_call`` take a lambda or a ``def`` that is one remote procedure call, and
send it as that call, with nothing compiled. ``krpc/callforms.py`` recognizes three shapes:

* ``lambda: flight.mean_altitude``, a property read from a captured name. The name can be followed
  by attributes the client holds, such as a service of a captured connection.
* ``lambda: vessel.position(frame)``, a method call whose arguments are names, constants and
  attributes the client holds, such as an enumeration value.
* A ``def`` whose body is one assignment to a property, which is the setter. Its one parameter, if
  it has one, is the value, passed after the ``def``.

The ``getattr`` form was the only way to name a property, and reads oddly. A lambda compiled into
a server side function cost a round trip per node and an interpreter on each update, and shared no
stream with an identical call. Recognizing the lambda gives it the cost of the ``getattr`` form.
Captured names are read once, when the call is built, as a compiled function reads them.

Any other function stays a compiled function. ``lambda: vessel.flight().mean_altitude`` makes two
calls, so it keeps running ``flight()`` on each update. Remote properties and methods are
descriptors, and the recognizer reads only attributes that are not, so recognizing a function
never makes a remote procedure call. The
recognized shape is cached per code object, as finding it parses the function's source file.

Server Side Functions
---------------------

``compile``, ``run``, ``add_stream`` and ``add_event`` take a Python function.
``krpc/functioncompiler.py`` and ``krpc/functionstatements.py`` compile its source, read with
``inspect`` and ``ast``, into a ``KRPC.Expression``.

A function passed directly to ``run`` or ``add_stream`` compiles on every call, as a cached function
would keep the values it first captured.

* ``isinstance`` narrows a name in the regions a type checker narrows it in most often: branches,
  conditional expressions and the operands of ``and`` and ``or``. A class pattern narrows the
  subject in its case. It takes no sub-patterns, as a service class has no ``__match_args__``
  and a keyword pattern would read a property in each case it tests. A narrowed read is a checked
  ``Cast``. The compiler finds the regions from the syntax tree without following the flow of
  values. So a name the test or the region assigns is not narrowed, and neither is an early exit.
* A local function compiles at its definition, or at its first call when it reads a variable
  assigned after it. Either way its body takes the narrowing around its definition, as the region
  cannot assign the name, and never the narrowing at a call.

Deprecated Members
------------------

A warning fires where a program reads a member, which keeps the cost off other members and off the
values the client decodes:

* A deprecated enumeration value or structure field is a descriptor on the class, in place of the
  member or the ``namedtuple`` field getter. The client's encoder and decoder read neither by name,
  so a value from the server gives no warning. A generated module sets these on its own classes.
* A deprecated class, enumeration, structure or exception is a descriptor on the service class, in
  place of the type.
* A member a deprecated class inherits is a descriptor on that class. Read through that class, it
  gives the member wrapped to warn. Read through a class below it, it gives the member the
  deprecated class inherits, so a call, a ``get_call`` and a call template warn alike.

A read is the use that warns for a structure field, as the decoder and a program build a structure
through one constructor.

The generated modules take the ``deprecated`` decorator from ``krpc.types``. A type checker sees the
one in ``typing_extensions``. At run time it only records the message, as the built service warns,
and the client depends on no typing package.

Ownership
---------

Services, objects and streams hold the ``Connection`` strongly. Letting go of them closes nothing:

.. code-block:: python

   def active_vessel():
       conn = krpc.connect()
       return conn.space_center.active_vessel
       # The connection stays open after conn is dropped

References
^^^^^^^^^^

The client holds its ``Transport``, ``Session``, ``StreamManager``, ``Types`` registry and
services.

The objects the program keeps also hold the client. A ``Service``, ``Object`` or ``StreamImpl``
holds the ``Connection``, and a ``Stream`` holds its ``StreamImpl``.

The threads keep the connection alive. The reader and dispatcher threads hold the ``Session``, which
holds the ``StreamManager``, which holds the ``Connection``. An unclosed connection is therefore
never collected. The threads end on a close or a connection failure.

The stream manager holds each open ``StreamImpl`` strongly, so a stream outlives its handles and its
callbacks keep running. It holds every registered ``StreamImpl`` weakly, which keeps nothing alive.
Each ``StreamImpl`` also holds the ``StreamManager``.

The collector frees these cycles once the threads end. A callback holding its own stream or the
client needs no special handling.

Lifetime
^^^^^^^^

* The connection closes on ``close()``, at the end of a ``with`` block, when the server or the
  socket fails, or at process exit. Process exit sends no ``disconnect``, as the operating system
  closes the socket.
* After ``close()``, the client and its objects stay valid. Calls raise ``ConnectionError``, and
  streams and events end. A second ``close()`` has no further effect.
* Lifetime is explicit. ``Connection``, objects, ``Stream`` and ``Event`` have no finalizer. An
  object is an id and a client, and sends no release to the server.
* ``Stream`` and ``Event`` are handles to one ``StreamImpl``, which runs until a ``remove()``
  through any handle, a server ending or the close. Both are context managers, whose exit calls
  ``remove()``. An exception from ``remove()`` is dropped when the block raised one.

Threads
-------

The threads follow the :doc:`shared design </client-design>`, and are named
``krpc-reader`` and ``krpc-dispatcher``.

* Calls and waits block the calling thread.
* A ``KeyboardInterrupt`` in a call abandons its slot.
* A value is decoded once, and every read and callback shares that object.
* A ``BaseException`` from an end callback, such as ``KeyboardInterrupt``, is raised once the close
  finishes.
* On the dispatcher thread, every callback exception goes to ``threading.excepthook``.
* During a close, another thread can hold a stream's condition. A ``krpc-waker`` thread then wakes
  the threads waiting on it, once the condition is free.

Transports
----------

``Transport`` holds the socket and the message framing. ``TCPIPTransport`` and
``LocalTransport``, a unix domain socket, derive from it and differ only in ``_open``. There are no
WebSockets or serial transports. Windows CPython has no
``socket.AF_UNIX``, so ``krpc/winsock.py`` opens that socket through Winsock directly.

``timeout`` bounds a TCP/IP connect only. ``handshake_timeout`` covers the whole handshake response.
``stall_timeout`` runs from the last byte received, while a message is part way through arriving.

Mapping the Spec to Python
--------------------------

.. list-table::
   :header-rows: 1

   * - Spec
     - Python
   * - Closing a connection
     - ``Connection.close()``, or the end of a ``with`` block
   * - Remote error, and the connection, stream and encoding errors
     - ``RemoteError``, a ``RuntimeError``, and ``ConnectionError``, ``StreamError``,
       ``EncodingError`` deriving it, in ``krpc.error``. ``ConnectionError`` shadows the builtin,
       so every client has one name for it. A program meets it only through ``krpc``
   * - Server error with no mapped type
     - ``krpc.error.ServerError``, the base of each exception class a service declares
   * - Server exception with a mapped type
     - A class on the service, whose only base is the builtin in ``types.NATIVE_EXCEPTIONS``.
       The function compiler finds the server exception from the class, so each keeps its own
   * - Argument error
     - ``ValueError``, or ``TypeError`` for a value of the wrong type
   * - Null object, nullable value
     - ``None``
   * - Member names
     - ``snake_case``, with ``_`` appended to a Python keyword, a parameter named ``self`` or
       ``cls``, an enumeration value named ``mro`` and a service named as a member of the
       connection, as in ``conn.close_``. A type named as a keyword or as the module's
       ``<Service>Connection`` takes one too, as in ``None_``
   * - Waiting
     - ``threading.Condition``, held by the caller of ``wait``
   * - Interrupting a blocked thread
     - Unsupported, as only the main thread can be interrupted, by ``KeyboardInterrupt``
   * - Flags enumeration
     - A ``RemoteFlags``, an ``enum.Flag``. A ``Flag`` reads a negative number as a complement, so the decoder rejects one
