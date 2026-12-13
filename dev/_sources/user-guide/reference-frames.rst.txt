.. cs:namespace:: KRPC.Client.Services.SpaceCenter
.. cpp:namespace:: krpc::services::SpaceCenter
.. java:package:: krpc.client.services.SpaceCenter
.. lua:currentmodule:: SpaceCenter
.. py:currentmodule:: SpaceCenter

.. _reference-frames:

Reference Frames
================

.. contents::
   :local:

Introduction
------------

All of the positions, directions, velocities and rotations in kRPC are relative
to something, and *reference frames* define what that something is.

A reference frame specifies:

* The position of the origin at (0,0,0)
* the direction of the coordinate axes x, y, and z
* the linear velocity of the origin (if the reference frame moves)
* The angular velocity of the coordinate axes (the speed and direction of rotation of the axes)

.. note:: KSP and kRPC use a left-handed coordinate system. :ref:`user-guide-handedness`
   explains what this means for directions and rotations.

Origin Position and Axis Orientation
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

The following gives some examples of the position of the origin and the
orientation of the coordinate axes for various reference frames.

Celestial Body Reference Frame
""""""""""""""""""""""""""""""

.. figure:: /images/reference-frames/celestial-body.png
   :align: right
   :figwidth: 250

   The reference frame for a celestial body, such as Kerbin. The equator is
   shown in blue, and the prime meridian in red. The black arrows show the
   coordinate axes, and the origin is at the center of the planet.

The reference frame obtained by calling :attr:`CelestialBody.reference_frame`
for Kerbin has the following properties:

* The origin is at the center of Kerbin,

* the y-axis points from the center of Kerbin to the north pole,

* the x-axis points from the center of Kerbin to the intersection of the prime
  meridian and equator (the surface position at 0° longitude, 0° latitude),

* the z-axis points from the center of Kerbin to the equator at 90°E longitude,

* and the axes rotate with the planet, i.e. the reference frame has the same
  rotational/angular velocity as Kerbin.

This means that the reference frame is *fixed* relative to Kerbin -- it moves
with the center of the planet, and also rotates with the planet. Therefore,
positions in this reference frame are relative to the center of the planet. The
following code prints out the position of the active vessel in Kerbin's
reference frame:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselPosition.rs
         :language: rust

For a vessel sat on the launchpad, the magnitude of this position vector will be
roughly 600,000 meters (equal to the radius of Kerbin). The position vector will
also not change over time, because the vessel is sat on the surface of Kerbin
and the reference frame also rotates with Kerbin.

Vessel Orbital Reference Frame
""""""""""""""""""""""""""""""

.. figure:: /images/reference-frames/vessel-orbital.png
   :align: right
   :figwidth: 350

   The orbital reference frame for a vessel.

Another example is the orbital reference frame for a vessel, obtained by calling
:attr:`Vessel.orbital_reference_frame`. This is fixed to the vessel (the origin
moves with the vessel) and is orientated so that the axes point in the orbital
prograde/normal/radial directions.

* The origin is at the center of mass of the vessel,

* the y-axis points in the prograde direction of the vessels orbit,

* the x-axis points in the anti-radial direction of the vessels orbit,

* the z-axis points in the normal direction of the vessels orbit,

* and the axes rotate to match any changes to the prograde/normal/radial directions,
  for example when the prograde direction changes as the vessel continues on its
  orbit.

