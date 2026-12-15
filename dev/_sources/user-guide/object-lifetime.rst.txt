Object Lifetime
===============

Many remote procedures return an object: a vessel, a part, a part module, a maneuver node, a
reference frame. Each of these identifies something in the game, and every call made through
it looks up that game state. An object therefore keeps working when the game destroys and
rebuilds what it identifies, and raises ``KRPC.ObjectDestroyedException`` once it has been
destroyed for good.

Objects Across a Load
---------------------

Loading a save, quickloading and reverting all replace the game's own objects. A vessel's
parts are rebuilt the same way whenever it comes back into range.

An object obtained beforehand goes on working, and reads the state of the loaded game. So you
can hold onto a part's parachute across a quickload:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/object-lifetime/Quickload.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

Destroyed Objects
-----------------

Once what an object identifies is destroyed, every member of it that reads the game raises
``KRPC.ObjectDestroyedException``. Catch it as you would any other exception the client
library defines:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/object-lifetime/DestroyedPart.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

The ``KRPC`` API reference for each client language documents it alongside the other
exceptions the server raises.

What destroys an object depends on what it identifies:

* a part, once it is destroyed, or its vessel is destroyed or recovered
* a vessel, once it is destroyed or recovered
* a maneuver node, once it leaves the vessel's flight plan, which includes every node the
  vessel had before a game was loaded
* a science subject, once the game state it was read from is replaced

A client can also destroy an object itself. A crew member is identified by the kerbal's name,
which is the key the game's roster holds it under. Setting ``CrewMember.Name`` therefore
destroys every object for that kerbal, including the one the name was set through, and the
crew member has to be obtained again under the new name.

An object the server builds on request identifies nothing in the game, and lasts until the
client removes it:

* ``ReferenceFrame.Remove``, for a frame from ``ReferenceFrame.CreateRelative`` or
  ``ReferenceFrame.CreateHybrid``
* ``Orbit.Remove``, for an orbit from ``Orbit.CreateFromPositionAndVelocity`` or
  ``Orbit.CreateFromOrbitalElements``
* ``ResourceTransfer.Remove``, for a transfer between two parts

Removing one destroys whatever was built on it: a reference frame defined against a removed
frame or orbit, and the flight information measured in a removed frame.

Each of these belongs to the client that created it. Two clients that create the same
reference frame get one each, and removing one leaves the other intact. The server removes a
client's remaining objects when it disconnects.

A few members read no game state and so raise nothing, such as the part a part module belongs
to or the name of a field. These return a value as they always did, and the object one of them
returns raises the exception when it is used.

Loading a game also drops the server's own record of a destroyed object. Using such an object
raises the same exception, and a fresh one has to be obtained from the vessel, its parts, or
wherever the first came from.

Unloaded Objects
----------------

A vessel far enough from the active vessel is *unloaded*. The game keeps it as orbital data
and a description of its parts, and instantiates those parts again when it comes back into
range.

The vessel itself reads normally. Its parts are not instantiated, and using one raises
``KRPC.ObjectNotLoadedException``. ``Vessel.Loaded`` reports whether a vessel's parts are
available.

The object stays valid throughout, and the part works again once the game loads the vessel.
Other objects raise the same error while the game has not loaded them:

* a vessel, crew member, contract, alarm or waypoint, while the game is part way through a load
* a maneuver node, while the game computes no flight plan for its vessel
* a comm link, while it is not part of its vessel's control path
* the editor vessel, while the editor is starting up

A stream over an object that is not loaded keeps its last value, and carries on once the object
loads. A stream over an object that is destroyed ends with ``KRPC.ObjectDestroyedException``.

A procedure available only in some game scenes, such as a vessel's controls, raises
``KRPC.UnsupportedSceneException`` in the others. A stream over it keeps its last value in those
scenes, and carries on when the game returns to one where it is available.

``KRPC.GameStateLoads`` counts the game states that have finished loading. A stream of it updates
when a load is complete.

A stream or event over a :ref:`server side function <server-side-functions>` ends with
``KRPC.ObjectNotLoadedException`` or ``KRPC.UnsupportedSceneException``, unless the function catches
it.

Objects in the Editor
---------------------

The vessel under construction in the VAB or the SPH follows the same rules, and everything the
editor holds is loaded. The editor holds one vessel, so a part removed from it is destroyed
and raises ``KRPC.ObjectDestroyedException``.

Loading a craft into the editor starts a new vessel and destroys the parts of the vessel it
replaces, whether or not it is the craft the editor already had. A part is identified by a
number that is unique within one vessel, and a craft file carries those numbers with it, so a
part of the old vessel is indistinguishable from the new part with the same number.

Undo and redo rebuild the vessel the editor already has, and the rebuilt parts keep their
numbers. Objects for the parts an undo leaves in place go on working, and an object for a part
an undo removes raises ``KRPC.ObjectDestroyedException``. Obtain a part again after an undo
followed by a redo.

Leaving the editor destroys the vessel it had open, along with every object reached through
``SpaceCenter.Editor``: its parts, their part modules, its stages and its resources. Obtain
these again on returning to the editor.

Objects in Other Services
-------------------------

The same rules hold for every service.

A line or a marker from the ``Drawing`` service and a panel or a button from ``UI`` are
destroyed by their own removal, by the service's ``Clear``, or by a scene change. A force from
``Debug.AddForce`` is destroyed by its removal, by a scene change, or with the part it is applied
to. The server also removes what a client created when that client disconnects.

An object for something carried by a part lives as long as that part. A RemoteTech antenna, an
Infernal Robotics servo, a docking camera, a SCANsat scanner, and a Raster Prop Monitor
computer or external camera are destroyed once their part is destroyed, or once the
part loses the module that provides them.

A MechJeb rover waypoint is destroyed once the rover autopilot's waypoints are cleared or
replaced.

A Raster Prop Monitor monitor is a prop in its part's IVA, which KSP builds only for the active
vessel. It is not loaded while its part has no IVA, and works again once the vessel is active.
A Raster Prop Monitor display is kept by the service, and lasts until the server stops.

An Infernal Robotics servo group is identified by its vessel and the group's name. Renaming a
group destroys every object for it, exactly as renaming a kerbal does, and the group has to be
obtained again under the new name.

An object for a record the game keeps looks that record up on every call. An alarm, a contract
and its parameters, and a Kerbal Alarm Clock alarm all keep working across a load, and
removing an alarm or a waypoint destroys the object for it. A waypoint created by a client is
left out of the save, and lasts as long as the game state it was created in.

A comm link is a hop in a vessel's control path, and reports the path as it currently is. If
the path stops using that hop, the link reports itself as not connected, which is the
not-loaded case above. It works again once the path uses the hop again.

A member that needs a mod raises ``KRPC.InvalidOperationException`` while that mod is not
available. The message names the mod and the reason, such as "not installed".
