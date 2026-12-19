.. default-domain:: go
.. highlight:: go
.. go:package:: krpc
   :no-index:

Go
==

This guide describes how to install the Go client, and the features it provides. The
:ref:`go-client-reference` describes the client's own types, and the service reference describes
each service.

The client needs Go 1.26 or later.

Installing the Library
----------------------

The library is the Go module ``github.com/krpc/krpc-go``. To add it to your module:

.. code-block:: bash

   go get github.com/krpc/krpc-go

The module's root package ``krpc`` connects to the server. Each service is a package of its own,
such as ``github.com/krpc/krpc-go/ksp/spacecenter``.

Errors in the Examples
----------------------

Every call has an ``error`` as its last result, which is ``nil`` when the call succeeds. To keep
them short, the examples in these docs exit on an error through two helpers, which each program
defines at its end:

.. literalinclude:: /scripts/go/Connecting1.go
   :start-at: // The value of a call, exiting on an error

``must`` takes a call that returns a value, and ``check`` takes a call that returns only an error.
The listings leave the helpers out, and the downloadable programs include them. A program of your
own can return its errors in place of exiting. :ref:`go-handling-errors` shows how to tell them
apart.

Connecting to the Server
------------------------

The game must be running with the server started. :ref:`getting-started-server` in the getting
started guide shows how to install and start it.

Over TCP/IP
^^^^^^^^^^^

:func:`Connect` connects over TCP/IP, and returns a :type:`Connection`. You make every call through it.
The following connects with the default settings, address ``127.0.0.1`` and port 50000, and
prints the server's version:

.. literalinclude:: /scripts/go/Connecting1.go
   :end-before: // The value of a call, exiting on an error

:type:`Options` sets a name for the connection, which appears in the server window in the game,
and the address and port of the server as ``host:port``. These match the address and port shown in
the server window:

.. literalinclude:: /scripts/go/Connecting2.go
   :start-at: conn := must(
   :end-at: })
   :dedent:

.. note::

   A server with "Auto-accept new clients" turned off answers only once the player approves the
   connection in game. The connection fails after 5 seconds by default. Set a negative
   ``HandshakeTimeout`` to wait for the player.

Over a Local Socket
^^^^^^^^^^^^^^^^^^^

:func:`ConnectLocal` connects over a local socket, to a server on the same machine. Add a server
with "Protobuf over local socket" as its protocol in the server window. With no ``Path``, the
client connects to the :ref:`default path <communication-protocol-localsocket-default-path>`:

.. literalinclude:: /scripts/go/ConnectingLocal.go
   :start-at: conn := must(
   :end-at: })
   :dedent:

Closing the Connection
^^^^^^^^^^^^^^^^^^^^^^

:meth:`Connection.Close` closes a connection. The examples close it with ``defer``, or in a program that
keeps going, call it after its last call:

.. literalinclude:: /scripts/go/Connecting3.go
   :end-before: // The value of a call, exiting on an error

Calling Remote Procedures
-------------------------

The server provides *procedures* for your program to call, grouped into *services*. ``New`` makes
a service from a connection, such as ``spacecenter.New(conn)``. The following gets the active
vessel, an object of the ``spacecenter.Vessel`` type. It sets the vessel's name, then prints its
altitude:

.. literalinclude:: /scripts/go/RemoteProcedures.go
   :end-before: // The value of a call, exiting on an error

Every call takes a ``context.Context`` first and returns an ``error`` last. A property is a pair of
methods, such as ``vessel.Name(ctx)`` and ``vessel.SetName(ctx, name)``.

Contexts
^^^^^^^^

The context bounds the wait for the response. A canceled or expired context returns its error
at once. The following gives up on a call after 100 milliseconds:

.. literalinclude:: /scripts/go/Timeout.go

The server still runs a call your program stopped waiting for. The context passed to
:func:`Connect` bounds the dial and the handshake, and the connection outlives it. The handshake
ends at the earlier of the context's deadline and ``HandshakeTimeout``.

Optional Arguments
^^^^^^^^^^^^^^^^^^

A procedure can give some of its arguments default values. These arguments are options, passed
after the others, each made by a ``With`` function of the service's package. The following
launches a vessel without recovering the vessel on the launch pad:

.. literalinclude:: /scripts/go/Arguments.go
   :start-at: check(spacecenter
   :end-at: spacecenter.WithRecover(false))
   :dedent:

An option left out takes its default on the server. Each procedure's options are listed in its
reference, and an option the procedure does not take fails to compile.

Values
^^^^^^

Procedures take and return Go values, such as ``int32``, ``string``, slices and maps. A set is a
``map[T]struct{}``. A tuple whose values share one type is an array, such as ``[3]float64`` for a
vector, and a tuple of mixed types is a ``Tuple2`` to ``Tuple6``, such as :type:`Tuple2`. The
services also define their own types:

* A class is a remote object, described below.
* A structure is a Go struct, with a field for each of its fields. Its ``Equal`` method compares
  two values field by field. Its ``Compare`` method orders them by their fields in turn, for a
  structure whose fields each have an order.
* An enumeration is a named ``int32``, with a constant for each value, such as
  ``spacecenter.VesselSituationOrbiting``. Its ``String`` method gives the value's name.

A value that can be null is a pointer, nil for null, apart from an object, whose zero value is
null. Pass a value to a nullable parameter with ``new``, such as ``new(5.0)`` for a ``*float64``
or ``new(int32(5))`` for a ``*int32``.

.. _go-client-flags:

Flags Enumerations
^^^^^^^^^^^^^^^^^^

A flags enumeration, such as ``spacecenter.MapFilterType``, holds any combination of its values.
You combine values with ``|``, and test for one with ``&``:

.. literalinclude:: /scripts/go/Flags.go
   :start-at: // Show only
   :end-at: filter|spacecenter.MapFilterTypeDebris)
   :dedent:

``&^`` removes values from a combination.

Remote Objects
--------------

Many procedures return an object identifying something in the game, such as a vessel or a part.
The object holds no copy of the game's state. It is just a reference to it. Each call through it
reads the game as it is now:

.. literalinclude:: /scripts/go/RemoteObjects.go
   :start-at: // Each read
   :end-at: fmt.Println(vessel == same)
   :dedent:

Two objects for the same thing in the game, from one connection, compare equal with ``==``, and
work as map keys. An object holds the connection that returned it, and its methods call over it.
``IsNull`` tests an object for null, and ``String`` gives its class and id, such as
``spacecenter.Vessel#42``. Get an object from a call or with :func:`As`, as an object you build
yourself compares unequal to the same object returned by a call.

:meth:`Object.Equal` compares two objects by their ids, whichever connections returned them.
``==`` also compares the connections, so a map keyed by objects keeps the objects of two
connections apart. :meth:`Object.Compare` orders objects by their ids, for the sorting functions
of the ``slices`` package:

.. code-block:: go

   slices.SortFunc(parts, func(a, b spacecenter.Part) int {
       return a.Compare(b)
   })

Once the thing an object identifies is destroyed, such as a part that explodes, each call through
it returns a ``*krpc.ObjectDestroyedError``.

A class can derive from a base class. ``SolarPanel`` and ``Antenna`` derive from
``DeployablePart``, the base of the part modules that deploy. A class embeds its base, so
``panel.DeployablePart`` is the panel as a ``DeployablePart``, and a slice can hold both. An object
returned as its base class keeps its own class, which :func:`As` converts it to:

.. literalinclude:: /scripts/go/ClassHierarchy.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

An object has the members of the bases of its class, through the base it embeds.

.. seealso:: :doc:`/user-guide/object-lifetime` describes how each kind of object behaves in more
             detail.

Static Methods
^^^^^^^^^^^^^^

A static method of a class is a function of the service's package, named after the class. It takes
the connection after the context:

.. literalinclude:: /scripts/go/StaticMethods.go
   :start-at: // Call a static method
   :end-at: ctx, conn, frame)
   :dedent:

``Bind<Class>`` binds the static methods of a class to a connection once:

.. literalinclude:: /scripts/go/BoundStaticMethods.go
   :start-at: // Bind the static methods
   :end-at: orbit := spacecenter.BindOrbit(conn)
   :dedent:

.. _go-handling-errors:

Handling Errors
---------------

A procedure that fails on the server returns an error. The following handles the error from loading
a save that does not exist:

.. literalinclude:: /scripts/go/Errors.go

Match an error with ``errors.As``:

* An exception a service lists is a type of the service's package, such as
  ``*krpc.ArgumentError`` or ``*krpc.ObjectDestroyedError``. Its name ends in ``Error``. It wraps
  a :type:`ServerError`, which ``errors.As`` also matches.
* Any other error from the server is a :type:`ServerError`.
* A connection that fails returns a :type:`ConnectionError`, which wraps the cause, such as
  ``io.EOF``.
* A call once the connection is closed returns a :type:`ConnectionError` that
  ``errors.Is(err, krpc.ErrClosed)`` matches.
* A stream that was removed, or that cannot be added, returns a :type:`StreamError`.
* A malformed result from the server is an :type:`EncodingError`.

Each of these implements :type:`RemoteError`. A context that ends returns the context's own error,
such as ``context.DeadlineExceeded``. A misuse the client rejects before making a call, such as a
null object for a parameter that cannot hold one, is a :type:`UsageError`, which does not implement
:type:`RemoteError`.

Streaming Data
--------------

A common use of kRPC is to read data from the game continuously. Calling a procedure in a loop
sends a request and waits for its response each time:

.. literalinclude:: /scripts/go/Streaming1.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

A *stream* is more efficient. The server runs the call repeatedly, and sends your program the
result each time it changes:

.. literalinclude:: /scripts/go/Streaming2.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

Each member that can be streamed has a ``Call`` form, which builds the call without making it, such
as ``vessel.PositionCall(frame)`` for ``vessel.Position(ctx, frame)``. A member that returns an
event or a message has none. A method with no return value, and a setter, has a
``krpc.Call[struct{}]``, whose stream runs the call on each update. :func:`AddStream` adds a
stream of a call, and returns a :type:`Stream`. The stream's type comes from the call, so
``position`` is a ``*krpc.Stream[[3]float64]``.

:meth:`Stream.Get` returns the latest value. Its context bounds the wait for the first value, and
once the stream has a value, ``Get`` returns at once. A property streams in the same way:

.. literalinclude:: /scripts/go/Streaming3.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

Stream Rate
^^^^^^^^^^^

A stream updates on every physics tick, unless you set a rate in Hertz with
:meth:`Stream.SetRate`:

.. literalinclude:: /scripts/go/StreamRate.go
   :start-at: // Update the stream
   :end-at: altitude.SetRate(ctx, 10)
   :dedent:

Waiting for Changes
^^^^^^^^^^^^^^^^^^^

:meth:`Stream.Wait` waits for the stream's next value. It returns at once for a value you have not
read or waited for, and takes a context, which bounds the wait. The following prints the
temperature of a part each time it changes, until the part is destroyed:

.. literalinclude:: /scripts/go/StreamEnd.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

Update Channels
^^^^^^^^^^^^^^^

:meth:`Stream.Updates` returns a channel of the stream's updates, so a ``select`` waits on a
stream beside timers, other streams and a context:

.. literalinclude:: /scripts/go/Updates.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

Each :type:`Update` holds a ``Value``, or the ``Err`` a ``Get`` would return. The channel holds
the latest update. It has one slot, and a new update replaces one you have not received, so a
slow reader never holds up the client. Every call of ``Updates`` returns the same channel.

The channel closes when the stream ends, so a ``range`` over it ends. An error that ends the
stream is the channel's last update.

Removing a Stream
^^^^^^^^^^^^^^^^^

A stream runs until :meth:`Stream.Close` removes it, or the connection closes. ``defer`` removes a
stream when the function that added it returns:

.. literalinclude:: /scripts/go/StreamScope.go
   :start-at: altitude, err := krpc.AddStream
   :end-at: defer altitude.Close()
   :dedent:

A stream also ends when its call fails on the server, such as once a part it reads is destroyed.
:meth:`Stream.Get` and :meth:`Stream.Wait` then return the error the call raised. A closed stream
returns a :type:`StreamError`, and a stream of a closed connection a :type:`ConnectionError` that
``errors.Is(err, krpc.ErrClosed)`` matches.