Vessel Reference Frame
""""""""""""""""""""""

.. figure:: /images/reference-frames/vessel-aircraft.png
   :align: right
   :figwidth: 350

   The reference frame for an aircraft.

Another example is :attr:`Vessel.reference_frame`. As with the previous example,
it is fixed to the vessel (the origin moves with the vessel), however the
orientation of the coordinate axes is different. They track the orientation of
the vessel:

* The origin is at the center of mass of the vessel,

* the y-axis points in the same direction that the vessel is pointing,

* the x-axis points out of the right side of the vessel,

* the z-axis points downwards out of the bottom of the vessel,

* and the axes rotate with any changes to the direction of the vessel.

Linear Velocity and Angular Velocity
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

Reference frames move and rotate relative to one another. For example, the
reference frames discussed previously all have their origin position fixed to
some object (such as a vessel or a planet). This means that they move and rotate
to track the object, and so have a linear and angular velocity associated with
them.

For example, the reference frame obtained by calling
:attr:`CelestialBody.reference_frame` for Kerbin is fixed relative to
Kerbin. This means the angular velocity of the reference frame is identical to
Kerbin's angular velocity, and the linear velocity of the reference frame
matches the current orbital velocity of Kerbin.

Available Reference Frames
--------------------------

kRPC provides the following reference frames:

.. tabs::

   .. group-tab:: Python

      * :py:attr:`Vessel.reference_frame`
      * :py:attr:`Vessel.orbital_reference_frame`
      * :py:attr:`Vessel.surface_reference_frame`
      * :py:attr:`Vessel.surface_velocity_reference_frame`
      * :py:attr:`Vessel.orbit_speed_reference_frame`
      * :py:attr:`Vessel.surface_speed_reference_frame`
      * :py:attr:`Vessel.target_speed_reference_frame`
      * :py:attr:`CelestialBody.reference_frame`
      * :py:attr:`CelestialBody.non_rotating_reference_frame`
      * :py:attr:`CelestialBody.orbital_reference_frame`
      * :py:attr:`Orbit.reference_frame`
      * :py:attr:`Orbit.orbital_reference_frame`
      * :py:attr:`Node.reference_frame`
      * :py:attr:`Node.orbital_reference_frame`
      * :py:attr:`Part.reference_frame`
      * :py:attr:`Part.center_of_mass_reference_frame`
      * :py:attr:`DockingPort.reference_frame`
      * :py:attr:`Thruster.thrust_reference_frame`

   .. group-tab:: C#

      * :cs:prop:`Vessel.ReferenceFrame`
      * :cs:prop:`Vessel.OrbitalReferenceFrame`
      * :cs:prop:`Vessel.SurfaceReferenceFrame`
      * :cs:prop:`Vessel.SurfaceVelocityReferenceFrame`
      * :cs:prop:`Vessel.OrbitSpeedReferenceFrame`
      * :cs:prop:`Vessel.SurfaceSpeedReferenceFrame`
      * :cs:prop:`Vessel.TargetSpeedReferenceFrame`
      * :cs:prop:`CelestialBody.ReferenceFrame`
      * :cs:prop:`CelestialBody.NonRotatingReferenceFrame`
      * :cs:prop:`CelestialBody.OrbitalReferenceFrame`
      * :cs:prop:`Orbit.ReferenceFrame`
      * :cs:prop:`Orbit.OrbitalReferenceFrame`
      * :cs:prop:`Node.ReferenceFrame`
      * :cs:prop:`Node.OrbitalReferenceFrame`
      * :cs:prop:`Part.ReferenceFrame`
      * :cs:prop:`Part.CenterOfMassReferenceFrame`
      * :cs:prop:`DockingPort.ReferenceFrame`
      * :cs:prop:`Thruster.ThrustReferenceFrame`

   .. group-tab:: C++

      * :cpp:func:`Vessel::reference_frame`
      * :cpp:func:`Vessel::orbital_reference_frame`
      * :cpp:func:`Vessel::surface_reference_frame`
      * :cpp:func:`Vessel::surface_velocity_reference_frame`
      * :cpp:func:`Vessel::orbit_speed_reference_frame`
      * :cpp:func:`Vessel::surface_speed_reference_frame`
      * :cpp:func:`Vessel::target_speed_reference_frame`
      * :cpp:func:`CelestialBody::reference_frame`
      * :cpp:func:`CelestialBody::non_rotating_reference_frame`
      * :cpp:func:`CelestialBody::orbital_reference_frame`
      * :cpp:func:`Orbit::reference_frame`
      * :cpp:func:`Orbit::orbital_reference_frame`
      * :cpp:func:`Node::reference_frame`
      * :cpp:func:`Node::orbital_reference_frame`
      * :cpp:func:`Part::reference_frame`
      * :cpp:func:`Part::center_of_mass_reference_frame`
      * :cpp:func:`DockingPort::reference_frame`
      * :cpp:func:`Thruster::thrust_reference_frame`

   .. group-tab:: C

      * :c:func:`krpc_SpaceCenter_Vessel_ReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Vessel_OrbitalReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Vessel_SurfaceReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Vessel_SurfaceVelocityReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Vessel_OrbitSpeedReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Vessel_SurfaceSpeedReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Vessel_TargetSpeedReferenceFrame`
      * :c:func:`krpc_SpaceCenter_CelestialBody_ReferenceFrame`
      * :c:func:`krpc_SpaceCenter_CelestialBody_NonRotatingReferenceFrame`
      * :c:func:`krpc_SpaceCenter_CelestialBody_OrbitalReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Orbit_ReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Orbit_OrbitalReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Node_ReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Node_OrbitalReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Part_ReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Part_CenterOfMassReferenceFrame`
      * :c:func:`krpc_SpaceCenter_DockingPort_ReferenceFrame`
      * :c:func:`krpc_SpaceCenter_Thruster_ThrustReferenceFrame`

   .. group-tab:: Java

      * :java:meth:`Vessel.getReferenceFrame`
      * :java:meth:`Vessel.getOrbitalReferenceFrame`
      * :java:meth:`Vessel.getSurfaceReferenceFrame`
      * :java:meth:`Vessel.getSurfaceVelocityReferenceFrame`
      * :java:meth:`Vessel.getOrbitSpeedReferenceFrame`
      * :java:meth:`Vessel.getSurfaceSpeedReferenceFrame`
      * :java:meth:`Vessel.getTargetSpeedReferenceFrame`
      * :java:meth:`CelestialBody.getReferenceFrame`
      * :java:meth:`CelestialBody.getNonRotatingReferenceFrame`
      * :java:meth:`CelestialBody.getOrbitalReferenceFrame`
      * :java:meth:`Orbit.getReferenceFrame`
      * :java:meth:`Orbit.getOrbitalReferenceFrame`
      * :java:meth:`Node.getReferenceFrame`
      * :java:meth:`Node.getOrbitalReferenceFrame`
      * :java:meth:`Part.getReferenceFrame`
      * :java:meth:`Part.getCenterOfMassReferenceFrame`
      * :java:meth:`DockingPort.getReferenceFrame`
      * :java:meth:`Thruster.getThrustReferenceFrame`

   .. group-tab:: Lua

      * :lua:attr:`SpaceCenter.Vessel.reference_frame`
      * :lua:attr:`SpaceCenter.Vessel.orbital_reference_frame`
      * :lua:attr:`SpaceCenter.Vessel.surface_reference_frame`
      * :lua:attr:`SpaceCenter.Vessel.surface_velocity_reference_frame`
      * :lua:attr:`SpaceCenter.Vessel.orbit_speed_reference_frame`
      * :lua:attr:`SpaceCenter.Vessel.surface_speed_reference_frame`
      * :lua:attr:`SpaceCenter.Vessel.target_speed_reference_frame`
      * :lua:attr:`SpaceCenter.CelestialBody.reference_frame`
      * :lua:attr:`SpaceCenter.CelestialBody.non_rotating_reference_frame`
      * :lua:attr:`SpaceCenter.CelestialBody.orbital_reference_frame`
      * :lua:attr:`SpaceCenter.Orbit.reference_frame`
      * :lua:attr:`SpaceCenter.Orbit.orbital_reference_frame`
      * :lua:attr:`SpaceCenter.Node.reference_frame`
      * :lua:attr:`SpaceCenter.Node.orbital_reference_frame`
      * :lua:attr:`SpaceCenter.Part.reference_frame`
      * :lua:attr:`SpaceCenter.Part.center_of_mass_reference_frame`
      * :lua:attr:`SpaceCenter.DockingPort.reference_frame`
      * :lua:attr:`SpaceCenter.Thruster.thrust_reference_frame`

   .. group-tab:: JavaScript

      * :js:meth:`SpaceCenter.Vessel.getReferenceFrame`
      * :js:meth:`SpaceCenter.Vessel.getOrbitalReferenceFrame`
      * :js:meth:`SpaceCenter.Vessel.getSurfaceReferenceFrame`
      * :js:meth:`SpaceCenter.Vessel.getSurfaceVelocityReferenceFrame`
      * :js:meth:`SpaceCenter.Vessel.getOrbitSpeedReferenceFrame`
      * :js:meth:`SpaceCenter.Vessel.getSurfaceSpeedReferenceFrame`
      * :js:meth:`SpaceCenter.Vessel.getTargetSpeedReferenceFrame`
      * :js:meth:`SpaceCenter.CelestialBody.getReferenceFrame`
      * :js:meth:`SpaceCenter.CelestialBody.getNonRotatingReferenceFrame`
      * :js:meth:`SpaceCenter.CelestialBody.getOrbitalReferenceFrame`
      * :js:meth:`SpaceCenter.Orbit.getReferenceFrame`
      * :js:meth:`SpaceCenter.Orbit.getOrbitalReferenceFrame`
      * :js:meth:`SpaceCenter.Node.getReferenceFrame`
      * :js:meth:`SpaceCenter.Node.getOrbitalReferenceFrame`
      * :js:meth:`SpaceCenter.Part.getReferenceFrame`
      * :js:meth:`SpaceCenter.Part.getCenterOfMassReferenceFrame`
      * :js:meth:`SpaceCenter.DockingPort.getReferenceFrame`
      * :js:meth:`SpaceCenter.Thruster.getThrustReferenceFrame`

   .. group-tab:: Go

      * :go:meth:`spacecenter.Vessel.ReferenceFrame`
      * :go:meth:`spacecenter.Vessel.OrbitalReferenceFrame`
      * :go:meth:`spacecenter.Vessel.SurfaceReferenceFrame`
      * :go:meth:`spacecenter.Vessel.SurfaceVelocityReferenceFrame`
      * :go:meth:`spacecenter.Vessel.OrbitSpeedReferenceFrame`
      * :go:meth:`spacecenter.Vessel.SurfaceSpeedReferenceFrame`
      * :go:meth:`spacecenter.Vessel.TargetSpeedReferenceFrame`
      * :go:meth:`spacecenter.CelestialBody.ReferenceFrame`
      * :go:meth:`spacecenter.CelestialBody.NonRotatingReferenceFrame`
      * :go:meth:`spacecenter.CelestialBody.OrbitalReferenceFrame`
      * :go:meth:`spacecenter.Orbit.ReferenceFrame`
      * :go:meth:`spacecenter.Orbit.OrbitalReferenceFrame`
      * :go:meth:`spacecenter.Node.ReferenceFrame`
      * :go:meth:`spacecenter.Node.OrbitalReferenceFrame`
      * :go:meth:`spacecenter.Part.ReferenceFrame`
      * :go:meth:`spacecenter.Part.CenterOfMassReferenceFrame`
      * :go:meth:`spacecenter.DockingPort.ReferenceFrame`
      * :go:meth:`spacecenter.Thruster.ThrustReferenceFrame`

   .. group-tab:: Rust

      * :rust:fn:`krpc::space_center::Vessel::reference_frame`
      * :rust:fn:`krpc::space_center::Vessel::orbital_reference_frame`
      * :rust:fn:`krpc::space_center::Vessel::surface_reference_frame`
      * :rust:fn:`krpc::space_center::Vessel::surface_velocity_reference_frame`
      * :rust:fn:`krpc::space_center::Vessel::orbit_speed_reference_frame`
      * :rust:fn:`krpc::space_center::Vessel::surface_speed_reference_frame`
      * :rust:fn:`krpc::space_center::Vessel::target_speed_reference_frame`
      * :rust:fn:`krpc::space_center::CelestialBody::reference_frame`
      * :rust:fn:`krpc::space_center::CelestialBody::non_rotating_reference_frame`
      * :rust:fn:`krpc::space_center::CelestialBody::orbital_reference_frame`
      * :rust:fn:`krpc::space_center::Orbit::reference_frame`
      * :rust:fn:`krpc::space_center::Orbit::orbital_reference_frame`
      * :rust:fn:`krpc::space_center::Node::reference_frame`
      * :rust:fn:`krpc::space_center::Node::orbital_reference_frame`
      * :rust:fn:`krpc::space_center::Part::reference_frame`
      * :rust:fn:`krpc::space_center::Part::center_of_mass_reference_frame`
      * :rust:fn:`krpc::space_center::DockingPort::reference_frame`
      * :rust:fn:`krpc::space_center::Thruster::thrust_reference_frame`

Relative and hybrid reference frames can also be constructed from the above.

Custom Reference Frames
-----------------------

Custom reference frames can be constructed from the built in frames listed
above. They come in two varieties: 'relative' and 'hybrid'.

A relative reference frame is constructed from a parent reference frame, a fixed
position offset and a fixed rotation offset. For example, this could be used to
construct a reference frame whose origin is 10m below the vessel as follows, by
applying a position offset of 10 along the z-axis to
:attr:`Vessel.reference_frame`. Relative reference frames can be constructed by
calling :meth:`ReferenceFrame.create_relative`.

A hybrid reference frame inherits its components (position, rotation, velocity
and angular velocity) from the components of other reference frames. Note that
these components need not be fixed. For example, you could construct a reference
frame whose position is the center of mass of the vessel (inherited from
:attr:`Vessel.reference_frame`) and whose rotation is that of the planet being
orbited (inherited from :attr:`CelestialBody.reference_frame`). Hybrid
reference frames can be constructed by calling
:meth:`ReferenceFrame.create_hybrid`.

Each call returns a new frame, and the server holds it until the client removes
it or disconnects. Call :meth:`ReferenceFrame.remove` on a frame once you are
done with it.

A frame that follows a moving object inherits that component from the frame of
the object itself, instead of being constructed again on every update.

The parent reference frame(s) of a custom reference frame can also be other
custom reference frames. For example, you could combine the two example frames
from above: construct a hybrid reference frame, centered on the vessel and
rotated with the planet being orbited, and then create a relative reference that
offsets the position of this 10m along the z-axis. The resulting frame will have
its origin 10m below the vessel, and will be rotated with the planet being
orbited.

Converting Between Reference Frames
-----------------------------------

kRPC provides utility methods to convert positions, directions, rotations and
velocities between the different reference frames:


.. tabs::

   .. group-tab:: Python

      * :py:meth:`SpaceCenter.transform_position`
      * :py:meth:`SpaceCenter.transform_direction`
      * :py:meth:`SpaceCenter.transform_rotation`
      * :py:meth:`SpaceCenter.transform_velocity`

   .. group-tab:: C#

      * :cs:meth:`SpaceCenter.TransformPosition`
      * :cs:meth:`SpaceCenter.TransformDirection`
      * :cs:meth:`SpaceCenter.TransformRotation`
      * :cs:meth:`SpaceCenter.TransformVelocity`

   .. group-tab:: C++

      * :cpp:func:`SpaceCenter::transform_position`
      * :cpp:func:`SpaceCenter::transform_direction`
      * :cpp:func:`SpaceCenter::transform_rotation`
      * :cpp:func:`SpaceCenter::transform_velocity`

   .. group-tab:: C

      * :c:func:`krpc_SpaceCenter_TransformPosition`
      * :c:func:`krpc_SpaceCenter_TransformDirection`
      * :c:func:`krpc_SpaceCenter_TransformRotation`
      * :c:func:`krpc_SpaceCenter_TransformVelocity`

   .. group-tab:: Java

      * :java:meth:`SpaceCenter.transformPosition`
      * :java:meth:`SpaceCenter.transformDirection`
      * :java:meth:`SpaceCenter.transformRotation`
      * :java:meth:`SpaceCenter.transformVelocity`

   .. group-tab:: Lua

      * :lua:meth:`SpaceCenter.transform_position`
      * :lua:meth:`SpaceCenter.transform_direction`
      * :lua:meth:`SpaceCenter.transform_rotation`
      * :lua:meth:`SpaceCenter.transform_velocity`

   .. group-tab:: JavaScript

      * :js:func:`SpaceCenter.transformPosition`
      * :js:func:`SpaceCenter.transformDirection`
      * :js:func:`SpaceCenter.transformRotation`
      * :js:func:`SpaceCenter.transformVelocity`

   .. group-tab:: Go

      * :go:meth:`spacecenter.Service.TransformPosition`
      * :go:meth:`spacecenter.Service.TransformDirection`
      * :go:meth:`spacecenter.Service.TransformRotation`
      * :go:meth:`spacecenter.Service.TransformVelocity`

   .. group-tab:: Rust

      * :rust:fn:`krpc::space_center::SpaceCenter::transform_position`
      * :rust:fn:`krpc::space_center::SpaceCenter::transform_direction`
      * :rust:fn:`krpc::space_center::SpaceCenter::transform_rotation`
      * :rust:fn:`krpc::space_center::SpaceCenter::transform_velocity`

Visual Debugging
----------------

References frames can be confusing, and choosing the correct one is a challenge
in itself. To aid debugging, kRPCs drawing functionality can be used to
visualize direction vectors in-game.

:meth:`Drawing.add_axes` draws the axes of a reference frame as red, green and blue
arrows, for the x, y and z axes. :meth:`Drawing.add_direction_from_com` draws a
direction vector, starting from the center of mass of the active vessel. The
following code draws the axes of :attr:`Vessel.surface_reference_frame`, and a
labeled arrow in the direction of the vessel's velocity relative to the surface:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/VisualDebugging.rs
         :language: rust

.. note:: This example uses :attr:`Vessel.surface_velocity_reference_frame`, which is
   singular when the vessel's surface speed is zero (hovering, landed). Run it while the
   vessel is moving; on the launchpad the drawing calls will raise an error.

.. note:: The client must remain connected for the line to continue to be drawn,
          hence the infinite loop at the end of this example.

Examples
--------

The following examples demonstrate various uses of reference frames.

Navball directions
^^^^^^^^^^^^^^^^^^

This example demonstrates how to make the vessel point in various directions on
the navball:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballDirections.rs
         :language: rust

The code uses the vessel's surface reference frame
(:attr:`Vessel.surface_reference_frame`), pictured below:

.. image:: /images/reference-frames/vessel-surface.png
   :align: center

The first part instructs the auto-pilot to point in direction ``(0,1,0)``
(i.e. along the y-axis) in the vessel's surface reference frame. The y-axis of
the reference frame points in the north direction, as required.

The second part instructs the auto-pilot to point in direction ``(1,0,0)``
(along the x-axis) in the vessel's surface reference frame. This x-axis of the
reference frame points upwards (away from the planet) as required.

Finally, the code instructs the auto-pilot to point in direction ``(0,0,-1)``
(along the negative z axis). The z-axis of the reference frame points east, so
the requested direction points west -- as required.

Orbital directions
^^^^^^^^^^^^^^^^^^

This example demonstrates how to make the vessel point in the various orbital
directions, as seen on the navball when it is in 'orbit' mode. It uses
:attr:`Vessel.orbital_reference_frame`.

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/OrbitalDirections.rs
         :language: rust

This code uses the vessel's orbital reference frame, pictured below:

.. image:: /images/reference-frames/vessel-orbital.png
   :align: center

Surface 'prograde'
^^^^^^^^^^^^^^^^^^

This example demonstrates how to point the vessel in the 'prograde' direction on
the navball, when in 'surface' mode. This is the direction of the vessels
velocity relative to the surface:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/SurfacePrograde.rs
         :language: rust

.. note:: :attr:`Vessel.surface_velocity_reference_frame` is singular when the
   vessel's surface speed is zero (hovering, landed). Calling this when the
   vessel is stationary will raise an error.

This code uses the :attr:`Vessel.surface_velocity_reference_frame`, pictured
below:

.. image:: /images/reference-frames/vessel-surface-velocity.png
   :align: center

.. seealso:: If you only need the surface prograde or retrograde direction as a
   vector, rather than a reference frame to point the auto-pilot at,
   :attr:`Flight.surface_prograde` and :attr:`Flight.surface_retrograde` return
   it directly, matching the navball's surface mode.

.. _reference-frames-vessel-speed:

Vessel Speed
^^^^^^^^^^^^

This example demonstrates how to get the orbital and surface speeds of the
vessel, equivalent to the values displayed by the navball.

To compute the orbital speed of a vessel, you need to get the velocity relative
to the planet's *non-rotating* reference frame
(:attr:`CelestialBody.non_rotating_reference_frame`). This reference frame is
fixed relative to the body, but does not rotate.

For the surface speed, the planet's reference frame
(:attr:`CelestialBody.reference_frame`) is required, as this reference frame
rotates with the body.

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselSpeed.rs
         :language: rust

.. seealso:: :attr:`Vessel.orbit_speed_reference_frame` and
   :attr:`Vessel.surface_speed_reference_frame` give the same two speeds
   directly, in frames centered on the vessel and oriented like the navball is in
   each mode. See :ref:`reference-frames-navball-speed`.

.. _reference-frames-vessel-velocity:

Vessel Velocity
^^^^^^^^^^^^^^^

This example demonstrates how to get the velocity of the vessel (as a vector),
relative to the surface of the body being orbited.

To do this, a hybrid reference frame is required. This is because we want a
reference frame that is centered on the vessel, but whose linear velocity is
fixed relative to the ground.

We therefore create a hybrid reference frame with its rotation set to the
vessel's surface reference frame (:attr:`Vessel.surface_reference_frame`), and
all other properties (including position and velocity) set to the body's
reference frame (:attr:`CelestialBody.reference_frame`) -- which rotates with
the body.

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/VesselVelocity.rs
         :language: rust

.. seealso:: :attr:`Vessel.surface_speed_reference_frame` gives the same velocity
   without constructing a frame, although in its own prograde/normal/radial axes
   rather than as upwards, north and east components. See
   :ref:`reference-frames-navball-speed`.

.. _reference-frames-navball-speed:

Navball speed modes
^^^^^^^^^^^^^^^^^^^

The navball measures speed against one of three things, depending on the speed
mode it is in: the body being orbited ('orbit' mode), the surface of that body
('surface' mode) or the vessel's target ('target' mode).
:attr:`Vessel.orbit_speed_reference_frame`,
:attr:`Vessel.surface_speed_reference_frame` and
:attr:`Vessel.target_speed_reference_frame` are reference frames that move with
each of these in turn.

The velocity of the vessel in one of them is therefore the velocity the navball
shows in that mode, and :attr:`Flight.speed` is the speed it displays.

Each frame is also oriented like the navball is in that mode, in the same
arrangement as :attr:`Vessel.orbital_reference_frame`: the y-axis points where
the prograde marker does, the z-axis where the normal marker does and the x-axis
in the anti-radial direction, towards the body. A direction of
``(0,1,0)`` in the frame is therefore prograde and ``(0,-1,0)`` is
retrograde, whichever mode the frame is for, and the velocity of the vessel in
the frame points along its y-axis.

Because the velocity gives these frames their orientation, they are singular
when it is zero: the surface speed frame cannot be used by a vessel that is
stationary on the ground, nor the target speed frame by one that has matched
velocity with its target.

This example prints the speeds the navball shows in orbit and surface modes:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/NavballSpeed.rs
         :language: rust

.. note:: :attr:`Vessel.target_speed_reference_frame` requires a target to be
   set, and raises an error otherwise.

Angle of attack
^^^^^^^^^^^^^^^

This example computes the angle between the direction the vessel is pointing in,
and the direction that the vessel is moving in (relative to the surface):

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/AngleOfAttack.rs
         :language: rust

Note that the orientation of the reference frame used to get the direction and
velocity vectors does not matter, as the angle between two vectors is the same
regardless of the orientation of the axes. However, if we were to use a
reference frame that moves with the vessel, the velocity would return
``(0,0,0)``. We therefore need a reference frame that is not fixed relative to
the vessel. :attr:`CelestialBody.reference_frame` fits these requirements.

The angle computed here is the total angle between the two vectors, in the range
0° to 180°. This is not the same quantity as :attr:`Flight.angle_of_attack`,
which is the signed angle of attack in the vessel's pitch plane, in the range
-90° to +90° (with the sideways component reported separately by
:attr:`Flight.sideslip_angle`).

Landing Site
^^^^^^^^^^^^

This example creates a reference frame that is located on the surface of a body
at a given altitude, which could be used as the target for a landing auto pilot.
:meth:`CelestialBody.surface_reference_frame` creates the frame, and
:meth:`Drawing.add_axes` draws it.

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/reference-frames/LandingSite.rs
         :language: rust
