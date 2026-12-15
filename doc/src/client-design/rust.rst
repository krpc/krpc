Rust Client Design
==================

The internal design of the Rust client. This page builds on the :doc:`shared client design
</client-design>` and the :doc:`client specification </client-spec>`. Usage is in
the :doc:`Rust guide </rust>`. Paths are relative to ``client/rust/``.

Each call blocks, as in the other typed clients, as most kRPC programs are scripts. The core is
async, on tokio, the runtime most Rust network code uses, so one connection carries many calls at
once. An :ref:`async API <rust-design-blocking>` exposes the core, on the same types.

Crate and Stubs
---------------

One crate, ``krpc-rust``, holds the runtime and the stubs of every service a release ships. The
library is ``krpc``, and the runtime is its root. The package takes its name from ``crates.io``,
where ``krpc`` was taken, and ``[lib] name`` gives the code the short name.

* ``clientgen`` and ``rust.tmpl`` in ``krpctools`` generate a module per service, re-exported at
  the root as ``krpc::space_center``. ``KRPC`` is a module too, with no feature.
* Each game service sits behind a cargo feature named as its module in kebab case, on by
  default, so a program compiles only the services it uses. The features list the services whose types each uses.
* The stubs name the client's crate as ``krpc`` by default, so a mod's stubs build in the
  program's crate. The shipped stubs pass ``--client-module crate``.
* The stubs name every std type by its full path, such as ``::std::string::String``. A service can
  declare a class named ``String`` or ``Object``.
* A name that is a keyword takes a trailing ``_``, as in ``type_``, and so does a static method
  parameter named ``connection``. A call template drops the ``_``, as in ``type_call_template``.
* The ``_call`` and ``_call_template`` forms of a member ``foo`` take ``__`` in place of ``_``
  where the scope has a member of that name, as in ``foo__call``. The C++ client names
  its helpers the same way, for the reasons on its :doc:`design page </client-design/cpp>`.
* ``krpc`` commits no generated code. Bazel builds the stubs, the ``prost`` code of ``krpc.proto``
  and the features, and ``:crate`` assembles the crate as ``crates.io`` takes it. A program's build
  then needs neither ``protoc`` nor ``clientgen``.
* The ``prost`` code of ``krpc.proto`` is the private module ``schema``, which the testee reaches
  through ``__private``. No API a program uses names a message or a ``prost`` type, so a ``prost``
  release changes no API of the crate.

Calls
-----

Each member makes its call and blocks. Beside it, the stubs generate two more forms:

.. code-block:: rust

   let altitude = flight.mean_altitude()?;                // f64
   let call = flight.mean_altitude_call();                // Call<f64>
   let stream = call.stream()?;                           // Stream<f64>
   let template = Flight::mean_altitude_call_template();  // CallTemplate<f64>

* **The** ``_call`` **form returns the call, built without sending it.** ``Call<T>`` implements
  ``IntoFuture``, so async code awaits it as a ``CallFuture``. ``wait()`` makes the call and
  blocks, and ``stream()`` adds a stream of it. The member is ``self.<member>_call(...).wait()``.
* **A stream is a method of the call**, as in C++, in place of a ``_stream`` form per member. Such
  a form would double the methods on docs.rs.
* **A member that takes a call takes** ``&impl Procedure``, a sealed trait of ``Call<T>``,
  ``EventCall`` and ``CallTemplate<T>``. A program passes any form of a call, and the protobuf
  message of a call stays out of the API.
* **A member is a function that blocks, not a builder.** A builder value cannot be passed to ``?``
  in stable Rust, so a call that returned one would need a final verb at every use, such as
  ``.wait()?``.
* **An argument with a default is an** ``Option``. ``None`` leaves it out of the request, and the
  server fills in the default, so the stubs copy no default values. A nullable argument defaults to
  null, so ``None`` stands for both. Adding a defaulted parameter changes the signature, as in C#,
  Java and C++.
* A ``_call`` form is ``#[must_use]``, so a call left without ``.await`` or ``wait()`` warns.
* **A member that returns an event returns an** ``Event``. Its ``_call`` form returns an
  ``EventCall``, whose ``event()`` makes the call and registers the event's stream. It has no call
  template.
* A property is a getter ``name()`` and a setter ``set_name(value)``, as Rust names accessors. A
  static method is an associated function that takes the connection first, and ``Class::bind`` returns
  a ``<Class>Bound`` that binds it, as C#'s ``Bind`` does.