Events
------

Some procedures return an *event*, a :type:`Event`, which fires when something happens in the
game. :meth:`Event.Wait` waits for it to fire. The following toggles SAS each time the ENTER button
of a Raster Prop Monitor display is pressed:

.. literalinclude:: /scripts/api/raster-prop-monitor/RasterPropMonitorExample.go
   :start-at: pressed := must(
   :end-at: }
   :dedent:

A firing you have not waited for makes the next wait return at once, and several such
firings make one. :meth:`Event.Updates` is a channel that receives an ``Update[struct{}]`` when the
event fires, and :meth:`Event.Close` removes the event.

Server Side Functions
---------------------

A server side function runs inside the game. You build it in your program with the expression API,
and the client sends it to the server. The following reads the vessel's altitude and speed together:

.. literalinclude:: /scripts/go/RunFunction.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

The methods of ``krpc.BindExpression(conn)`` build the function from the calls. Each member
also has a ``CallTemplate`` function, such as ``spacecenter.FlightMeanAltitudeCallTemplate()``.
It returns a :type:`CallTemplate`, which names the procedure with no object or arguments, for
``CallWithArguments`` to supply each argument, as in :std:ref:`server-side-functions-collections`. :std:ref:`The Expression
API <server-side-functions-api>` in the server side functions guide describes these methods, and
shows how to build larger functions.

Running a Function
^^^^^^^^^^^^^^^^^^

:func:`Run` runs a function once, and returns its value. The server runs the function in one game
update, so every value it reads comes from the same moment in the game. A function that
:ref:`waits <server-side-functions-waits>` spans several updates. In the example, the altitude and
the speed are consistent with each other, which two separate calls cannot guarantee.

The type parameter is the Go type of the function's value, and ``struct{}`` for a function with no
value. The client checks it against the type the server reports, and returns a
:type:`UsageError` for a mismatch. A function with parameters takes its arguments after the
function, as in ``krpc.Run[int32](ctx, f, 6, 2)``. A Go number argument converts to the number
type of its parameter when the value fits. A number in a collection or behind a pointer has the
parameter's exact Go type.

Streaming a Function
^^^^^^^^^^^^^^^^^^^^

:func:`AddFunctionStream` streams the value of a function. The server evaluates the function once
per game update. A function that :ref:`waits <server-side-functions-waits>` spans several updates,
and the stream keeps its last value during a run. The following streams the vessel's altitude in
kilometers:

.. literalinclude:: /scripts/go/FunctionStream.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

A function stream ends on an error its function raises, as an ordinary stream does. It also ends
when the game loads, when a vessel unloads, or when it makes a call the current game scene does not
support, as the server cannot pause a function partway through.

Function Events
^^^^^^^^^^^^^^^

:func:`AddEvent` adds an event that fires each time a function's value becomes true. The server
checks the function every physics tick, so the event catches a condition that holds for only a
moment. The following waits until the vessel's altitude exceeds 1000 meters:

.. literalinclude:: /scripts/go/CustomEvent.go
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

:func:`Compile` compiles a function ahead of its first run, which is otherwise slower than the runs
after it.

Concurrency
-----------

A connection is safe for concurrent use. Calls from several goroutines go out over the one
connection, and each waits for its own response:

.. literalinclude:: /scripts/go/Concurrent.go
   :start-at: // Each goroutine
   :end-at: wg.Wait()
   :dedent:

Deprecated Members
------------------

The API reference and the member's doc comment mark a deprecated member, and name the replacement.
The doc comment has a ``Deprecated:`` paragraph, which ``gopls`` and ``staticcheck`` report for a
use of the member.

Service Stubs
-------------

The module includes a package for each service that ships with kRPC, generated from the services
of one kRPC release. These *stubs* match the server from the same release, so use the module
version that matches your server. With another version, a procedure that was removed or renamed
returns an error when you call it.

A service with no stub, such as one added by another mod, needs stubs of its own.
:std:ref:`service-api-clientgen` shows how to generate them, with ``krpc-clientgen go``.

.. _go-client-reference:

Client API Reference
--------------------

