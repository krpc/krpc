Go Client Design
================

The internal design of the Go client. This page builds on the :doc:`shared client design
</client-design>` and the :doc:`client specification </client-spec>`. Usage is in the :doc:`Go
guide </go>`. Paths are relative to ``client/go/``.

Packages and Generated Stubs
----------------------------

The client is the module ``github.com/krpc/krpc-go``. Its root package ``krpc`` is the runtime, with
the stubs of the ``KRPC`` service. Each other service is a package of its own, named in lower case.
The ``StdLib`` service is ``stdlib``, and each KSP service is under ``ksp/``, such as
``ksp/spacecenter``. The protobuf messages are in ``internal/schema``, outside the API, so a
protobuf release changes no API of the client. A call is a ``Call`` or a ``CallTemplate``, the
types a ``Procedure`` parameter takes.

* **The module lives in a repository of its own.** A Go module is a repository path and a tag, and
  ``go get`` runs no generator. The release copies the runtime and the generated code to
  ``krpc/krpc-go``. This repository commits no generated code, and builds the packages with Bazel.
* **The KRPC service's stubs share the runtime's package.** ``krpc.New(conn)`` reads as the other
  services do, and the doc comments of ``New`` and ``Service`` name the ``KRPC`` service. The
  runtime's own names keep clear of the service's, which is why the base of the client's errors
  is ``RemoteError`` and not ``Error``, the name of a ``KRPC`` exception.
* **A type named** ``Service`` **or** ``New`` **takes a trailing underscore**, as in
  ``Service_``. The package declares both names for the service itself. The names built from a
  type, such as ``BindService``, keep the server's name.
* **A class member named** ``Object``, ``ID`` **or** ``Connection`` **takes a trailing underscore**, as
  in ``ID_``. Each class promotes those names from the ``krpc.Object`` it embeds.
* **Generation fails on a name the package cannot declare.** These are two declarations of
  one name, a class member named as the base class the class embeds, and a structure field named
  ``Equal`` or ``Compare``. An escape would break the doc links, which name the server's names. The services
  kRPC ships have none.
* **A deprecated member has a** ``Deprecated:`` **paragraph in its doc comment**, the Go
  convention. A deprecated service puts it on ``Service`` and ``New``. The compiler ignores the
  paragraph, and the ``staticcheck`` check ``SA1019`` reports a use of the member. The testee
  reports the check's messages, which the build records by running it on
  ``conformance/deprecations/uses.go``.
* **The shipped stubs are formatted as gofmt formats them.** The Bazel ``clientgen`` rule runs
  its Go output through gofmt, as a template cannot align fields as gofmt does.

Calls
-----

Every generated method takes a ``context.Context`` first and returns an ``error`` last:

.. code-block:: go

   vessel, err := spacecenter.New(conn).ActiveVessel(ctx)

* **The context bounds the wait.** A canceled or expired context returns its error at once. The
  client abandons the request's id, and discards the response when it arrives. The server still
  runs the call. A stream that an abandoned call adds is removed, on a goroutine of its own, as
  the reading goroutine makes no writes. A context that ends after the response arrives still
  gives the call its result.
* **The context of** ``Connect`` **bounds the dial and the handshake only.** The connection
  outlives it. The handshake ends at the earlier of the context's deadline and
  ``HandshakeTimeout``, as ``net.Dialer`` treats its ``Timeout``, so a program that passes
  ``context.Background()`` still has a limit.
* **A connection is safe for concurrent use.** One goroutine reads the socket and hands each
  response to the call waiting for its id, so calls from several goroutines are in flight at once.

A connection has no timeout of its own, and no ``NameContext(ctx)`` twin of each method. A timeout
on the connection would sit in a struct, which Go guidance advises against, and twins would double
the generated API.

Optional Arguments
------------------

A parameter with a default is passed as a typed functional option. The required parameters stay
positional:

.. code-block:: go

   flight, err := vessel.Flight(ctx, spacecenter.WithReferenceFrame(rf))

