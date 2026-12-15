.. highlight:: rust

Rust
====

This guide describes how to install the Rust client, and the features it provides. The
:ref:`rust-client-reference` describes the client's own types, and the
:ref:`rust-api-reference` describes each service. The crate's documentation is also on `docs.rs
<https://docs.rs/krpc-rust>`_.

Installing the Library
----------------------

The library is the ``krpc-rust`` crate on `crates.io <https://crates.io/crates/krpc-rust>`_. It
requires Rust 1.88 or later. To add it to a Cargo project:

.. code-block:: bash

   cargo add krpc-rust

The package is named ``krpc-rust``, and its library is named ``krpc``, as in ``use
krpc::space_center::SpaceCenter``.

Each service of the game is a module of the crate, behind a cargo feature named as the module in
kebab case, such as ``space-center``. Every feature is on by default. To compile only the services
you use, turn off the default features and list them:

.. code-block:: bash

   cargo add krpc-rust --no-default-features --features space-center

The server's own services need no feature: ``krpc::krpc``, and the standard library's types in
``krpc::std_lib``.

Connecting to the Server
------------------------

The game must be running with the server started. :ref:`getting-started-server` in the getting
started guide shows how to install and start it.

The client connects over TCP/IP or over a local socket. Each server in the server window uses one
protocol, and accepts connections over that protocol only. Pick the protocol when you add the
server, and connect with the matching function.

.. note::

   A server with "Auto-accept new clients" turned off answers only once the player approves the
   connection in game. The connection fails after 5 seconds by default. Pass a longer timeout to
   ``Options::handshake_timeout``, such as ``Some(Duration::from_secs(300))``, to give the player
   time to approve it.

Over TCP/IP
^^^^^^^^^^^

Select "Protobuf over TCP/IP" as the server's protocol. ``Connection::connect`` connects to it, and
returns a ``Connection``. You make every call through this object. The following connects to a server
with the default settings, address ``127.0.0.1`` and port 50000, and prints its version:

.. literalinclude:: /scripts/rust/Connecting1.rs

``Connection::connect`` returns a ``krpc::Result<Connection>``, as the connection can fail. The ``?``
operator returns the error from ``main``, which returns a ``krpc::Result`` for this.

``Options`` also takes a name for the connection, and the address and port of the server. These
match the address and port shown in the server window. The name appears in the server window in the
game:

.. literalinclude:: /scripts/rust/Connecting2.rs

TCP/IP works over a network, so your program can run on a different machine from the game.

Over a Local Socket
^^^^^^^^^^^^^^^^^^^

Select "Protobuf over local socket" as the server's protocol. ``Connection::connect_local`` connects to
it, and returns a ``Connection`` as ``Connection::connect`` does. The following connects to a server with
the default settings, at the default socket path for your platform, and prints its version:

.. literalinclude:: /scripts/rust/ConnectingLocal.rs

``Options::path`` sets the path for a server with another socket path. The path matches the one
shown in the server window.

A local socket works only on the machine running the game. It has lower overhead than TCP/IP, so it
is faster.

Closing the Connection
^^^^^^^^^^^^^^^^^^^^^^

``Connection::close`` closes a connection, and returns a ``Result`` for a failed close:

.. literalinclude:: /scripts/rust/Connecting3.rs

A ``Connection`` is a handle to the connection. Its clones share the one connection, and each object,
stream and event holds a handle too. The connection also closes once your program drops the last
handle, such as when ``main`` returns.

Calling Remote Procedures
-------------------------

The server provides *procedures* for your program to call, grouped into *services*.

The following gets the active vessel, an object of type ``space_center::Vessel``. It sets the
vessel's name, then prints its altitude:

.. literalinclude:: /scripts/rust/RemoteProcedures.rs

Each service is a type in a module of the crate, such as ``space_center::SpaceCenter``. Its
``new`` function takes the connection. A property is a pair of methods, such as ``name()`` and
``set_name(name)``.

Each member sends its call to the server, and blocks until the result arrives. It returns a
``Result`` of the value, as ``Connection::connect`` does.

Optional Arguments
^^^^^^^^^^^^^^^^^^