.. go:func:: Connect(ctx context.Context, opts Options) (*Connection, error)

   Connects to a server over TCP/IP. The context bounds the dial and the handshake.

.. go:func:: ConnectLocal(ctx context.Context, opts Options) (*Connection, error)

   Connects to a server over a local socket. The context bounds the dial and the handshake.

.. go:func:: DefaultSocketPath() (string, error)

   The path :func:`ConnectLocal` connects to when ``Options.Path`` is empty.

.. go:type:: Options struct

   The settings of a connection.

   .. go:field:: Name string

      The name the server shows for the client.

   .. go:field:: Address string

      The server's address as ``host:port``, for :func:`Connect`. Defaults to
      ``127.0.0.1:50000``.

   .. go:field:: Path string

      The path of the server's socket, for :func:`ConnectLocal`. Defaults to the default path.

   .. go:field:: HandshakeTimeout time.Duration

      The time the server has to answer the connection request. Zero is 5 seconds, and a
      negative value is no limit.

   .. go:field:: StallTimeout time.Duration

      The time a message can go without receiving a byte, once its first byte has arrived. Zero
      is 30 seconds, and a negative value is no limit.

.. go:type:: Connection struct

   A connection to the server, safe for concurrent use.

   .. go:method:: Close() error

      Sends a disconnect, and waits up to a second for the server to close. Close of a closed
      connection returns nil at once.

   .. go:method:: ClientID() []byte

      The client's identifier, which ``GetClientID`` of the ``KRPC`` service also returns.

.. go:type:: Object struct

   A reference to an object on the server: its id, the connection that returned it, and its own
   class. The type of each class embeds its base class, or an ``Object`` for a class with no base.
   The zero value is null.

   .. go:method:: ID() uint64

      The server's id for the object.

   .. go:method:: Connection() *Connection

      The connection that returned the object.

   .. go:method:: IsNull() bool

      Whether the object is null.

   .. go:method:: Equal(other RemoteObject) bool

      Whether two objects are the same object on the server, as their ids tell, whichever
      connections returned them.

   .. go:method:: Compare(other RemoteObject) int

      Orders two objects by their ids. Returns a negative number, zero or a positive number, as
      ``cmp.Compare`` does.

   .. go:method:: String() string

      The object's class and id, such as ``spacecenter.Vessel#42``, or ``null``.

.. go:type:: RemoteObject interface

   A value of a class of a service. The type of each class implements it, through the
   :type:`Object` it embeds.

.. go:func:: As[T RemoteObject](obj RemoteObject) (T, bool)

   The object as an object of the class ``T``, such as a ``SolarPanel`` returned as a
   ``DeployablePart``. Reports false if the object's own class is neither ``T`` nor derived from
   it, or the object is null.

.. go:func:: ClassOf(obj RemoteObject) (service, name string)

   The service and name of the object's own class, or of the class it was returned as when your
   program lacks the package of its own class. Empty for a null object.

.. go:type:: Tuple2[T0, T1 any] struct

   A tuple of two values of mixed types, in the fields ``V0`` and ``V1``. ``Tuple3`` to ``Tuple6``
   hold three to six values, in ``V0`` onward. A tuple whose values share one type is an array.

.. go:type:: Call[T any] struct

   A call of a procedure, built without making it. The ``Call`` form of a member builds one, such
   as ``flight.MeanAltitudeCall()``. It is a :type:`Procedure`.

.. go:type:: CallTemplate struct

   The call template of a procedure, with no object or arguments. The ``CallTemplate`` form of a
   member returns one, such as ``spacecenter.FlightMeanAltitudeCallTemplate()``. It is a
   :type:`Procedure`.

.. go:type:: Procedure interface

   A call that the server side functions take: a :type:`Call` or a :type:`CallTemplate`.

.. go:func:: AddStream[T any](ctx context.Context, call Call[T]) (*Stream[T], error)

   Adds a stream of a call, over the call's connection.