* **One option per parameter name in a service.** ``WithReferenceFrame`` serves every procedure with
  that parameter. A name used with two types in one service takes the procedure's name too.
* **Each procedure has its own option interface**, such as ``VesselFlightOption``, implemented by
  the options it takes. An option the procedure does not take fails to compile.
* **An option left out leaves the argument out of the call**, and the server fills in the default.
  The stubs hold no default values, so a default changed on the server needs no new stubs.
* **Adding a parameter with a default breaks no program**, as an options struct or a positional
  parameter would, unless it gives an option's name a second type in the service.
* **An option type named as an option interface takes an underscore.** The option of a parameter
  ``divisor`` is ``Divisor_Option`` in a service with a procedure ``Divisor`` that has options.
* **The doc comments list the options.** A method's comment lists its options with their
  defaults, an option interface's comment its options, and a ``With`` function's comment the
  procedures that take it. The Go package site, ``pkg.go.dev``, cannot list the
  implementations of an interface.

Values
------

* **An object** is a struct embedding ``krpc.Object``, through its base classes, which holds the
  connection that returned it and the object's id. The zero value is null. Objects compare with
  ``==`` and work as map keys. ``krpc.Object`` promotes ``IsNull``, ``String``, ``Equal`` and
  ``Compare`` to every class, so ``clientgen`` fails on an instance method or property of one of
  these names, which would hide it.
* **Equal compares ids, as the specification's equality does.** ``==`` also compares the
  connection, which no struct can leave out, and an object needs its connection for its calls.
  ``time.Time`` has an ``Equal`` for the same reason. ``Compare`` orders by id, so it agrees with
  ``Equal``, and is the ordering, as Go has no operators to overload.
* **A nullable value** is a pointer, apart from an object, whose zero value is null. A program
  writes an argument with ``new``, as in ``new(int32(5))``, so the runtime has no pointer helper.
* **A null object where the parameter, element or field cannot hold one** is a
  ``*krpc.UsageError``, before the request is sent. No other Go type can hold null there.
* **A nil slice or map** encodes as an empty collection, as Go code treats one.
* **An enumeration** is a named ``int32`` with a constant per value, such as
  ``spacecenter.VesselSituationOrbiting``. A flags enumeration combines with ``|``, ``&`` and
  ``&^``. Its generated ``String`` gives the value's name, or ``VesselSituation(42)`` for a value
  the package does not declare, as the ``stringer`` tool prints it.
* **A structure** is a Go struct with a generated ``Equal``, as ``time.Time`` has. A structure
  with a slice or map field has no ``==``. ``Equal`` compares an object field with the object's
  ``Equal``. A structure whose fields each have an order also has a generated ``Compare``. A set,
  a dictionary and a structure of another service have no order, and null orders first.
* **A tuple whose values share one type** is an array, such as ``[3]float64`` for a vector. An
  array indexes, compares with ``==`` and converts to a vector library's type. **A tuple of
  mixed types** is a ``krpc.Tuple2`` to ``krpc.Tuple6``, with fields ``V0`` onward.
* **The type mapping is written once**, in ``tools/krpctools/krpctools/lang/go.py``, which
  ``clientgen`` and ``docgen`` share, so the reference names the types the stubs have.
* **A codec** is built for each type from the runtime's codecs, such as
  ``krpc.List(krpc.Nullable(krpc.Sint32))``. Each class, enumeration and structure has an
  exported codec, such as ``spacecenter.VesselCodec``, which the packages of other services
  use. A package keeps the codecs of the composite types it uses in package variables.

Class Hierarchies
-----------------

A class embeds its base class, and a class with no base embeds ``krpc.Object``:

.. code-block:: go

   type SolarPanel struct {
   	DeployablePart
   }

* **The base promotes the members a class inherits.** The stubs leave them out of the class, so
  ``panel.Deployed(ctx)`` calls ``DeployablePart_get_Deployed``.
* **A program passes the embedded field where the base class is expected**, as in
  ``panel.DeployablePart``. Go has no conversion between two struct types, and an interface per
  class would double the generated API.