A procedure can give some of its arguments default values. Each one is an ``Option``. ``None``
leaves the argument out of the call, and the server uses its default:

.. literalinclude:: /scripts/rust/Arguments.rs

An argument that can also be null is an ``Option`` of an ``Option``, such as the reference frame of
``Vessel::flight``. ``Some(Some(&frame))`` passes a value, ``Some(None)`` passes null, and ``None``
leaves it out.

The documentation of each member lists its arguments with defaults, and the value of each
default.

Handling Errors
---------------

A procedure that fails on the server returns an error from the call. The following handles the
error from loading a save that does not exist:

.. literalinclude:: /scripts/rust/Errors.rs

Every error is a ``krpc::Error``, an enum with one variant for each kind of error:

* ``Error::Server`` for an exception thrown on the server. Its ``ServerError`` has the service and
  name of the exception, its description and the server's stack trace.
* ``Error::Connection`` for a failed connection attempt, and for a call made once the connection
  has closed or failed. When the server refuses the connection, its ``status`` names the status the
  server gave, such as ``DENIED``. When the server ends the connection, its ``reason`` names the
  reason, such as ``SERVER_STOPPED``.
  ``Error::is_closed`` is true for an error from closing the connection, and false for a lost
  connection.
* ``Error::Stream`` for a stream that has been removed or cannot be added. See
  :ref:`rust-client-stream-endings`.
* ``Error::Encoding`` for a value that cannot be encoded or decoded, such as a malformed result from
  the server.
* ``Error::Argument`` for an argument the client cannot pass. The client returns it before it makes
  the call.

Each exception a service lists is a type in the service's module, its name ending in ``Error``,
such as ``krpc::krpc::ArgumentError``. ``Error::is`` tests for one, as in the example, and
``Error::downcast`` returns it. The enum is ``#[non_exhaustive]``, so a ``match`` on it ends with a
catch-all arm.

.. _rust-client-values:

Values
------

Procedures take and return Rust values:

* A number is the matching primitive type, such as ``i32`` or ``f64``.
* A string is a ``String``, passed as a ``&str``.
* Bytes are a ``Vec<u8>``, passed as a ``&[u8]``.
* A tuple whose values share one type is an array, such as ``[f64; 3]`` for a vector. Another tuple
  is a Rust tuple, such as ``(f64, bool)``.
* A list is a ``Vec``, passed as a slice.
* A dictionary is a ``HashMap``, and a set is a ``HashSet``.
* A value that can be null is an ``Option``, with ``None`` for null.

The services also define their own types:

* A class is a remote object, described below.
* A structure is a struct with a public field for each of its fields.
* An enumeration is a Rust enum, or a struct of constants for a flags enumeration.

.. _rust-client-flags:

Flags Enumerations
^^^^^^^^^^^^^^^^^^

A flags enumeration, such as ``space_center::MapFilterType``, holds any combination of its values.
It is a struct of constants, which you combine with ``|`` and test for one with ``contains``:

.. literalinclude:: /scripts/rust/Flags.rs

``&``, ``^`` and ``!`` give the other combinations.

Remote Objects
--------------

Many procedures return an object identifying something in the game, such as a vessel or a part. The
object holds no copy of the game's state. It is just a reference to it. Each call through it reads
the game as it is now:

.. literalinclude:: /scripts/rust/RemoteObjects.rs

An object is ``Clone``, ``Eq`` and ``Hash``. Two objects for the same thing in the game are equal,
so an object works as the key of a ``HashMap`` or an element of a ``HashSet``. Objects are also
``Ord``, so they can be sorted and used as the keys of a ``BTreeMap``. A procedure that can
return null returns an ``Option``, such as ``SpaceCenter::active_vessel``.

Once the thing an object identifies is destroyed, such as a part that explodes, each call through it
returns ``krpc::krpc::ObjectDestroyedError``.

An object for a vessel or a part keeps working when you load a save, quickload or revert, and then
reads the loaded game. Other objects depend on what they identify. A maneuver node, for example, is
destroyed by a load.

