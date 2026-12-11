.. _service-api-multi-tick:

Multi-Tick RPCs
===============

A procedure that waits for the game returns an *operation*: an iterator of steps that the server
runs over several ticks. A tick is a server update in which the game is not paused. The client's
call returns once the operation ends. Here ``Decouple`` fires a decoupler, waits for the new vessel,
then returns it:

.. literalinclude:: /scripts/extending/multi-tick/Decouple.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

The method body runs in the call. The server then takes the iterator's steps, up to the first one
that waits, in the same tick. Each step says when the iterator resumes.

The service definitions mark the procedure ``multi_tick``, and the API reference shows it as
Multi-Tick. An operation can complete in the update it starts in, so the mark means the call may
take more than one update.

Steps
-----

.. list-table::
   :header-rows: 1
   :widths: 40 60

   * - Step
     - Resumes
   * - ``Step.Next``
     - In the next server update, paused or not.
   * - ``Step.Ticks (ticks)``
     - After the given number of ticks. A paused update does not count.
   * - ``Step.Until (condition)``
     - Once the condition holds. The condition is checked at once, then in each update.
   * - ``Step.Until (condition, timeoutTicks, message)``
     - As above. The call fails with a ``TimeoutException`` and the message once the condition
       has not held for the given number of ticks.
   * - ``Step.Update``
     - In the game's frame update, where loading a scene or spawning a kerbal works. Both
       misbehave in the physics update where RPCs run.
   * - ``Step.Return (value)``
     - Never. The operation ends with the value.

An operation with no value is an ``Operation``, built with ``Operation.Of``. An operation that
returns a ``T`` is an ``Operation<T>``, built with ``Operation.Of<T>``, and its last step is a
``Step.Return``. The procedure's return type is then ``T``, so clients see the same signature as
for a procedure that returns at once.

An exception thrown by the iterator fails the call with that exception.

Cleanup
-------

The server disposes the iterator when the operation ends, fails, or is dropped as its client
disconnects. Disposing it runs its pending ``finally`` blocks, so a ``finally`` releases what the
operation holds:

.. literalinclude:: /scripts/extending/multi-tick/Cleanup.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

A ``finally`` block runs with the client of the call that started the operation, even after that
client disconnects.

Property Setters
----------------

A setter that waits for the game is a method marked ``KRPCPropertySetter``. It takes the property's
value and returns an operation, and the property declares only a getter:

.. literalinclude:: /scripts/extending/multi-tick/Setter.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

Clients set the property as they set any other. ``nameof`` names the property, so the compiler
checks the name.

Property Getters
----------------

A getter that waits for the game returns an ``Operation<T>``. Clients see a property of type
``T``:

.. literalinclude:: /scripts/extending/multi-tick/Getter.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

A property whose getter is an operation has no set accessor. Its setter is a method marked
``KRPCPropertySetter`` that takes a ``T``.

Streams and Functions
---------------------

A stream runs an operation, and starts it again once it ends. During a run the stream keeps its
last value, and the run advances in every update, whatever the stream's rate. Removing the stream
disposes the run. A run that fails ends the stream with its error.

A stream of an operation that acts on the game, such as ``SpaceCenter.WarpTo``, repeats the action
after each run. Mark an operation :cs:attr:`KRPCNotStreamable` when a repeat would break the game,
such as a scene load, so that a stream of it fails.

A :ref:`server side function <server-side-functions>` that calls an operation waits for it, and
its run ends on a later tick. A function stream or event runs the function as a stream runs an
operation.