* **A class's codec reaches the object through the field of each base**, as in
  ``x.DeployablePart.Object``. The fields name the path, as a class can embed a base named
  ``Object``, such as the ``UI`` service's ``Object``.
* **A** ``Call`` **form is named apart from the members of the class's bases**, and of the
  classes of its service derived from it, as a promoted method of the same name hides it or is
  hidden by it.
* **An object keeps its own class**, as a value of its declared class cannot change its type.
  ``krpc.Object`` holds the class, and ``krpc.As`` converts the object to that class or a base
  of it, reporting whether it could, as a type assertion does. ``==`` compares the class too.
  The server gives an id one class, so two objects with one id are equal, unless the program
  lacks the package of their own class.
* **Each class's codec registers the class**, by its ids and by its Go type, as the package
  initializes. The codec of a derived class takes the codec of its base, so Go initializes the
  base first. ``krpc.ClassOf`` names the class, which the testee reports.

Streams and Events
------------------

Each member that can be streamed has a ``Call`` form, such as ``flight.MeanAltitudeCall()``, which
builds the call without making it. ``krpc.AddStream`` takes the ``krpc.Call[T]``, so a stream's
type is the member's. The call holds its connection, as the method does, and the stream runs over
it.

The ``Call`` form of a member ``Foo`` is ``Foo_Call`` where its scope has a member named
``FooCall``. Server names hold only letters and digits, so no member name contains ``_``.

* **A stream registers on the reading goroutine.** The response to ``KRPC.AddStream`` runs a hook
  that registers the stream before the goroutine reads the next message. An update in the same
  read as the response then reaches the stream.
* **A value is new to a wait until it is read or waited for.** A stream counts its values, and
  ``Get`` and ``Wait`` mark the count seen. Each wait compares with the count when it began, so
  several waits all return on one value. An event counts its firings in the same way.
* **Get waits only for the first value.** Its context bounds that wait. Once the stream has a
  value, ``Get`` reads it without checking the context.
* **An update channel holds the latest update.** ``Updates`` returns a channel of ``Update[T]``
  with one slot, and a new update replaces one not received, as ``time.Ticker`` drops ticks for a
  slow receiver. The reading goroutine never blocks on a program. An ``Update`` carries a value
  or an error, so the channel sees what ``Get`` would.
* **The channel closes when the stream ends.** An error that ends it is the last update. A close of
  the stream or the connection gives no last update, as the program made it. ``Updates`` returns
  the same channel on every call, as ``ctx.Done()`` does, so a ``select`` in a loop registers
  nothing new.
* **Streams and events are** ``io.Closer``\ s. ``Close`` removes one, and waits for the server.
* **No callbacks.** A program follows updates through the channel, and a callback API would be a
  second way to do the same.
* **No conditions.** The ``conditions`` profile tests a lock held across a wait, the monitor idiom
  of Python, Java and C#. A Go program waits with ``Wait`` or the channel.
* **The scoping construct is** ``defer``. A function removes a stream it added with
  ``defer stream.Close()``.
* **No race points.** The client has no hooks to pause its reading goroutine, so it leaves out the
  ``races`` profile. The race detector runs over the native tests.

``KRPC.StreamRemovedException`` is raised as the client's ``*krpc.StreamError``, so the stubs
generate no type for it.

Server Side Functions
---------------------

``krpc.Run[T]``, ``krpc.AddFunctionStream[T]``, ``krpc.AddEvent`` and ``krpc.Compile`` are package
functions, as Go has no generic methods. The type parameter ``T`` is the Go type of the function's
value, as the type of a stream comes from its ``Call``.

* **The codec comes from** ``T`` **by reflection.** Each service package registers the codecs of its
  classes, enumerations and structures with the runtime as it initializes, keyed by Go type.
* **The server's types check** ``T``. The client fetches the function's value and parameter types
  once per function, and caches them on the connection. A ``T`` that does not describe the value
  is a ``*krpc.UsageError``. A nullable item must be a pointer, and the whole value may be one.
  A whole nullable value of a ``T`` that is not a pointer fails as a null arrives. An argument of
  a class type can be an object of a derived class. An object is never a pointer, as its zero value is the null object. A tuple is an array or a
  ``TupleN``, as the stubs pick one by the item types and a program may write either.
