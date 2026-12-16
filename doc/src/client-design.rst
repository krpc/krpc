Client Design
=============

How the kRPC clients are built, and why. If you are writing a client, these pages are a starting
point for your own design. The behavior a client must have is in the :doc:`client specification
</client-spec>`, and the conformance tests enforce it.

This page covers the design the clients share. Each client's page covers its own decisions, and
lists where it departs from this page.

A client's departures from the specification, and the reason for each, are in two files under
``client/<client>/conformance/``. ``unsupported.txt`` lists what the language cannot do, and
``expected-failures.txt`` lists known failures.

Clients
-------

.. list-table::
   :header-rows: 1

   * - Client
     - Concurrency
     - Streams and events
     - Service stubs
   * - :doc:`Python <client-design/python>`
     - Threaded
     - Yes
     - Dynamic, with generated declarations
   * - :doc:`C# <client-design/csharp>`
     - Threaded
     - Yes
     - Pre-generated
   * - :doc:`C++ <client-design/cpp>`
     - Threaded
     - Yes
     - Pre-generated
   * - :doc:`C-nano <client-design/cnano>`
     - Single
     - No
     - Pre-generated
   * - :doc:`Java <client-design/java>`
     - Threaded
     - Yes
     - Pre-generated
   * - :doc:`Lua <client-design/lua>`
     - Single
     - No
     - Dynamic
   * - :doc:`JavaScript <client-design/js>`
     - Single, with calls in flight at once
     - Yes
     - Dynamic, with generated declarations
   * - :doc:`Go <client-design/go>`
     - Goroutines, with calls in flight at once
     - Yes
     - Pre-generated
   * - :doc:`Rust <client-design/rust>`
     - Threaded, with an async API
     - Yes
     - Pre-generated

Names
-----

The base class of each kind of generated type is named ``Remote<Kind>``: ``RemoteObject``,
``RemoteEnum``, ``RemoteFlags``, ``RemoteStruct`` and ``RemoteService``. A client keeps its
language's own form where it has one, such as an enum and a struct in C++ and C#, and a
``NamedTuple`` for a Python structure.

.. _client-design-protocol-messages:

Protocol Messages
-----------------

The API a program uses names none of the protocol's messages, the types generated from
``krpc.proto``. A program then depends on the client alone, and a major release of a protobuf
runtime leaves the client's API as it is. A connection error carries its status and reason as
strings or as enumerations of the client. C-nano is the exception, as its
:doc:`design page <client-design/cnano>` describes.

A call form returns a ``Call`` or a ``CallTemplate`` of the client, each a ``Procedure``.
``Expression.Call`` takes a ``Procedure``, which has no accessors. The C++ ``Call<T>`` also
carries its result type.

``KRPC.Services`` gives user code the service definitions as structures of the ``KRPC`` service.
``KRPC.GetServices`` returns the same definitions as the bytes of a ``Services`` message. It is
internal, as a client needs the layout of the structures before it can decode them.

The generated stubs call a runtime API that names messages, such as the encoder and the function
that invokes a procedure. It is public, as the stubs are in another package or assembly, and it is
outside the client's compatibility guarantee. C# marks it with ``[EditorBrowsable(Never)]``, and
every client says so in its doc comments. The API reference leaves it out.

.. _client-design-name-case:

Case Conversion
^^^^^^^^^^^^^^^

Each client converts the names in a service definition to its own case. Every client splits a name
into words by the same rules, so ``UInt64ToString`` is ``uint64_to_string`` in Python and
``uint64ToString`` in Java. The test vectors are in ``client/conformance/names.json``. Clients that
build their services at run time test them through the conformance suite, and the generators test
them in their own unit tests.

A name is split at each ``_`` into parts, and each part is converted on its own. The
:ref:`identifier rules <service-api-identifiers>` keep every name in a service definition ASCII,
with no ``_``, but a client still converts a name that has one.

A part is split into words from left to right. At each position, the first of these rules that
matches gives the next word:

.. list-table::
   :header-rows: 1

   * - Rule
     - Matches
     - Examples
   * - 1. Compound word
     - A compound word, not followed by a lower case letter
     - ``UInt`` 64, Max ``FoV``
   * - 2. Plural acronym
     - Two or more capitals and an ``s``, not followed by a lower case letter
     - ``EVAs``, ``IDs``
   * - 3. Acronym
     - The longest run of capitals not followed by a lower case letter
     - ``RCS`` Thrust, Mean Anomaly At ``UT``, ``DEFAULT``
   * - 4. Word
     - An optional capital, then lower case letters
     - ``Active`` ``Vessel``, ``reset`` PID
   * - 5. Number
     - Digits, and the acronym after them by rule 3 or the lower case letters after them
     - ``32`` To String, Vector ``3D``, ``3rd`` Party
   * - 6. Other
     - Any other character
     -

Rules 1 to 4 also take the digits after the word and the lower case letters after the digits,
unless an acronym follows the digits: ``UInt64``, ``UTF8`` String, ``Atan2``, ``Int32s``,
``Get3rd`` Party. Rule 3 ends a run of capitals before its last capital when a lower case letter
follows, as that capital starts the next word: ``RCSThrust`` is ``RCS`` and ``Thrust``.

The compound words are ``UInt``, ``ULong``, ``SInt`` and ``FoV``. Each is written with more than one
capital, and the other rules would split it. Every client holds the same list.

As a regular expression, tried at each position in turn, where ``D`` stands for the digits a word
takes, ``(?:[0-9]+(?![0-9])(?![A-Z]+(?![a-z]))[a-z]*)?``:

.. code-block:: none

   (?:UInt|ULong|SInt|FoV)(?![a-z])D
   |[A-Z]{2,}s(?![a-z])D
   |[A-Z]+(?![a-z])D
   |[A-Z]?[a-z]+D
   |[0-9]+(?:[A-Z]+(?![a-z])|[a-z]+)?
   |.

Each case is built from the words:

.. list-table::
   :header-rows: 1

   * - Case
     - From the words
     - ``UInt64ToString``, ``RCSThrust``, ``EVAs``
     - Parts joined by
   * - snake
     - Lower case, joined by ``_``
     - ``uint64_to_string``, ``rcs_thrust``, ``evas``
     - ``__``
   * - UPPER_SNAKE
     - Upper case, joined by ``_``
     - ``UINT64_TO_STRING``, ``RCS_THRUST``, ``EVAS``
     - ``__``
   * - lowerCamel
     - The first word lower case, the others as written
     - ``uint64ToString``, ``rcsThrust``, ``evas``
     - ``_``
   * - UpperCamel
     - The name unchanged
     - ``UInt64ToString``, ``RCSThrust``, ``EVAs``
     - ``_``
   * - lower
     - The name lower case, with no words
     - ``uint64tostring``, ``rcsthrust``, ``evas``
     - ``_``
   * - UPPER
     - The name upper case, with no words
     - ``UINT64TOSTRING``, ``RCSTHRUST``, ``EVAS``
     - ``_``