A vessel far from the active vessel is *unloaded*, and the game keeps no parts for it. The vessel
itself reads normally, but a call on one of its parts returns ``krpc::krpc::ObjectNotLoadedError``.
The part works again once the vessel comes back into range.

A class can derive from a base class. ``SolarPanel`` and ``Antenna`` derive from
``DeployablePart``, the base of the part modules that deploy. Each class converts into its base
with ``Into``, so a ``Vec`` can hold both. An object returned as its base class keeps its own class,
which ``krpc::cast`` converts it to:

.. literalinclude:: /scripts/rust/ClassHierarchy.rs
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

An object has the members of the bases of its class, through ``Deref``.

.. seealso:: :doc:`/user-guide/object-lifetime` describes how each kind of object behaves in more
             detail.

Calling Methods
---------------

You call a method on an object of its class. A *static* method needs no object, and you call it on
the class itself, passing the connection as its first argument:

.. literalinclude:: /scripts/rust/StaticMethods.rs

``bind`` binds the static methods of a class to a connection, so each call leaves it out:

.. literalinclude:: /scripts/rust/BoundStaticMethods.rs

.. _rust-client-streams:

Streaming Data
--------------

A common use of kRPC is to read data from the game continuously. The following does so by calling a
remote procedure in a loop, printing the position of the active vessel:

.. literalinclude:: /scripts/rust/Streaming1.rs

Each call sends a request to the server and waits for its response. A *stream* is more efficient.
The server runs the call repeatedly, and sends your program the result each time it changes.

The following does the same as above using a stream:

.. literalinclude:: /scripts/rust/Streaming2.rs

Each member has a ``_call`` form, such as ``position_call``, which takes the same arguments and
returns the call without making it. ``Call::stream`` adds a stream of the call, and returns a
``Stream<T>``, where ``T`` is the type of the member's value. ``Stream::get`` returns the stream's
latest value, and waits for its first value. A static method streams the same way, as in
``Orbit::reference_plane_direction_call(&conn, &frame).stream()``.

.. note::
   Where a class or service has a member named ``position_call`` beside ``position``, the form is
   ``position__call``.

``Stream::borrow`` gives the latest value without a copy, for a large value such as a list. Each
``stream`` call adds another stream. A stream of a procedure with no return value runs the
call on each update for its effects, as a ``Stream<()>``.

A stream runs until you remove it with ``Stream::remove``, or the connection closes. Clones of a
stream are the same stream, and dropping the last one removes it too.

By default, the server sends a stream's value each time it changes. ``Stream::set_rate`` limits
how many times a second the stream updates:

.. literalinclude:: /scripts/rust/StreamRate.rs

Waiting for Changes
^^^^^^^^^^^^^^^^^^^

``Stream::changed`` waits for the stream's next value. The following waits for the abort button to
be pressed:

.. literalinclude:: /scripts/rust/StreamChanged.rs

``changed`` returns at once when the stream has a value you have not read or waited for, so the
loop misses no updates. Once the stream has ended, the wait returns the error that ended it.

``Stream::changed_timeout`` takes a timeout, and returns ``false`` when it elapses before an
update:

.. literalinclude:: /scripts/rust/Timeout.rs

Reacting to Changes
^^^^^^^^^^^^^^^^^^^

The client has no callbacks. To act on each change while your program does other work, wait on the
stream in a thread of its own:

.. literalinclude:: /scripts/rust/StreamThread.rs

.. _rust-client-stream-endings:

Stream Endings
^^^^^^^^^^^^^^

A stream ends when its procedure throws an exception, when the server removes it, when you remove
it, or when the connection closes. Getting the stream's value or waiting on it then returns the
error that ended it. The following streams the temperature of a part until the part is destroyed:

.. literalinclude:: /scripts/rust/StreamEnd.rs

The error is the one the procedure threw, or one of the following:

* ``Error::Stream`` when you or the server remove the stream, such as for an :ref:`event
  <rust-client-events>` that has finished.
* ``Error::Connection`` when the connection closes or fails.

An exception for an object that is not loaded, or for a procedure not available in the current game
scene, does not end the stream. It pauses the stream's updates, and the stream keeps its last value.
The updates resume once the object or the scene is available.