* **The arguments of a run are** ``...any``. Each is encoded at its parameter's type, with a
  Go number of a built-in type converted to the parameter's number type when the value fits.
* **A call template is a package function**, ``<Class><Member>CallTemplate()`` or
  ``<Member>CallTemplate()`` for a service member, as a method needs an object. A name taken by
  another name of the package, or by another template, takes ``_CallTemplate``.
* **A call is opaque.** ``Call`` and ``CallTemplate`` have no accessors, and ``Procedure`` has an
  unexported method, so only the client's two types implement it. ``Expression.Call`` and
  ``CallWithArguments`` take a ``Procedure``.

A null for a class type the server reports as not nullable reaches the program as a null object,
as a Go class value can hold one. ``conformance/unsupported.txt`` lists the tests of the error.

Errors
------

Every error of the client's own implements ``krpc.RemoteError``, which has an unexported method so
no other type implements it. A program matches an error with ``errors.As``.

* A server error is a ``*krpc.ServerError``. Each exception a service lists has a type in the
  service's package, wrapping the server error. The package registers its types with the runtime
  as it initializes.
* **An exception type's name ends in** ``Error``, as Go's error types do. A trailing
  ``Exception`` becomes ``Error``, as in ``*krpc.ArgumentOutOfRangeError``, and another name gains
  it.
* Go has no native error type for the .NET exceptions the server maps, so each raises the ``KRPC``
  service's type, such as ``*krpc.ArgumentError``.
* A context that ends returns the context's own error, as ``net/http`` and ``database/sql`` do.
* A use of a connection after its ``Close`` returns a ``*krpc.ConnectionError`` with no cause,
  whose ``Is`` method matches ``krpc.ErrClosed``, as ``net.ErrClosed`` is matched. A lost
  connection's error wraps the I/O error. A second ``Close`` returns nil.
* Go has no argument error of its own, so the client has ``*krpc.UsageError``, for a misuse it
  rejects before a call. It does not implement ``RemoteError``.

Connections
-----------

* ``Options.HandshakeTimeout`` and ``Options.StallTimeout`` follow Go's network settings: zero is
  the default, and a negative value is no limit.
* ``Close`` sends the disconnect, closes the write side, and waits up to a second for the server
  to close. The calls still waiting fail at once. It skips the disconnect when another write
  holds the write lock for a second, as one blocked on a full send buffer does.
* The reading goroutine writes the disconnect for a protocol failure, with the same limit. It
  reads no further message, so its wait blocks no other read. It then closes the write side and
  discards the bytes that arrive until the server closes, for up to a second. A socket closed
  with unread bytes resets the connection, and on Windows the reset discards the disconnect.
* The local socket path is checked against the size of a socket address before dialing.

API Reference
-------------

The reference is on this site, like the other clients' references: the client's own types in the
guide, and the services' from ``docgen``. ``pkg.go.dev`` has the module's doc comments as well.

* **The pages use the Go domain of** `sphinx-go <https://pypi.org/project/sphinx-go>`_. It has
  only the directives and roles ``docgen`` and the guide write: ``package``, ``type``, ``func``,
  ``method``, ``const``, ``var`` and ``field``.

Departures From the Specification
---------------------------------

``conformance/unsupported.txt`` lists what Go cannot express:

* A null for a value type, and a skipped argument with no default. A nil slice or map is the empty
  value.
* A hash of a value or of a stream handle, and an interrupt of a goroutine.
* A static method called through an object, as a static method is a package function.
* A negative or NaN wait timeout, as a wait takes a context.
* A stream of a procedure that returns an event, which has no ``Call`` form.
* Zero, negative and NaN timeouts, which a ``time.Duration`` holds with other meanings or not at
  all.

``conformance/expected-failures.txt`` lists the deprecation of a member a deprecated class
inherits, as the member is the base class's, and the extension members, which the bundled stubs
lack.
