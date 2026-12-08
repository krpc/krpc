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
* A malformed result from the server is an :type:`EncodingError`.

Each of these implements :type:`RemoteError`. A context that ends returns the context's own error,
such as ``context.DeadlineExceeded``. A misuse the client rejects before making a call, such as a
null object for a parameter that cannot hold one, is a :type:`UsageError`, which does not implement
:type:`RemoteError`.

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

.. go:type:: EncodingError struct

   A value that failed to encode or decode.

.. go:type:: UsageError struct

   A misuse the client rejects before it makes a call, such as a null object for a parameter that
   cannot hold one. It does not implement :type:`RemoteError`.

Service API Reference
---------------------

.. include:: go/api.inc