* A call template is an associated ``<member>_call_template()``, built with no connection.

Connection
----------

A ``Connection`` is an ``Arc`` of the connection's state, so it is ``Clone``, ``Send`` and
``Sync``. Every service, object, stream and event holds a ``Connection``. Two tasks on the
connection's runtime carry the socket:

* **The writer task** takes framed messages from an unbounded channel, and writes each in full,
  as a partial message breaks the framing. A write error fails the connection.
* **The reader task** reads each message and handles it. It holds the state through a ``Weak``, so
  it keeps no connection alive.

A call takes a request id, adds a pending slot with a ``oneshot`` sender and queues its request,
all before it returns a ``Request`` holding the receiver. The reader sends each response to its
slot. Requests reach the server in the order they were made.

* **A dropped call abandons its slot.** Dropping the ``Request`` moves the id and the slot's hook
  from the pending slots to the abandoned ones, and the reader drops the response when it arrives.
  ``tokio::time::timeout`` then gives a per-call timeout with no timeout parameters. A response with
  an id in neither set is a protocol error.
* **A slot can carry a hook** that the reader runs with the result, before it reads the next
  message. A call that adds a stream registers the stream there, so the stream's first update always
  finds it. The hook of an abandoned add queues a ``RemoveStream`` in its place, and an add dropped
  after its hook ran removes the stream it registered.
* **The stall timeout** bounds a message once its first byte arrives. A stalled message fails the
  connection with a ``disconnect`` giving ``TIMEOUT``.

Lifetime
^^^^^^^^

* The connection closes on ``close()``, on a connection failure, or when its last handle is
  dropped. Dropping the state drops the writer's channel, and the writer shuts the socket down.
* ``close()`` fails the waiting calls at once, as the server can answer them before it reads the
  ``disconnect``. It then queues the ``disconnect`` and a shutdown of the socket. It waits up to a
  second for the writer task to send them, and for the server to close the socket. A write blocked
  on a full send buffer leaves the wait to time out. A second ``close()`` does nothing.
* ``close()`` after a failure waits for the writer task alone, which sends the ``disconnect``
  that answers a protocol error.
* After a close or a failure, the state holds the error. Each waiting call and each later call
  returns it, and each stream ends with it.
* The tasks run on the connection's own thread for ``connect``, and on the caller's runtime for
  ``connect_async``. When that runtime shuts down, the connection ends with it.

Streams and Events
------------------

``stream.rs`` holds the streams. A ``StreamState`` is the state the handles of one stream share,
held in the connection's state by id. ``Stream<T>`` and ``Event`` are the handles, and a clone is
the same stream.

* **The state counts values.** It holds the latest result, the number of values the stream has had,
  and the number read or waited for. ``changed()`` returns once the count passes the one seen when
  it began, so a value that arrives between two waits is not missed.
* **A** ``watch`` **channel wakes the waits.** Each change sends on it, and a wait checks the state
  again on each wake. Every task waiting on a stream wakes on its change.
* **An event counts its firings** the same way, as the true values of its stream.
* **A value decodes when it is read.** The first typed handle also sets a check of the value's type.
  An update that fails the check is dropped, so the stream keeps its last value.
* **A borrow shares one decoded value.** ``borrow()`` returns a ``StreamRef<T>``, an ``Arc`` of the
  value decoded from one update, shared by the borrows of that update. It holds no lock, so two
  borrows on one thread cannot deadlock, and the stream updates while one is held. A value type is
  then ``Send + Sync``, as every type a service returns is.
* **Dropping the last handle removes the stream.** A count of handles reaches zero in ``Drop``,
  which ends the stream and queues a ``RemoveStream`` request at once. ``Drop`` cannot await, so the
  request has no response. It reaches the server before any later call.
* **There are no callbacks.** A program awaits ``changed()`` in a task, beside its other futures in
  ``tokio::select!``, or iterates the stream, as async Rust code does. The ``callbacks`` profile is
  optional.
* **A stream is a** ``futures_core::Stream``, so the ``StreamExt`` methods of ``futures`` and
  ``tokio-stream`` work on it. Each item is the latest value, as in a ``watch`` channel.
* **An** ``Event`` **is a future too**, which waits for one firing, for the common case of waiting
  once.

The client has no ``conditions`` profile, as JavaScript has none. A condition holds a
value still while a thread reads it and waits. A task reads a value and waits with no lock.

Server Side Functions
---------------------

``function.rs`` runs, streams and adds an event over an ``Expression``, at a Rust type:

.. code-block:: rust

   let (altitude, speed) = function.run::<(f64, f64)>(())?;

* **The** ``Value`` **trait maps a Rust type to the server's**: the scalars, ``Option``, ``Vec``,
  ``HashSet``, ``HashMap``, arrays, tuples of up to six, and each generated class, enumeration and
  structure, by service and name. ``()`` is a function with no value.
* **A class matches its relatives.** The server passes an object of a derived class to a parameter
  of its base, and the client decodes an object as its own class. So a class type matches its own
  class, its bases and the classes derived from it.
* **The client checks the type against the function**, as C++ does. It reads the function's value
  and parameter types once, and caches them by the function's id, as reading them makes a call per
  property of each type. A mismatch is an ``Error::Argument`` before the run.
* A top-level ``Option`` accepts any nullability, and one in a collection must match it.
* The arguments are a tuple, or a ``Vec<Box<dyn Argument>>`` for a count known at run time.

.. _rust-design-blocking:

Blocking and Async
------------------

Most kRPC programs are scripts. For a script, ``#[tokio::main]``, ``async fn`` and the ``Send``
errors of async code cost effort and gain nothing, so the members block. Async code uses the
``_call`` forms and the ``_async`` methods of the connection, on the same types:

.. code-block:: rust

   // Blocking
   let altitude = vessel.flight(None)?.mean_altitude()?;
   // Async
   let flight = vessel.flight_call(None).await?;
   let altitude = flight.mean_altitude_call().await?;

* **A blocking call queues its request from the calling thread.** ``wait()`` then blocks on the
  ``Request`` with ``blocking_recv``, and decodes the result there. A blocking read of a stream or
  an event checks its state under the lock first, and returns from the calling thread when it
  holds a value. Each other method of the connection that blocks spawns its ``_async`` form on the
  connection's runtime, and blocks on its result the same way.
* **A blocking connection runs a runtime on a thread of its own.** ``connect`` starts it, on a
  thread named ``krpc``. The reader task runs there, so streams update while the program blocks.
  The connection holds the thread, and dropping its last ``Connection`` stops the runtime.
* **An async connection runs on the caller's runtime.** A connection from ``connect_async`` serves the
  blocking members too, from any thread outside that runtime.
* **A blocking call inside a runtime panics**, as ``blocking_recv`` does, and as tokio and
  ``reqwest`` do. Blocking there would stall the runtime's other tasks.
* **The timed waits** ``changed_timeout`` and ``wait_timeout`` return whether the wait ended before
  the timeout, as ``Condvar::wait_timeout`` does. A blocking program has no
  ``tokio::time::timeout``.

Alternatives ruled out:

* **An async-first API**, with every member returning a call that is awaited, or blocked on with
  ``.wait()``. Every call in a script then needs a verb, and a call left without one does nothing.
* **A cargo feature that swaps the blocking API for an async one**, as the ``krpc-client`` crate's
  ``tokio`` feature does. Cargo unifies features across a build, so one crate that turns it on
  changes the API for every other crate in the build.
* **A blocking stub module**, as in ``reqwest::blocking``. It doubles the generated code, and
  duplicates every class type with conversions between the two.
* **An async extension trait per class**, imported to give ``vessel.name().await``. A method is
  then missing until its trait is imported, and importing both styles makes every call ambiguous.
* **A** ``block_on`` **per call** over a current-thread runtime the client owns. The reader
  would run only inside a call, so streams would stop updating between calls.
* **A second transport on** ``std::net``, with a reader thread. A blocking program would not depend
  on tokio, but every transport would have two implementations and two conformance runs.

The ``conformance`` target runs the testee, which calls each member and blocking method. The
``conformance-async`` target runs the testee built with its ``async`` feature, which awaits each
``_call`` and ``_async`` form. A macro picks the form, so the two builds share one source. In the
blocking build, each task is a thread, which polls its commands' futures without a runtime. A
blocking call cannot be interrupted, so the interrupt tests are unsupported there.

Errors
------

Every error is a ``krpc::Error``, the one error type a ``Result`` carries. Its variants are
``Connection``, ``Server``, ``Stream``, ``Encoding`` and ``Argument``, each a struct of its own.

* **A service exception is a newtype over** ``ServerError``, implementing the ``Exception`` trait
  with its service and name as constants. A call still returns ``Error::Server``. ``Error::is`` and
  ``Error::downcast`` compare the service and name, so no registry builds the error.