.. seealso:: :doc:`/user-guide/object-lifetime` describes when each kind of object is not loaded,
             and how streams behave around a load.

.. _rust-client-functions:

Server Side Functions
---------------------

A server side function runs inside the game. You build it in your program with the expression API,
and the client sends it to the server. The following reads the vessel's altitude and speed together:

.. literalinclude:: /scripts/rust/RunFunction.rs

The ``_call`` form of a member returns the call without making it, as a ``krpc::Call``. The
functions of ``krpc::krpc::Expression`` take the call, and build the function from it.
``Expression::bind`` binds them to a connection, as for any class.

Each member also has a ``_call_template`` function, such as
``Flight::mean_altitude_call_template()``. It names the procedure with no object or arguments, for
``Expression::call_with_arguments`` to supply each argument, as in
:ref:`server-side-functions-collections`. Its name takes ``__`` as the ``_call`` form's does.

:ref:`The Expression API <server-side-functions-api>` in the server side functions guide describes
these functions, and shows how to build larger ones.

Running a Function
^^^^^^^^^^^^^^^^^^

``Expression::run`` runs a function once, and returns its value. The server runs the function in
one game update, so every value it reads comes from the same moment in the game. A function that
:ref:`waits <server-side-functions-waits>` spans several updates. In the example, the altitude and
the speed are consistent with each other, which two separate calls cannot guarantee.

``run`` takes the type of the function's value, as in ``run::<(f64, f64)>``, and the client checks
it against the function. It also takes the arguments of a function with parameters, as a tuple, or
``()`` for none. A type or an argument that does not match returns ``Error::Argument``. A function
that can return null takes an ``Option``.

``Expression::compile`` compiles a function on the server, so that its first run is as fast as
later ones.

Streaming a Function
^^^^^^^^^^^^^^^^^^^^

``Expression::stream`` streams a function's value. The server evaluates the function once per
game update. A function that :ref:`waits <server-side-functions-waits>` spans several updates, and
the stream keeps its last value during a run. The following streams the vessel's altitude in
kilometers:

.. literalinclude:: /scripts/rust/FunctionStream.rs
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

The stream takes the type of the function's value, as ``run`` does.

A function stream ends on an exception its function throws, just like an :ref:`ordinary stream
<rust-client-stream-endings>`. Unlike an ordinary stream, it also ends on
``krpc::krpc::ObjectNotLoadedError``, thrown while the game loads or when a vessel unloads, and on
``krpc::krpc::UnsupportedSceneError``, thrown by a call the current game scene does not support. The
server cannot pause a function partway through, and running it again would repeat its effects. To
keep a function running through a load, catch the exception in the function:

.. literalinclude:: /scripts/rust/NotLoadedStream.rs
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

.. _rust-client-events:

Events
------

A common use of kRPC is to wait for something to happen in the game, such as the vessel reaching an
altitude. An *event* does this efficiently. The server checks a condition, written as a server side
function, and sends your program an update when it becomes true. The following waits until the
vessel's altitude exceeds 1000 meters:

.. literalinclude:: /scripts/rust/CustomEvent.rs
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

``Expression::event`` adds the event, and ``Event::wait`` waits for it to fire. The server checks
the condition every physics tick, so the event catches a condition that holds for only a moment,
which a loop of calls can miss.

The event fires again each time the condition becomes true after being false. A wait returns at once
if the event has fired since your last wait, so a firing between two waits is not missed.
``Event::wait_timeout`` takes a timeout, as ``Stream::changed_timeout`` does.

A procedure that returns an event, such as one from a mod's service, returns an ``Event``. Its
``_call`` form returns an ``EventCall``, which ``EventCall::event`` makes.
``Event::stream`` is the event's stream, of a ``bool`` that is true once the event has fired.

An event runs until you remove it with ``Event::remove``, or the connection closes. As for a
stream, dropping its last handle removes it.

Event Endings
^^^^^^^^^^^^^

An event ends in the same ways as a :ref:`stream <rust-client-stream-endings>`. Waiting on an event
that has ended returns the error that ended it.