A conversion only changes case and inserts separators. Two names that convert to one client name
then differ only in case, and the server's :ref:`case-insensitive name rules
<service-api-identifiers>` keep them apart.

lowerCamel keeps acronyms after the first word in capitals, as in ``meanAnomalyAtUT``, so it stays
close to the C# name. A property accessor is ``get`` or ``set`` and the UpperCamel name, as in
``getRCSThrust``.

A name that would clash with a keyword of the language, a member the client's objects already have,
or a name the generated code declares beside it, takes a trailing ``_``. JavaScript names a member
``toString`` as ``toString_``, and Python a service ``Close`` as ``conn.close_``.

A C-nano macro joins its names with ``_``, as in ``KRPC_SPACECENTER_SASMODE_STABILITYASSIST``, so it
upper cases each name with no words. Splitting them would make enumeration ``FooBar`` value ``Baz``
and enumeration ``Foo`` value ``BarBaz`` one macro. A service named as a prefix of the library's
macros, such as ``Error``, takes the trailing ``_``, as in ``KRPC_ERROR__<ENUM>_<VALUE>``.

The case of each name in each client:

.. list-table::
   :header-rows: 1

   * - Name
     - C#
     - C++
     - C-nano
     - Java
     - Python
     - Lua
     - JavaScript
     - Go
     - Rust
   * - Service
     - UpperCamel
     - UpperCamel, snake header
     - UpperCamel, snake header
     - UpperCamel
     - snake attribute, lower module
     - snake
     - lowerCamel
     - UpperCamel ``Service`` type, lower package
     - UpperCamel, snake module
   * - Type
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel, an acronym as a word (``Krpc``)
   * - Procedure or method
     - UpperCamel
     - snake
     - UpperCamel
     - lowerCamel
     - snake
     - snake
     - lowerCamel
     - UpperCamel
     - snake
   * - Property
     - UpperCamel
     - snake, and ``set_`` and snake
     - UpperCamel, and ``set_`` and UpperCamel
     - Accessors
     - snake
     - snake
     - Accessors
     - UpperCamel, and ``Set`` and UpperCamel
     - snake, and ``set_`` and snake
   * - Enumeration value
     - UpperCamel
     - snake
     - UPPER, in a macro
     - UPPER_SNAKE
     - snake
     - snake
     - lowerCamel
     - UpperCamel, after the enumeration's name
     - UpperCamel, and UPPER_SNAKE for flags
   * - Structure field
     - UpperCamel, and lowerCamel constructor parameter
     - snake
     - snake
     - lowerCamel, and ``get`` and UpperCamel
     - snake
     - snake
     - lowerCamel
     - UpperCamel
     - snake
   * - Parameter
     - As written
     - snake
     - As written
     - lowerCamel
     - snake
     - snake
     - lowerCamel
     - lowerCamel
     - snake
   * - Exception
     - UpperCamel
     - UpperCamel
     - UPPER, in a macro
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel
     - UpperCamel, ``Exception`` as ``Error``

Stream and Call Forms
---------------------

A program adding a stream needs to name a remote procedure without calling it. The same applies when
it gets a call as a value, such as to use in an expression. The clients do this in two ways:

* Python, C#, Java and JavaScript have one method for each purpose, ``add_stream`` and
  ``get_call`` or their equivalents. It takes any property or method, and works out the procedure
  at run time. Lua has only ``get_call``, as it has no streams. Python's, C#'s and JavaScript's take
  a lambda of the call.
* C++, C-nano and Go cannot look up a method at run time. Their generated stubs instead have an
  extra function for each procedure. C++ adds one ending in ``_call``, which returns a typed
  ``Call<T>`` whose ``stream()`` adds the stream. C-nano has no streams, so its ``_call`` builds
  the message alone. Go adds one ending in ``Call``, which ``krpc.AddStream`` takes.
* Rust cannot look up a method either. Its stubs add a ``_call`` form of each member, as Go does.
  It returns the call, which async code awaits, whose ``stream()`` adds a stream, and which a
  server side function takes.

For the ``MeanAltitude`` property of a ``Flight`` object:

.. list-table::
   :header-rows: 1

   * - Client
     - Stream
     - Procedure call
   * - Python
     - ``conn.add_stream(lambda: flight.mean_altitude)``
     - ``conn.get_call(lambda: flight.mean_altitude)``
   * - C#
     - ``connection.AddStream (() => flight.MeanAltitude)``
     - ``Connection.GetCall (() => flight.MeanAltitude)``
   * - C++
     - ``flight.mean_altitude_call().stream()``
     - ``flight.mean_altitude_call()``
   * - C-nano
     - None
     - ``krpc_SpaceCenter_Flight_MeanAltitude_call(&call, flight)``
   * - Java
     - ``connection.addStream(flight, "getMeanAltitude")``
     - ``connection.getCall(flight, "getMeanAltitude")``
   * - Lua
     - None
     - ``conn:get_call(flight.get_mean_altitude, flight)``
   * - JavaScript
     - ``conn.addStream(() => flight.getMeanAltitude())``
     - ``conn.getCall(() => flight.getMeanAltitude())``
   * - Go
     - ``krpc.AddStream(ctx, flight.MeanAltitudeCall())``
     - ``flight.MeanAltitudeCall()``
   * - Rust
     - ``flight.mean_altitude_call().stream()``
     - ``flight.mean_altitude_call()``

A setter is called through its property in each client, except C#, whose expression trees cannot
assign. C# names the property and the value with ``Connection.GetSetCall (() => control.Pitch,
0.1f)``, and streams it with ``connection.AddSetStream (() => control.Pitch, 0.1f)``.

In Python, C#, Java and JavaScript, the stream runs on the connection the method is called on,
whichever connection the object came from. In C++ and Rust, it runs on the object's client, or
for a static method the client passed to it. Go's runs on the call's connection, which works the
same way.

Call Templates
--------------

A call template names a procedure through its class or service, with no instance and no
arguments. ``Expression.CallWithArguments`` supplies every argument, so a function over the
elements of a collection needs no element to build its call from. ``CallWithArguments`` throws
an exception for a call that carries arguments, so each argument has one source. A template is
built on the client, with no remote procedure call.

Each client takes the form of its procedure call, with the class in place of the object, except
JavaScript, whose design page gives the reason. A client
without a lookup at run time generates a function per member, as for the procedure call. For the
``HasFuel`` property of an ``Engine``:

.. list-table::
   :header-rows: 1

   * - Client
     - Call template
   * - Python
     - ``conn.get_call_template(getattr, Engine, "has_fuel")``
   * - C#
     - ``Connection.GetCallTemplate ((Engine x) => x.HasFuel)``
   * - C++
     - ``Engine::has_fuel_call_template()``
   * - C-nano
     - ``krpc_SpaceCenter_Engine_HasFuel_call_template(&call)``
   * - Java
     - ``connection.getCallTemplate(Engine.class, "getHasFuel")``
   * - Lua
     - ``conn:get_call_template(Engine.get_has_fuel)``
   * - JavaScript
     - ``conn.getCallTemplate(Engine.prototype.getHasFuel)``
   * - Go
     - ``spacecenter.EngineHasFuelCallTemplate()``
   * - Rust
     - ``Engine::has_fuel_call_template()``

A setter takes the same form in each client, except C#, whose design page gives the reason. A
template is a separate function from the procedure call. A static method has no object to leave
out, so a procedure call with its arguments missing could not be told from a template.

Python, Lua and JavaScript also convert a member passed where a call is expected, such as
``Engine.has_fuel`` in Python, to its call template. The conversion happens in the encoder, so
reading the member from its class still gives the member. A Python property stands for its getter.
The other clients have no value that names a member: a C# instance member needs an object, and a
Java method reference and a C++ member pointer carry no name.

Static Methods
--------------

A static method takes its connection from one place, the one its language gives a class:

* In Python, Lua and JavaScript a class is a value. Each connection builds its own, and a static
  method runs on the connection of the service the class is reached through.
* In C#, Java, C++ and Rust a class is a type. The connection is the static method's first
  argument. In C-nano, every function takes the connection first.
* In Go a static method is a function of the service's package, named after its class, such as
  ``OrbitReferencePlaneDirection``. It takes the connection after the context.

A stream or call of a static method never takes the connection a second time. In C# and Java, a
stream runs on the connection its ``AddStream`` is called on, and the connection named in the call
is not used. A ``Call`` in C# and Java holds no connection.

C#, Java, C++ and Go also generate ``Bind`` on each class with static methods, ``Bind<Class>`` in
Go. It returns a ``Bound`` object, a ``<Class>Bound`` in Go, holding the connection, with each
static method minus that parameter. It is the counterpart
of ``conn.krpc.Expression`` in Python, and shortens an expression tree that passes the connection
at every node. The ``Bound`` methods carry the RPC attribute of the static method, so a C# lambda
or a Java ``addStream`` takes them as it takes a service's methods. A C++ ``Bound`` is a shorthand
for the calls that build large expression trees. It has no ``_call`` or ``_call_template`` forms,
which stay on the static method. Rust's ``bind`` returns a ``<Class>Bound`` type, with the
``_call`` forms.

.. _client-design-class-hierarchies:

Class Hierarchies
-----------------

A class names its base class in the ``base`` field of its definition. The base can belong to
another service. Each class also has a procedure for every instance member it inherits, such as
``Circle_get_Name`` for the ``Name`` property ``Circle`` inherits from ``Shape``. An extension
member of a base, added from outside the base's service, has a procedure of the base alone.

* Python, C#, C++, Java, Lua and JavaScript derive each class from its base. In Go a class
  embeds its base, and in Rust a class wraps its base with a ``Deref`` to it. A class leaves out
  the members its bases declare, so an inherited member calls the procedure of the class that
  declares it. A member matches by name, as a service cannot
  override or hide a member of a base.
* C-nano has no classes, so it keeps a function for every procedure. A function of a base class
  takes an object of a derived class, as an object is its id. The HTTP gateway does the same with
  its paths. Their API pages list every function or path, and mark each one a class has for an
  inherited member, so the pages show the hierarchy.
* Python, Lua and JavaScript ignore a base that no service defines, and the class keeps every
  member. ``clientgen`` reports such a base as an error, as the stubs would give its objects the
  wrong class.
* A static method belongs to the class that declares it, and calls that class's procedure. Its
  name differs from those of the static methods of the bases, which the scanner checks.
* A member a deprecated class inherits warns as a member of that class. Python, Lua and
  JavaScript wrap it in the derived class. In C#, C++, Java, Go and Rust the member is the base's, so
  only a use of the class's name warns. C-nano warns from the function the class has for it.
* An object returned as its base class equals the object returned as its own class.
* An object returned as its base class is an object of its own class, as
  :ref:`communication-protocol-proxy-objects` describes. A client finds the class by its ids: Python,
  Lua and JavaScript in the service definitions, C# in the attributes of its generated classes,
  Java through a ``ServiceLoader`` index, C++ in a registry its generated headers fill, Go in a
  registry its generated packages fill, and Rust in an ``inventory`` registry its stubs fill.
  C-nano has no classes, and reads the ids without using them. A class that does not derive from
  the declared class is an error, as it shows a fault in the server or the client.
* A client skips a field of the ``Object`` message it does not know, so a later server can add
  one.
* A server side function in Python, C# or JavaScript casts a captured object to the class the
  client holds it as. The server types a ``ConstantObject`` by the object's own class, which can
  differ. A test of an unrelated class is then false, as it is on the client.
* A C++ or Go object is a value of its declared class, and keeps its own class.
  ``krpc::is_a`` tests it, and ``krpc::cast`` converts the object to a derived class, as Go's
  ``krpc.As`` does.
* ``Bound`` holds the static methods of its class. In C# and C++ it hides the base's ``Bound``, as
  a static method belongs to the class that declares it. In Java it extends the ``Bound`` of the
  nearest base that has one, as the :doc:`Java page <client-design/java>` describes.

The procedures for inherited members keep a client that does not read ``base`` working. They also
keep a base added to a service later from breaking the stubs generated before it.

Errors
------

The :doc:`specification </client-spec/errors>` gives the kinds of error and the situations that
raise each. The clients name them alike:

.. list-table::
   :header-rows: 1

   * - Error
     - Raised for
   * - ``RemoteError``
     - Never raised itself. The base of the others
   * - ``ConnectionError``
     - The connection error
   * - ``ServerError``
     - The server error, when the language has no type for the exception
   * - ``StreamError``
     - The stream error
   * - ``EncodingError``
     - The encoding error
   * - ``CompilationError``
     - Code that does not compile into a server side function, in Python, C# and JavaScript

C++ uses these names in ``krpc::``. C# and Java end each with ``Exception`` in place of ``Error``,
as their conventions do. Lua has no ``StreamError``, as it has no streams. C-nano returns a code
per kind. In Go, ``RemoteError`` is an interface the other errors implement, and a program matches
each with ``errors.As``. Rust returns one ``Error`` enum, with a variant per kind, such as
``Error::Stream``, and ``Error::is_remote`` in place of the base.

* **The base follows the generated bases.** ``RemoteError`` is named as ``RemoteObject`` and
  ``RemoteService`` are. A program catches every error of the client's own with it.
* **The server error is named for where it comes from.** A server error reaches the program through
  a call, a stream or an event, so a name for one of them would mislead. It can still be the
  program's mistake, such as ``KRPC.ArgumentException``.
* **A mapped server exception derives only the language's own type.** It is caught as the same
  failure in local code would be. Deriving ``ServerError`` as well would take multiple inheritance
  in Python and C++, which C# and Java lack. A program that handles every error uses the language's
  catch-all.
* **The client raises the generated class of a mapped exception.** A ``catch`` of the class or of
  the native type matches it, and the class tells apart the exceptions that share a native type.
  C++ generates an alias of the native type in place of a class. A mapped exception with no native
  type in a language is a generated class deriving ``ServerError``.
* **Misuse is the language's own error.** An argument the client rejects raises the language's
  argument error. A call in a state the client rejects raises its state error, such as Python's
  ``TypeError`` for calling a declaration. Neither derives ``RemoteError``, as nothing remote has
  failed.

Deprecation
-----------

Each client signals the use of a deprecated member with the language's own mechanism:

.. list-table::
   :header-rows: 1

   * - Client
     - Signal
     - Kinds with no signal
   * - Python
     - ``DeprecationWarning`` at run time, and ``@deprecated`` for type checkers
     -
   * - C#
     - ``[Obsolete]``
     - A member a deprecated class inherits, which only the class's name signals
   * - C++
     - ``[[deprecated]]``
     - A member a deprecated class inherits, which only the class's name signals
   * - C-nano
     - ``KRPC_DEPRECATED``
     - Services and exceptions, which have no C type
   * - Java
     - ``@Deprecated``, which holds no reason
     - Streams and calls, which name their method in a string, and a member a deprecated class
       inherits
   * - Lua
     - A warning on standard error, once per member on a connection
     - Exceptions, which have no Lua type, and structure fields
   * - JavaScript
     - A ``DeprecationWarning`` in Node.js, or a console warning, once per member on a connection,
       and ``@deprecated`` for editors
     -
   * - Go
     - A ``Deprecated:`` paragraph in the doc comment, which ``gopls`` and ``staticcheck`` report
     - A member a deprecated class inherits, which only the class's name signals
   * - Rust
     - ``#[deprecated]``
     -

A stream, and the call a server side function makes, use a procedure too. Python, Lua and
JavaScript warn when the client builds the call or its call template. In C++, C-nano and Rust, the
extra functions of a member, such as ``_call``, carry the attribute, and in Go the ``Call``
and ``CallTemplate`` functions carry the ``Deprecated:`` paragraph. In C#, the lambda that names the
procedure warns.

A member of a deprecated service, class, enumeration or structure is deprecated. A member with no
reason of its own takes the reason of its nearest deprecated container. A member a deprecated class
inherits warns as :ref:`client-design-class-hierarchies` describes. ``clientgen`` and the Python,
Lua and JavaScript clients apply this to their copy of the definitions when they read them. The protocol and ``docgen`` keep the attributes as declared, so the API reference has one
notice per page.

Each accessor of a property carries its own deprecation, as the server reports it. A client with a
function per accessor marks each function. C# marks the property where both accessors share the
deprecation, and each deprecated ``get`` or ``set`` otherwise. The JavaScript modules split the
property into ``get`` and ``set`` declarations where the accessors differ.

A deprecated service is marked too: the C# extension method and service class, the C++, Java,
Python and Rust service class, and the Go ``Service`` type and ``New`` function. The Python and Lua clients keep it out of the client's attributes, so
that reading it reaches the attribute-miss hook, which warns. In JavaScript it is a getter on the
connection, which warns.

Generated C++ and C-nano code uses the deprecated declarations it makes, so each header suppresses
the warning around its own contents. The suppression goes by the location of the use, so a use in a
program still warns.

Single-Threaded Clients
-----------------------

A call writes its request, then reads until the response with its id. Only a call reads the socket.
These clients have no streams or events, as a stream update needs a thread to read it between calls.

The read loop skips a message case it does not know, and fails the call on a ``disconnect``. Lua and
C-nano treat any other message as a protocol error, including a ``stream_update``.

JavaScript also runs on one thread, but the socket's ``message`` event reads each message, so
several calls can wait at once and stream updates arrive between calls. The :doc:`JavaScript page
<client-design/js>` covers it. The Rust client reads in a tokio task of its own, as the :doc:`Rust
page <client-design/rust>` describes.

Threaded Clients
----------------

Python, C#, C++ and Java share this design. A connection is one socket, and each call writes a
request to it. The server sends three kinds of message back on the same socket:

* A **response** answers one request, and carries the id of that request.
* A **stream update** carries new values for the connection's streams. A **stream** is a call the
  server repeats, so an update can arrive at any time, including between calls.
* A **disconnect** ends the connection, and carries the reason.

A program can also add **callbacks**, which are functions that run on each new value of a stream.
Each connection therefore runs two background threads, the **reader thread** and the **dispatcher
thread**.

Go has the reader as a goroutine, which matches responses to calls by id while several goroutines
wait. It has no callbacks, so it has no dispatcher. The :doc:`Go page <client-design/go>` covers it.

Layers
^^^^^^

These clients divide their work into the same parts, with a class for each:

.. list-table::
   :header-rows: 1

   * - Layer
     - Work
     - Class
   * - Entry point
     - The object the program makes calls through
     - ``Connection``
   * - Transport
     - Owns the socket, and sends and receives the messages on it, each prefixed with its length
     - ``Transport``, with ``TCPIPTransport`` and ``LocalTransport`` deriving from it to open the
       socket
   * - Session
     - Matches responses to calls, chooses the thread that reads, and owns the threads and the close
     - ``Session``
   * - Stream manager
     - Holds the connection's streams, and applies stream updates to them
     - ``StreamManager``
   * - Stream
     - Holds one stream's latest value, callbacks and condition
     - ``StreamImpl``
   * - Handles
     - The objects the program holds for a stream
     - ``Stream``, ``Event``

Threads
^^^^^^^

One thread at a time reads the socket. This job is the **reader role**, and each thread below can
hold it. The **role's holder** reads each message and handles it, whichever call or stream it is
for. A response to another thread's call goes to that call, and wakes its thread.

.. list-table::
   :header-rows: 1

   * - Thread
     - Work
   * - Caller
     - A program thread making a call. It writes its request and waits for the response, taking the
       role when no other thread holds it
   * - Reader thread
     - Takes the role and reads while streams are open and no call is waiting for a response
   * - Dispatcher thread
     - Runs callbacks, wakes threads waiting on a stream, and makes the writes queued by the role's
       holder

This model has three aims. A call from a single thread stays fast, as it hands off to no other
thread. Stream updates keep arriving between calls. A callback can make calls and take its time, as
the thread running it does not need to keep reading the socket.

Four rules shape how these threads work together:

* **Callers read their own responses.** This is faster than a hand-off to the reader thread.
* **The reader thread waits for data without the role.** A caller then never queues behind it. With
  no streams open, the reader thread sleeps and the socket has no reader between calls. The next
  call finds any ``disconnect`` that arrived.
* **A thread handling a message makes no writes.** It queues them for the dispatcher thread. A
  caller holds the write lock for a whole write, which blocks while the send buffer is full. A
  thread waiting on that lock would stop reading the server's messages.
* **The role's holder runs no user code, and takes no lock user code can hold.** A call made from a
  callback waits for the role's holder to read its response. If the holder ran that callback, the
  call would never finish.

Calls
^^^^^

Each call has a **pending slot**, which is the record of a call waiting for its response. The
session keeps the slots by request id:

1. The caller adds its slot, before the write, so a response arriving at once finds it.
2. The caller writes its request. The write lock is held for one whole message, so messages from
   different threads never interleave.
3. The caller waits, holding no lock, so other threads can make calls. The role's holder puts the
   response in the slot.

A caller that stops waiting, such as on an interrupt, abandons its slot. The response is discarded
when it arrives. If the call added a stream, that stream is removed, as no handle holds it.

Stream Values
^^^^^^^^^^^^^

A program can read a stream's value, or wait for its next value using the stream's condition. A
**condition** is a lock with a way to wake the threads waiting on it. A new value takes two steps:

1. The role's holder stores the value, and queues the rest for the dispatcher thread. Messages are
   handled in the order they arrive. A returning call therefore sees values at least as new as the
   server state before it.
2. The dispatcher thread **announces** the value, which wakes the threads waiting on the condition,
   and runs the callbacks. Callbacks can therefore lag behind the stored values.

A thread holding a stream's condition reads the announced value, not the stored one. The value it
reads stays the same until it waits.

A lock can let a thread take it ahead of a waiter woken to take it back. The dispatcher thread
therefore announces a stream's next value only once the waiters the last one woke have the
condition again. Each wait sees one value.

An event is a stream of a bool, and each true value is a **firing**. The stream counts its firings,
and each event object keeps the count its last wait saw. A wait returns straight away if the event
has fired since then.

A remove or a close discards an unseen firing, so the wait raises an error. When the server ends the
stream, a wait returns an unseen firing before it raises the error.

A stream's first update can arrive straight after the response to the call that added it. A call
that adds a stream or returns an event therefore marks its slot, and the role's holder registers
the stream before it reads the next message. The first update then always finds the stream. It
stays undecoded until a handle gives the value's type.

Callbacks
^^^^^^^^^

Callbacks normally run on the dispatcher thread, one at a time. The other cases are the first run
of a new callback, and **end callbacks**, which run once when a stream ends:

.. list-table::
   :header-rows: 1

   * - Callback
     - Thread
   * - Value, event or stream update
     - Dispatcher thread
   * - First run of a callback added to a stream that has a value, and the values queued during it
     - Adding thread
   * - End callback, from a remove or a close
     - Thread calling the remove or the close
   * - End callback, from the server ending the stream or a connection failure
     - Dispatcher thread, or an adding thread during a first run
   * - End callback, added after the stream ended
     - Adding thread

Close and Failure
^^^^^^^^^^^^^^^^^

These events fail the connection:

* A read or a write fails.
* A message breaks the protocol.
* A message **stalls**, which means it stops arriving part way through.
* The server sends a ``disconnect``.

Calls waiting for a response then fail with that error, and every stream ends.

A close, from the program's ``close`` or equivalent, can run on any thread. This includes the
dispatcher thread, from a callback:

1. It sends a ``disconnect`` and closes the sending side of the socket. It skips this step if the
   write lock stays held past a fixed timeout.
2. It discards incoming data until the server closes the socket, or the same timeout passes.
3. It ends the streams, which wakes the threads waiting on them.
4. It waits for the reader and dispatcher threads to finish, except the one it runs on. It skips the
   dispatcher thread when the closing thread holds a stream's condition, as a callback can be
   waiting for that condition.

.. toctree::
   :hidden:

   client-design/python
   client-design/csharp
   client-design/cpp
   client-design/cnano
   client-design/java
   client-design/lua
   client-design/js
   client-design/go
   client-design/rust