* **No variant is the remote error**, as the enum is every error. ``Error::is_remote`` stands for
  it, true for every variant but ``Argument``.
* **The enum is** ``#[non_exhaustive]``, so adding a kind of error breaks no program.
* The message of an exception with no type starts with ``Service.Name:``. Each exception type
  submits its service and name to an ``inventory`` registry, as a class does. Stubs built outside
  the crate register their own the same way.

Transports
----------

TCP/IP and local sockets use tokio's ``TcpStream`` and ``UnixStream``, each split into a read half
and a write half. tokio has no ``UnixStream`` on Windows, so a local socket there is opened and
connected with ``socket2``, then handed to tokio as a ``TcpStream``, which polls it as it polls a
TCP socket.

``default_socket_path`` follows the shared rule. On Unix it reads the user name from the account
database, as ``USER`` is unset in a process started without a login shell.

Values encode with ``prost::encoding``, so the client has no varint code of its own.

API Reference
-------------

The reference is on this site, like the other clients' references: the client's own types in the
guide, and the services' from ``docgen``. docs.rs has the crate's doc comments as well.

* **The pages use the Rust domain of** `sphinx-rs <https://pypi.org/project/sphinx-rs>`_. It has
  only the directives and roles ``docgen`` and the guide write: ``module``, ``struct``, ``enum``,
  ``trait``, ``type``, ``fn``, ``field``, ``variant`` and ``const``.
* **A member's signature is its blocking form.** The service's page names the ``_call`` and
  ``_call_template`` forms once.
* **Each path in a signature links to the type it names.** A path to no documented item, such as
  ``krpc::Result``, stays plain text.

Alternatives ruled out:

* **sphinxcontrib-rust.** Its directives are the output of its own generator from the crate's
  source, with options it calls an unstable internal interface. Installing it builds a binary with
  ``cargo``, which the hermetic docs build cannot run.
* **docs.rs alone.** The reference would leave this site, without the pages' examples and their
  links to the guides.

Mapping the Spec to Rust
------------------------

.. list-table::
   :header-rows: 1

   * - Spec
     - Rust
   * - Calls
     - A function per member, which blocks. Its ``_call`` form returns a ``Call<T>``, which async
       code awaits
   * - Streams, events
     - ``Stream<T>`` and ``Event``, from ``stream()`` on a call and from an event. Their reads and
       waits block, and have ``_async`` forms
   * - Callbacks
     - None. See `Streams and Events`_
   * - Conditions
     - None. See `Streams and Events`_
   * - Scoping construct
     - ``Drop``. Dropping the last handle to a stream removes it
   * - Closing a connection
     - ``Connection::close()``, or dropping the last handle
   * - Remote error
     - ``Error::is_remote``
   * - Connection, stream, encoding error
     - ``Error::Connection``, ``Error::Stream`` and ``Error::Encoding``.
       ``KRPC.StreamRemovedException`` is ``Error::Stream``
   * - Server error, with or without a type
     - ``Error::Server``, matched with ``Error::is`` against a generated exception type
   * - Argument error
     - ``Error::Argument``
   * - Null object, nullable value
     - ``Option``. A type that is not an ``Option`` cannot hold null, so those tests are unsupported
   * - Skipped argument
     - Unsupported for an argument with no default, as Rust has no way to leave one out
   * - List, tuple, set, dictionary
     - ``Vec``, an array for a tuple whose values share one type and a tuple for another,
       ``HashSet``, ``HashMap``. An argument is borrowed, as a slice or a reference
   * - Timeouts
     - ``Option<Duration>``, with ``None`` for no timeout. A ``Duration`` cannot be negative or NaN,
       so those tests are unsupported
   * - Interrupting a call or a wait
     - Dropping the future of its async form. A blocking call cannot be interrupted
   * - Object equality, hashes, ordering
     - ``Eq``, ``Hash`` and ``Ord`` by id, whichever connection returned the object. A structure
       is ``PartialOrd`` when each of its fields is, and also ``Ord`` when it is ``Eq``
   * - Static method
     - ``Class::method(&conn, ...)``, or ``Class::bind(&conn).method(...)``
   * - Getting a call as a value
     - ``<member>_call()``, or ``<member>_call_template()`` for a call template
   * - Value type of a server side function
     - A Rust type implementing ``Value``, checked against the function's
   * - Flags enumeration
     - A struct of constants, combined with ``|``, ``&``, ``^`` and ``!``, as in the ``bitflags``
       crate
   * - Deprecation
     - ``#[deprecated]``, reported by the compiler at each use