When the event fires just before the server ends it, your next wait returns for that firing first.
Removing the event or closing the connection ends it at once.

Threads
-------

A ``Connection`` is ``Send`` and ``Sync``, and so are the objects, streams and events from it. Many
threads can make calls over one connection, and each call returns its own result. The following
prints the altitude and speed of the vessel from two threads:

.. literalinclude:: /scripts/rust/Threads.rs

Several threads can read a stream, or wait on a stream or an event. A change wakes every thread
waiting for it.

The connection runs on a thread of its own, so its streams update while your program blocks. The
thread stops once your program drops the last handle to the connection.

.. _rust-client-async:

Async Programs
--------------

An async program, on `tokio <https://tokio.rs>`_, connects with ``Connection::connect_async``.
Each member has a ``_call`` form, which returns the call as a future, and the methods of the
connection that block have ``_async`` forms:

.. literalinclude:: /scripts/rust/Async.rs

The program needs tokio, with the features for ``#[tokio::main]``:

.. code-block:: bash

   cargo add tokio --features macros,rt-multi-thread

The :ref:`rust-client-reference` lists each ``_async`` form beside its blocking one. The timed waits
have none, as ``tokio::time::timeout`` bounds a wait in async code. An ``Event`` is also a future,
which waits for it to fire once, as in ``event.await?``.

Several calls can be in flight at once. The following sends three calls, then waits for their
results:

.. literalinclude:: /scripts/rust/Concurrent.rs

Many tasks can make calls over one connection, and wait on its streams and events. A task can wait
on several at once with ``tokio::select!``:

.. literalinclude:: /scripts/rust/Tasks.rs

Dropping a call's future abandons the wait for its result, such as when a ``tokio::time::timeout``
elapses. The server still runs the call.

A stream is also a ``futures_core::Stream`` of its values. Each item is a ``Result`` of the latest
value, so a slow reader skips the values in between. With the ``StreamExt`` trait of the
``futures`` crate, you iterate over the values:

.. code-block:: rust

   let mut altitude = flight.mean_altitude_call().stream_async().await?;
   while let Some(value) = altitude.next().await {
       println!("{}", value?);
   }

The iteration ends when the stream is removed. A stream that fails yields its error, then ends.
``krpc::Stream`` shares its name with the ``futures::Stream`` trait, so import the trait under
another name where you need both.

The two styles use the same types, so a program can mix them. A connection from
``Connection::connect_async`` serves the blocking members from any thread outside its runtime.

.. note::

   A member, and each method of the connection that blocks, panics when called from within an
   async runtime, as blocking there would stall the runtime's other tasks. Await its ``_call`` or
   ``_async`` form there instead.

Deprecated Members
------------------

A member of a service can be deprecated, when a newer member replaces it. A deprecated member still
works, but may be removed in a future release, so move to its replacement.

The API reference marks it as deprecated, and names the replacement. The member carries the
``#[deprecated]`` attribute, so the compiler warns about each use.

Service Stubs
-------------

The crate includes code for each service that ships with kRPC, generated from the services of one
kRPC release. These *stubs* are the modules of the crate, such as ``space_center``.

The stubs match the server from the same release, so install the client version that matches your
server. With another version, a procedure that was removed or renamed returns an error when you
call it. A parameter or return type that changed is not checked, so a call can send or return a
wrong value with no error.

A service with no stub, such as one added by another mod, needs stubs of its own.
:ref:`service-api-clientgen` shows how to generate them, and add them to your crate as a
module.

.. _rust-client-reference:

Client API Reference
--------------------

.. rust:module:: krpc

.. rust:fn:: default_socket_path() -> Result<PathBuf>

   The path ``Connection::connect_local`` connects to when the options give none, by the rule in
   :ref:`communication-protocol-localsocket-default-path`.