.. go:type:: Stream[T any] struct

   A stream of the value of a call. Copies of a ``*Stream`` are the one stream, and its methods
   are safe for concurrent use.

   .. go:method:: Get(ctx context.Context) (T, error)

      The stream's latest value. The context bounds the wait for the first value. Returns the
      error that ended the stream once it has ended.

   .. go:method:: Wait(ctx context.Context) error

      Waits for the stream's next value. It returns at once for a value that has not been read or
      waited for, and returns the context's error when the context ends first.

   .. go:method:: Updates() <-chan Update[T]

      A channel holding the stream's latest update. It has one slot, and closes when the stream
      ends. An error that ends the stream is its last update. Each call returns the same
      channel.

   .. go:method:: Rate() float32

      The stream's rate, in Hertz. Zero is no limit.

   .. go:method:: SetRate(ctx context.Context, rate float32) error

      Sets the stream's rate, in Hertz. Zero is no limit.

   .. go:method:: Close() error

      Removes the stream. Close of a stream that has ended returns nil at once.

.. go:type:: Update[T any] struct

   An update of a stream: the new ``Value``, or the ``Err`` that :meth:`Stream.Get` would
   return.

.. go:type:: Event struct

   An event, which fires each time its stream's value becomes true. Copies of an ``*Event`` are
   the one event, and its methods are safe for concurrent use.

   .. go:method:: Wait(ctx context.Context) error

      Waits for the event to fire. It returns at once for a firing that has not been waited for.

   .. go:method:: Updates() <-chan Update[struct{}]

      A channel that receives an update when the event fires. Firings not yet received make one
      update. It closes when the event ends, and an error that ends the event is its last
      update. A firing no wait has seen gives the channel its first update.

   .. go:method:: Stream() *Stream[bool]

      The event's stream, of a bool that is false until the event fires.

   .. go:method:: Close() error

      Removes the event. Close of an event that has ended returns nil at once.

.. go:func:: Run[T any](ctx context.Context, function Expression, args ...any) (T, error)

   Runs a server side function in one game update, and returns its value. A function that waits
   spans several updates. ``T`` is ``struct{}`` for a function with no value.

.. go:func:: AddFunctionStream[T any](ctx context.Context, function Expression) (*Stream[T], error)

   Adds a stream of the value of a server side function with no parameters.

.. go:func:: AddEvent(ctx context.Context, function Expression) (*Event, error)

   Adds an event that fires each time the bool value of a server side function becomes true.

.. go:func:: Compile(ctx context.Context, function Expression) error

   Compiles a server side function.

.. go:type:: RemoteError interface

   The interface every error of the client's own implements.

.. go:type:: ServerError struct

   An error a call raised on the server. ``Service`` and ``Name`` name the exception, when the
   service lists it. ``Description`` describes the error, and ``StackTrace`` holds the server's
   stack trace when its verbose errors setting is on.

.. go:type:: ConnectionError struct

   A failure to connect, or the end of a connection. ``Status`` holds the
   :type:`ConnectionStatus` the server refused the connection with, ``Reason`` the
   :type:`DisconnectReason` in the disconnect that ended it, and ``Err`` the error that caused it.

.. go:type:: ConnectionStatus string

   The status of a connection the server refused: ``StatusMalformedMessage``, ``StatusTimeout``,
   ``StatusWrongProtocolVersion`` or ``StatusDenied``. Its value is the name of the status in the
   protocol, such as ``"DENIED"``.

.. go:type:: DisconnectReason string

   The reason a connection ended: ``ReasonClosed``, ``ReasonServerStopped``, ``ReasonRemoved``,
   ``ReasonMalformedMessage``, ``ReasonProtocolError`` or ``ReasonTimeout``. Its value is the name
   of the reason in the protocol, such as ``"SERVER_STOPPED"``.

.. go:var:: ErrClosed error

   Matches, with ``errors.Is``, the :type:`ConnectionError` of a use of a connection after its
   :meth:`Connection.Close`.

.. go:type:: StreamError struct

   A stream or event that was removed, or that cannot be added.

.. go:type:: EncodingError struct

   A value that failed to encode or decode.

.. go:type:: UsageError struct

   A misuse the client rejects before it makes a call, such as a null object for a parameter that
   cannot hold one. It does not implement :type:`RemoteError`.

Service API Reference
---------------------

.. include:: go/api.inc