.. rust:struct:: Options

   The settings of a connection, built with a method per setting:
   ``Options::new().name("Example").port(50001)``.

   .. rust:fn:: new() -> Options

      The default settings: port 50000 on the local machine, and no name. ``Options::default()``
      is the same.

   .. rust:fn:: name(self, name: impl Into<String>) -> Options

      The name the server window shows for the client.

   .. rust:fn:: address(self, address: impl Into<String>) -> Options

      The server's address, for ``Connection::connect``. Defaults to ``127.0.0.1``.

   .. rust:fn:: port(self, port: u16) -> Options

      The server's port, for ``Connection::connect``. Defaults to 50000.

   .. rust:fn:: path(self, path: impl Into<PathBuf>) -> Options

      The path of the server's socket, for ``Connection::connect_local``. Defaults to
      :rust:fn:`default_socket_path`.

   .. rust:fn:: handshake_timeout(self, timeout: Option<Duration>) -> Options

      How long the server has to accept the connection and answer the connection request, or
      ``None`` for no limit. Defaults to 5 seconds.

   .. rust:fn:: stall_timeout(self, timeout: Option<Duration>) -> Options

      How long a message from the server has to arrive in full once its first byte has, or
      ``None`` for no limit. Defaults to 30 seconds.

.. rust:struct:: Connection

   A connection to the server. Its clones are the same connection, and many threads or tasks can
   make calls over it at once. The connection closes once the last handle to it is dropped.

   .. rust:fn:: connect(options: Options) -> Result<Connection>
                async connect_async(options: Options) -> Result<Connection>

      Connects to the server over TCP/IP. The connection of ``connect`` runs on a thread of its
      own, and that of ``connect_async`` on the runtime it is awaited on.

      Returns an ``Error::Connection`` if the connection fails or the server refuses it.

   .. rust:fn:: connect_local(options: Options) -> Result<Connection>
                async connect_local_async(options: Options) -> Result<Connection>

      Connects to the server over a local socket, as ``connect`` does over TCP/IP.

      Local sockets are available on Linux, macOS, and Windows 10 1803 and Windows Server 2019 or
      later.

   .. rust:fn:: client_id(&self) -> &[u8]

      The client's identifier, which ``Krpc::get_client_id`` also returns.

   .. rust:fn:: same_connection(&self, other: &Connection) -> bool

      Whether two handles are the same connection.

   .. rust:fn:: close(&self) -> Result<()>
                async close_async(&self) -> Result<()>

      Closes the connection. It sends a disconnect, and waits up to a second for the server to
      close. Closing a closed connection does nothing.

.. rust:struct:: Call<T>

   A call of a procedure, built without making it. The ``_call`` form of each member of a service
   returns one, such as ``flight.mean_altitude_call()``. Awaiting a call makes it, from async code.

   .. rust:fn:: wait(self) -> Result<T>

      Makes the call, and blocks until its result arrives.

   .. rust:fn:: stream(self) -> Result<Stream<T>>
                async stream_async(self) -> Result<Stream<T>>

      Adds a stream of the call.

   .. rust:fn:: connection(&self) -> Option<&Connection>

      The connection the call is made over.

.. rust:struct:: EventCall

   A call of a procedure that returns an event, which the ``_call`` form of such a member returns.

   .. rust:fn:: event(self) -> Result<Event>
                async event_async(self) -> Result<Event>

      Makes the call, and adds the event.

.. rust:struct:: CallTemplate<T>

   The call of a procedure with no object and no arguments, for
   ``Expression::call_with_arguments``. The ``_call_template`` form of each member returns one.

.. rust:trait:: Procedure

   A call that a :ref:`server side function <rust-client-functions>` takes: a ``Call``, an
   ``EventCall`` or a ``CallTemplate``. A member of a service that takes a call takes
   ``&impl Procedure``.

.. rust:struct:: Stream<T>

   A stream of the value of a call, which the server sends as the value changes. Its clones are the
   same stream, and dropping the last handle to it removes it. It is also a
   ``futures_core::Stream`` of its values, which skips the values a slow reader misses.

   .. rust:fn:: get(&self) -> Result<T>
                async get_async(&self) -> Result<T>

      The stream's latest value. Waits for the first value, and returns the error that ended the
      stream once it has ended.

   .. rust:fn:: borrow(&self) -> Result<StreamRef<T>>
                async borrow_async(&self) -> Result<StreamRef<T>>

      The stream's latest value without a copy, as ``get`` returns it. A ``StreamRef`` implements
      ``Deref`` to the value, and the stream updates while it is held.

   .. rust:fn:: changed(&self) -> Result<()>
                async changed_async(&self) -> Result<()>

      Waits for the stream's next value. Returns at once if the stream has a value that has not
      been read or waited for, and returns the error that ended the stream once it has ended.

   .. rust:fn:: changed_timeout(&self, timeout: Duration) -> Result<bool>

      Waits up to a timeout for the stream's next value, as ``changed`` does. Returns false if the
      timeout passes first.

   .. rust:fn:: rate(&self) -> f32

      The stream's rate, in Hertz. Zero is no limit.

   .. rust:fn:: set_rate(&self, rate: f32) -> Result<()>
                async set_rate_async(&self, rate: f32) -> Result<()>

      Sets the stream's rate, in Hertz. Zero is no limit.

   .. rust:fn:: remove(&self) -> Result<()>
                async remove_async(&self) -> Result<()>

      Removes the stream. Reading it then returns an ``Error::Stream``. Removing a stream that has
      ended does nothing.

   .. rust:fn:: id(&self) -> u64

      The server's id for the stream.

.. rust:struct:: Event

   An event, which fires each time its condition becomes true. Its clones are the same event, and
   dropping the last handle to it removes it. In async code, awaiting it waits for one firing.

   .. rust:fn:: wait(&self) -> Result<()>
                async wait_async(&self) -> Result<()>

      Waits for the event to fire. Returns at once for a firing that has not been waited for, and
      returns the error that ended the event once it has ended.

   .. rust:fn:: wait_timeout(&self, timeout: Duration) -> Result<bool>

      Waits up to a timeout for the event to fire, as ``wait`` does. Returns false if the timeout
      passes first.

   .. rust:fn:: stream(&self) -> Stream<bool>

      The event's stream, of a ``bool`` that is true once the event has fired.

   .. rust:fn:: remove(&self) -> Result<()>
                async remove_async(&self) -> Result<()>

      Removes the event. Waiting for it then returns an ``Error::Stream``. Removing an event that
      has ended does nothing.

   .. rust:fn:: id(&self) -> u64

      The server's id for the event's stream.

.. rust:trait:: RemoteObject

   A class of a service. The type of each class implements it, and wraps its base class. Two
   objects are equal when they have the same id, and objects order by their ids.

.. rust:fn:: cast<T: RemoteObject>(object: &impl RemoteObject) -> Option<T>

   The object as an object of the class ``T``, such as a ``SolarPanel`` returned as a
   ``DeployablePart``. Returns None if the object's own class is neither ``T`` nor derived from it.

.. rust:fn:: object_id(object: &impl RemoteObject) -> u64

   The server's id for an object.

.. rust:type:: Result<T> = std::result::Result<T, Error>

   The result of a call, or of another operation of the client.

.. rust:enum:: Error

   An error from the server, from the connection, or from the client.

   .. rust:variant:: Connection(ConnectionError)

      A failure to connect, or the end of a connection.

   .. rust:variant:: Server(ServerError)

      An exception thrown by a procedure on the server.

   .. rust:variant:: Stream(StreamError)

      A stream or event that was removed, or that cannot be added.

   .. rust:variant:: Encoding(EncodingError)

      A value the client cannot encode or decode.

   .. rust:variant:: Argument(ArgumentError)

      An argument the client cannot pass, such as a call through a null object.

   .. rust:fn:: is<E: Exception>(&self) -> bool

      Whether the error is the exception ``E``, a type from a service's stubs.

   .. rust:fn:: downcast<E: Exception>(self) -> std::result::Result<E, Error>

      The error as the exception ``E``, or the error itself if it is another error.

   .. rust:fn:: is_remote(&self) -> bool

      Whether the error comes from the server or the connection: every error but
      ``Error::Argument``, which the client returns before it makes a call.

   .. rust:fn:: is_closed(&self) -> bool

      Whether the error is from closing the connection: a call made after the close, or a call or
      stream waiting when it closed.

.. rust:struct:: ConnectionError

   A failure to connect, or the end of a connection.

   .. rust:field:: message: String

      What went wrong.

   .. rust:field:: status: Option<ConnectionStatus>

      The status the server refused the connection with.

   .. rust:field:: reason: Option<DisconnectReason>

      The reason the server gave for ending the connection.

   .. rust:field:: cause: Option<Arc<dyn std::error::Error + Send + Sync>>

      The error that caused this one, such as a failed write.

   .. rust:fn:: is_closed(&self) -> bool

      Whether the program closed the connection, as opposed to losing it.

.. rust:enum:: ConnectionStatus

   The status of a connection the server refused: ``MalformedMessage``, ``Timeout``,
   ``WrongProtocolVersion``, ``Denied``, or ``Other`` with the number of a status the client does
   not know.

   .. rust:fn:: name(&self) -> String

      The name of the status in the protocol, such as ``DENIED``.

.. rust:enum:: DisconnectReason

   The reason the server gave for ending a connection: ``Closed``, ``ServerStopped``, ``Removed``,
   ``MalformedMessage``, ``ProtocolError``, ``Timeout``, or ``Other`` with the number of a reason
   the client does not know.

   .. rust:fn:: name(&self) -> String

      The name of the reason in the protocol, such as ``SERVER_STOPPED``.

.. rust:struct:: ServerError

   An exception thrown by a procedure on the server.

   .. rust:field:: service: String

      The service of the exception, if the service lists it.

   .. rust:field:: name: String

      The name of the exception, if the service lists it.

   .. rust:field:: description: String

      The description of the error.

   .. rust:field:: stack_trace: String

      The stack trace on the server, if the server's verbose errors setting is on.

   .. rust:fn:: is<E: Exception>(&self) -> bool

      Whether the error is the exception ``E``.

.. rust:struct:: StreamError

   A stream or event that was removed, or that cannot be added. Its ``message`` field says what
   went wrong.

.. rust:struct:: EncodingError

   A value the client cannot encode or decode. Its ``message`` field says what went wrong.

.. rust:struct:: ArgumentError

   An argument the client cannot pass. Its ``message`` field says what went wrong.

.. rust:trait:: Exception

   The type of an exception a service lists. The stubs declare one for each exception, wrapping
   the ``ServerError``.

   .. rust:const:: SERVICE: &'static str

      The service that lists the exception.

   .. rust:const:: NAME: &'static str

      The name of the exception.

   .. rust:fn:: server_error(&self) -> &ServerError

      The server error the exception wraps.

.. rust:struct:: krpc::Expression
   :no-index:

   The methods the client adds to a :ref:`server side function <rust-client-functions>`.

   .. rust:fn:: run<T: function::Value>(&self, arguments: impl function::Arguments) -> Result<T>
                async run_async<T: function::Value>(&self, arguments: impl function::Arguments) -> Result<T>

      Runs the function once, in one game update, and returns its value. A function that waits
      spans several updates. The arguments are a tuple, with one value per parameter, or ``()`` for
      none.

   .. rust:fn:: stream<T: function::Value>(&self) -> Result<Stream<T>>
                async stream_async<T: function::Value>(&self) -> Result<Stream<T>>

      Adds a stream of the function's value. A ``Stream<()>`` runs a function with no value for its
      effects.

   .. rust:fn:: event(&self) -> Result<Event>
                async event_async(&self) -> Result<Event>

      Adds an event over the function, which fires when its ``bool`` value becomes true.

   .. rust:fn:: compile(&self) -> Result<()>
                async compile_async(&self) -> Result<()>

      Compiles the function on the server, so that its first run is as fast as later ones.

.. rust:trait:: function::Value

   A Rust type of a server side function's value, or of its parameter. ``Option`` holds a value
   that can be null, and ``()`` is the type of a function with no value.

.. rust:trait:: function::Arguments

   The arguments of a run of a server side function: a tuple, ``()`` for none, or a
   ``Vec<Box<dyn function::Argument>>`` for a number known only at run time.

.. rust:trait:: function::Argument

   An argument of a run of a server side function, a ``function::Value`` of its parameter's type.

.. _rust-api-reference:

Service API Reference
---------------------

.. include:: rust/api.inc
