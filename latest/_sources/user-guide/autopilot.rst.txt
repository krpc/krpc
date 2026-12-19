AutoPilot
=========

kRPC provides an autopilot that can be used to hold a vessel in a chosen orientation. It
automatically tunes itself to cope with vessels of differing size and control authority.

This guide is in two parts. :ref:`Using the AutoPilot <using-the-autopilot>` covers
how to drive the autopilot and configure it for your craft, and is all most users need.
:ref:`How it works <how-it-works>` explains the control law and mathematics behind it,
for those who want to fully understand or extend it.

.. _using-the-autopilot:

Using the AutoPilot
-------------------

The autopilot holds a vessel pointing in a chosen orientation, automatically tuning
itself to the vessel's size and control authority. You give it a **reference frame**
defining where zero rotation is, and a **target attitude** in that frame — set as a full
rotation, as a direction for the nose, or as a direction together with an up vector (see
:ref:`Setting the target attitude <setting-target-attitude>` below for the full menu).

A minimal use case looks like this:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/autopilot/TargetPitchAndHeading.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

**wait** returns once the vessel has *settled* on the target: both the pointing error
and the vessel's angular velocity relative to the target must fall below a threshold, so it
does not return while the nose is still swinging through the target. A vessel turning with a
moving target has settled. The two thresholds are the **stopping angle
threshold** (default 1°) and the **stopping velocity threshold** (default 0.05 rad/s), and
both can be adjusted. **wait** also takes a ``timeout`` in seconds, after which it fails with
an error. A negative timeout, the default, waits indefinitely.

While the autopilot is engaged it keeps SAS switched off, so that the two do not fight
each other for control of the vessel. Attempting to enable SAS while the autopilot is
engaged fails with an error.

The autopilot handles structurally flexible craft automatically, detecting and
suppressing any structural oscillation (wobble) with no tuning required (see
:ref:`Flexible craft <flexible-craft>`). It models the authority and speed of aircraft
control surfaces (see :ref:`Aircraft and control surfaces <aircraft>`), and can ease
target changes in over time for smooth maneuvers (see :ref:`Smoothing target changes
<target-smoothing>`). Internally it is a two-loop cascade controller; if you want to know
how it turns an attitude error into control inputs, see :ref:`How it works <how-it-works>`.

.. _setting-target-attitude:

Setting the target attitude
^^^^^^^^^^^^^^^^^^^^^^^^^^^^

An orientation has two parts: where the nose points, and how the vessel is rolled about
that nose. The three primary ways to set the target differ in how much of the roll you
want to pin.

The three primary ways
""""""""""""""""""""""

* **target rotation** — a full rotation (quaternion). Pins the complete attitude, nose
  and roll together. Always well-defined, and the canonical form; best when you already
  have a rotation to hand — copied from another vessel, or a saved orientation.

* **target direction** — a vector for the nose to point along. **Roll is not held**: the
  autopilot drives the roll rate to zero but does not hold any particular roll angle. This
  is the "point here, don't care which way is up" knob.

* **set direction and up** — point the nose along ``direction`` and
  roll so the vessel's roof aligns with the ``up`` vector (its component perpendicular to
  the nose), plus an optional ``roll`` offset in degrees. This is the way to **hold an
  orientation through a maneuver**. The ``up`` vector need not be perpendicular to
  ``direction`` or normalized; it is only singular when ``up`` is parallel to ``direction``
  (asking the roof to point where the nose already does), which — because you choose
  ``up`` — you can keep off the flight path.

The **roll sign** follows standard aircraft bank: positive roll rolls the vessel to the
right (right wing down) — clockwise seen from behind, looking along the nose. So a
``roll`` of 30 banks 30° to the right of wings-level.

**Set direction and up** also stores ``up`` as a persistent **up reference**
(default the frame's up / zenith). The reference is what
:ref:`target roll <convenience-setters>` is measured against, and it persists across
direction changes: set it once and every later roll is measured against the same vector.
Setting the target rotation, the target direction, or the scalar pitch/heading leaves it
unchanged.

This is what makes holding an orientation through the vertical trivial. During a gravity
turn the nose sweeps from straight up to downrange — straight through the point where a
roll measured against the vertical plane is undefined. Anchoring the roll to a fixed
horizontal ``up`` (say north) keeps it defined the whole way:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/autopilot/DirectionAndUp.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

.. _convenience-setters:

The convenience ways
""""""""""""""""""""

Two more ways aim the nose by angle. They are ergonomic but heading-singular near the
vertical, so prefer the primary setters there.

* **target pitch**, **target heading**, and **target pitch and heading** —
  aim the nose by pitch and heading angle.

  .. warning::

     Heading (and hence roll) is ill-defined when the nose is near vertical (pitch → ±90°),
     so near the vertical prefer **target direction** or **set direction and up**. Setting
     pitch or heading preserves the current roll relative to the up reference, so a
     pitch/heading change no longer perturbs roll near the vertical.

* **target roll** — the roll angle about the nose, measured relative to the up reference
  (roll 0 aligns the roof with the reference; positive banks right). ``NaN`` (the default,
  unset) holds roll without fixing an angle. With the default reference this reproduces the
  familiar roll away from the vertical, and is ill-defined only when the nose points along
  the reference (near straight up or down) — set the reference off the flight path (via
  **set direction and up** or the **up reference**) to keep it defined through the vertical.

Reading the state back
""""""""""""""""""""""

* **Attitude and target** — **rotation** / **target rotation** and **direction** /
  **target direction** are always well-defined; prefer these for reading orientation back.

* **Errors** — **error** is the total pointing error, and **pitch error**, **heading
  error** and **roll error** are the per-axis errors. All are singularity-free (they come
  from one residual decomposition, exposed together as **attitude error**), so they stay
  meaningful near the vertical — including the roll error, which is measured about the
  nose. These are the robust way to see how far off the vessel is.

  .. warning::

     The scalar **pitch** / **heading** / **roll** readouts (on both the target and the
     vessel's :ref:`flight <reference-frames>` telemetry) are absolute Euler
     angles and are ill-defined near the vertical. Use **rotation** / **direction** or the
     error readouts above instead.

.. _autopilot-update-mode:

Update modes
^^^^^^^^^^^^

The control loop runs once per physics tick, and **update mode** chooses where in the tick
it runs relative to the calls a program makes in that tick:

* **after calls** (the default) runs it once the server has executed the tick's calls, so a
  target set during a tick is flown on that tick.

* **before calls** runs it before the server executes any of them, so the attitude error and
  control output read during a tick are the ones computed for that tick, one tick behind the
  target.

* **manual** runs it only when **update** is called, so a program places it among its own
  calls. **update** fails while the autopilot is disengaged, so engage it first.

This matters most for a control loop that :ref:`holds a tick <holding-a-tick>`, putting a
whole read, compute and write inside one tick. Manual mode then fixes the order: calls before
**update** set what the loop flies the tick with, and calls after it read what the loop did.

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/autopilot/ManualUpdate.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

In manual mode the vessel is flown only on the ticks the loop runs on. On any other tick the
vessel keeps the control output of the last run, and after a tenth of a second the autopilot
stops contributing control input. A program that stops calling **update** therefore leaves the
vessel coasting.

**wait** cannot be used in manual mode. It takes several ticks and blocks the program for all
of them, so the loop would never run.

Calling **update** more than once in a tick runs the loop once. The control law assumes one
run per tick, so running it twice would advance its filters and gains at twice the rate.

Tuning the AutoPilot
^^^^^^^^^^^^^^^^^^^^

The following parameters affect the behavior of the autopilot. The default values should
suffice in most cases, but they can be adjusted to fit your needs.

* The **roll start angle** (default 20°) and **roll engage angle** (default 15°) define
  the band of direction error over which roll control is blended in. Above the roll
  start angle the vessel's roll is ignored, so that all of the available control
  authority is used to point the nose. Below the roll engage angle roll is fully
  controlled. Between the two, roll is blended in linearly.

* The **maximum angular velocity** (default 1 rad/s along each axis) caps the target
  angular velocity used when slewing the vessel towards the target. It is a vector of
  three values, one for each of the pitch, roll and yaw axes. Vessels with low or
  moderate control authority rarely reach this cap; it mainly prevents very high-torque
  craft from rotating faster than desired.

* **Limit angular velocity** (default ``True``) also caps the target angular velocity at
  the rate the vessel's spare control torque holds against the aerodynamic forces. It
  applies in proportion to the control surfaces' share of each axis's torque. See
  :ref:`Aircraft and control surfaces <aircraft>`.

* The **pitch/yaw attenuation angle** and the **roll attenuation angle** (both default
  to 1 degree) set the region in which the autopilot considers the vessel to be 'close'
  to the target. The target velocity is at full above this angle and ramps linearly to
  zero at half of it — a *pointing deadband* — so the vessel coasts to a stop rather than
  the controls chasing sub-degree jitter when the vessel is pointing in the correct
  direction. The band shrinks in proportion to the control surfaces' share of the axis's
  torque, reaching zero on an axis controlled only by surfaces. Control surfaces respond
  in proportion to the command, and a wide band leaves an aircraft holding its trim off
  the target.

* **PI auto-tuning** (default ``True``) controls whether the PI controller gains are
  automatically tuned from the vessel's available torque and moment of inertia, as
  described in :ref:`Controller gain tuning <tuning-the-controllers>`. When disabled,
  the gains can be set manually.

* The **time to peak** (default is 1 second per axis) is the time, in seconds, that the
  PI controllers take to adjust the vessel's angular velocity to the target angular
  velocity. Decreasing it makes the controllers match the target velocity more
  aggressively, at the cost of a higher control bandwidth. Increasing it lowers the
  control bandwidth, making the controller gentler — useful for a very large or
  structurally flexible craft, where too high a bandwidth can excite the structure into
  a wobble (the autopilot normally damps this on its own, so raising the time to peak is
  mainly a manual fallback for unusual cases; see :ref:`Flexible craft
  <flexible-craft>`). It is a vector of three times, one for each of the pitch, roll and
  yaw axes.

* The **overshoot** (default is 0.01 in each axis) is the fraction by which the PI
  controllers are allowed to overshoot the target angular velocity. Increasing it makes
  the controllers match the target velocity more aggressively, but causes more
  overshoot. It is a vector of three values, between 0 and 1, for each of the pitch,
  roll and yaw axes.

* **Oscillation mitigations** suppress any oscillation or wobble in a structurally
  flexible vessel. By default they are fully automatic, and a rigid craft is left
  untouched. Each individual mitigation can be inspected, forced on or off, or tuned
  separately, as described in :ref:`Flexible craft <flexible-craft>`.

* The **soft-start time** (default 0.5 seconds) is the time over which the control
  output is faded in when the autopilot is engaged, so that engaging does not deliver a
  sudden kick.  Set it to zero to disable the fade-in. See :ref:`When first engaging
  <first-engaging>`.

* The **target smoothing time** (default 0 seconds) makes the autopilot slew towards a
  new target over the given time, at a constant angular rate, rather than acting on the
  change immediately. Zero (the default) means changes take effect at once. See
  :ref:`Smoothing target changes <target-smoothing>`.

.. _target-smoothing:

Smoothing target changes
^^^^^^^^^^^^^^^^^^^^^^^^^

By default, changing the target — its pitch, heading, roll, direction or rotation —
takes effect immediately, and the autopilot reorients to it as quickly as the vessel's
control authority allows. Sometimes you instead want a slow, deliberate reorientation,
moving to the new attitude gradually rather than as fast as possible. You could script
that yourself by feeding the autopilot a series of small intermediate target
changes. Such a loop risks exciting a bending mode of the craft, and consumes RPC
throughput that could be used for other tasks. The autopilot can do this smoothing for
you from a single command.

Setting the **target smoothing time** to a value greater than zero makes the autopilot
slew towards a new target instead of jumping to it. The control loop no longer tracks
the **commanded** target you set directly; it tracks an **effective** target that moves
towards the commanded one at a constant angular rate, reaching it in exactly the target
smoothing time. A single change to the target therefore produces a smooth reorientation
spread over that time, with no per-tick scripting on your part.

For example, to pitch the nose over by 10° across 20 seconds:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/autopilot/TargetSmoothing.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

Properties related to the commanded and effective targets are accessible via the API:

* The target properties (**target pitch**, **target heading**, **target roll**,
  **target direction**, **target rotation**) and the error properties (**error**, **pitch
  error**, and so on) all refer to the **commanded** target. Reading a target back therefore
  returns exactly what you set, and waiting for the autopilot blocks until the vessel reaches
  the final commanded attitude.

* A similar set of read-only properties — **current target pitch**, **current target
  heading**, **current target roll**, **current target direction**, **current target
  rotation**, and **current error**, **current pitch error**, and so on — expose the
  **effective** target and the error to it. These stay small while a smoothed change is
  being fed in, since the vessel is tracking the effective target closely.

A change to the reference frame keeps the effective target pointing the same way in space.
The vessel then turns smoothly from the attitude it held to the target set in the new frame.

When the target smoothing time is zero (the default), the effective target always equals
the commanded target and both sets of properties read the same.

.. _flexible-craft:

Flexible craft
^^^^^^^^^^^^^^

Large rockets built from many parts are not perfectly rigid: KSP joins parts with
springy joints, so a tall or heavy vehicle flexes, and the autopilot can pick up the
structural wobble and feed it back into the controls. The autopilot tries to
automatically detect this and damps it, with no tuning required, so a flexible craft
will normally settle and hold steadily with the default settings. The full mechanism is
described under :ref:`Oscillation detection and mitigation <oscillation>`.

The autopilot detects two kinds of oscillation. *Attitude oscillation* is the craft
physically wobbling — the structural bending, visible in the measured angular
velocity. This is the primary signal: detecting it is what marks a craft as flexible and
switches the damping on. *Control oscillation* is the autopilot's own control output
swinging back and forth. On a craft already marked flexible it keeps the damping engaged
through a maneuver; and on its own, a sustained control oscillation also switches on the
bandwidth reduction directly, catching a craft that limit-cycles for a non-structural
reason — typically an aggressively-tuned loop driving slow gimbal or aerodynamic actuators
(see :ref:`Limitations <autopilot-limitations>`).

As soon as the autopilot sees a craft begin to wobble, it *latches* that craft as
flexible and switches on up to four independent mitigations. A change to the craft's
parts, as when it separates a stage or docks, clears the latch and resets the detectors.
The first — a :ref:`rate filter <rate-filter>` — removes the attitude oscillation from
its rate measurements so the control loop does not chase it, and stays on whether the
craft is holding or slewing.
The other three — a :ref:`bandwidth floor <bandwidth-floor>`, a :ref:`feedforward cut
<feedforward-cut>` and an :ref:`output filter <output-filter>` — stop the loop feeding
energy back into the structure, and apply only while the craft is *holding* attitude, so
that a
commanded maneuver stays responsive. If a maneuver sets the wobble going again, the
autopilot detects the resulting control oscillation and re-applies the holding
mitigations until the craft settles.

Each mitigation is exposed separately, so you can inspect, force, disable or tune any one
of them without disturbing the others (they are *orthogonal*). The remainder of this
section covers each in turn; the mechanism behind them is described under
:ref:`Oscillation detection and mitigation <oscillation>`.

.. _rate-filter:

Rate filter
"""""""""""

The rate filter removes the structural oscillation from the *measured* angular velocity
before the control loops act on it, so the loop has no gain at the bending frequency. It
is selected per axis group by the **pitch/yaw rate filter mode** and **roll rate filter
mode** properties, each taking one of:

* ``AUTOMATIC`` (the default) — detect and latch the oscillation, estimate its frequency,
  and route it to the right filter automatically: a notch for a low-frequency mode near
  the control band, a low-pass for a high-frequency mode, or a broadband low-pass while
  the frequency is not yet known. A rigid craft is left untouched.
* ``OFF`` — no rate filtering. The other mitigations are unaffected.
* ``NOTCH`` — always apply a notch filter at the manually set frequency. Use this when you
  already know the craft has a low-frequency structural mode near the control band.
* ``LOW_PASS`` — always apply a low-pass filter derived from the manually set frequency.
  Use this when you already know the craft has a high-frequency structural mode.

When forcing a tool, set the mode frequency for that axis group with the **pitch/yaw
oscillation frequency** or **roll oscillation frequency** property (in Hz, default 1.5);
the same properties also seed the automatic estimator before it acquires. The **oscillation
notch Q** (default 2.5) sets how narrow the notch is — higher is narrower, with less
in-band lag but less tolerance to the mode frequency drifting.

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/autopilot/RateFilter.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

.. _bandwidth-floor:

Bandwidth floor
"""""""""""""""

The bandwidth floor reduces the inner control loop's bandwidth on a flexible axis while
it holds attitude, dropping the loop's crossover well below the bending frequency so it
has little authority left with which to excite the mode. This is the *primary* stabilizer
— it needs no accurate frequency estimate — so a flexible craft is held more gently than a
rigid one. It is controlled by the **oscillation bandwidth floor mode** property, taking
``AUTOMATIC`` (the default; engage on a latched axis while holding), ``OFF`` (never reduce
the bandwidth) or ``FORCED`` (keep it fully reduced at all times). The **oscillation
bandwidth floor** property (in rad/s, default 1) sets the bandwidth an axis is reduced
towards: lower suppresses oscillation more strongly, higher keeps more control authority
at the cost of allowing more wobble.

.. _feedforward-cut:

Feedforward cut
"""""""""""""""

The feedforward cut removes the :ref:`acceleration feedforward <acceleration-feedforward>`
on a flexible axis while it holds attitude. Being an open-loop plant inversion whose gain
rises with frequency, the feedforward is the path most able to re-excite the mode once the
bandwidth has been floored. It is controlled by the **oscillation feedforward mode**
property, taking ``AUTOMATIC`` (the default; follow the hold gate on a latched axis),
``OFF`` (never cut the feedforward) or ``FORCED`` (always cut it fully).

.. _output-filter:

Output filter
"""""""""""""

The output filter is a light low-pass on the delivered actuator command — a
frequency-independent backstop that caps any residual control chatter left by the other
mitigations.

The other three mitigations are each *targeted*: the rate filter depends on a good
frequency estimate, and the bandwidth floor and feedforward cut each close off one
particular path by which the wobble reaches the actuators. Between them they can still
leave a little high-frequency buzz on the command. The output filter is a catch-all for
that remainder — applied directly to the command the game actuates, it needs neither a
frequency estimate nor any particular gain, so it removes residual chatter whatever its
source. Because a flexible craft is already held at a reduced bandwidth, the small phase
lag it adds costs almost nothing.

It is controlled by the **oscillation output filter mode** property, taking
``AUTOMATIC`` (the default; engage on a latched axis, and lightly while the detector is
firing on an unlatched one), ``OFF`` (never smooth) or ``FORCED`` (smooth fully at all
times).

Holding versus slewing
""""""""""""""""""""""

The bandwidth floor, feedforward cut and output filter engage only while a latched axis is
*holding* attitude, and are released while it is *slewing*, so that a commanded maneuver
runs at full responsiveness. The autopilot decides holding versus slewing from the
pointing error, keyed per axis group: pitch/yaw on the pointing error, and roll on the
larger of the pointing error and the roll error (so a pure roll maneuver releases the roll
axis). This is the *hold gate*.

The gate has a blind spot: a maneuver on a very flexible craft can excite a limit cycle
that parks the pointing error just large enough to keep the gate released, so the craft
never settles. To close it, the autopilot watches its own control output for a sustained
oscillation and, on a latched axis, re-engages the holding mitigations regardless of the
pointing error until the oscillation dies away. This recovery runs at the floored
bandwidth and can take a few seconds.

Setting a mitigation's mode to ``FORCED`` engages it at all times regardless of the hold
gate — use this when you know in advance that a maneuver will excite the craft and want
the holding mitigations held on throughout.

Monitoring
""""""""""

Several read-only properties expose the detector and estimator state, and run in every
mode (so they remain observable even when a mitigation is forced or off):

* **oscillation level** — a value between 0 and 1 per axis measuring how strongly
  structural oscillation is currently detected.
* **pitch/yaw oscillation latched** and **roll oscillation latched** — whether the axis
  group has been confirmed *structurally* flexible from the measured rate (the attitude
  oscillation), which is what switches the damping on.
* **pitch/yaw oscillation detected frequency** and **roll oscillation detected
  frequency** — the estimated mode frequency in Hz, or not-a-number until the estimator
  has acquired it.
* **pitch/yaw control oscillation** and **roll control oscillation** — the amplitude of
  oscillation in the control output about its slowly-varying trim; near zero for a settled
  hold, approaching 1 for a sustained limit cycle.
* **pitch/yaw control oscillation latched** and **roll control oscillation latched** —
  whether the axis group has been latched from a sustained *control* oscillation with no
  structural signature: a rigid-body limit cycle, typically an aggressively-tuned loop
  driving slow gimbal or aerodynamic actuators (see :ref:`Limitations
  <autopilot-limitations>`). This latch engages the bandwidth floor and output filter but
  not the rate filter or feedforward cut, and is distinct from the structural
  *oscillation latched* flag above.

.. _first-engaging:

When first engaging
"""""""""""""""""""

When the autopilot is engaged it may be pointing far from its target, and its gains
may not yet reflect the vessel's current torque. Driving the full correction on the
very first tick would deliver a sudden kick to the controls, which on a flexible
vehicle can excite a structural oscillation.

To avoid this, the control output is faded in smoothly from zero over the **soft-start
time** (default 0.5 seconds), using a ramp with zero slope at the start so the onset is
gentlest exactly when the loop is furthest from steady state. The integral terms are
held at zero throughout the fade, so they only begin to accumulate once the ramp is
complete — and the controls are therefore not kicked when it finishes. Setting the
soft-start time to zero disables the fade-in.

.. _aircraft:

Aircraft and control surfaces
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

Control surfaces differ from reaction wheels, RCS and engine gimbals in two ways. Their
torque depends on the airflow, and they deflect at a fixed rate. The autopilot models both,
so an aircraft holds and steps its attitude with the default settings. A rocket with fins
gets the same handling, in proportion to the fins' share of its torque.

The autopilot reads each control surface's torque, deflection range and actuator speed
every physics tick, and uses them in four ways:

* **Angular velocity limit.** The target angular velocity is capped at the rate the
  vessel's spare control torque holds against the aerodynamic forces. Rotating faster
  saturates the surfaces, and on an aircraft with little authority that drives an
  oscillation.
* **Actuator lag.** The autopilot allows for the time the surfaces take to reverse when it
  predicts where the vessel will stop. The integral term holds while the surfaces lag the
  command, so it does not wind up during a swing.
* **Bandwidth back-off.** An axis whose surfaces sit at their rate limit most of the time is
  in a limit cycle through that limit. The autopilot lowers the axis's bandwidth until the
  cycle stops, then restores it slowly.
* **Roll gain.** The game deflects each surface for roll in proportion to its distance from
  the center of mass, so an outboard aileron reaches full deflection at part of full roll
  input. The autopilot inverts this, so its roll command is linear in roll torque.

The angular velocity limit is controlled by the **limit angular velocity** property. To
limit the angular velocity by the **maximum angular velocity** alone:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/autopilot/LimitAngularVelocity.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

The :ref:`info window <info-window>` shows each of these per axis, in its AERODYNAMICS
section. The mechanism is described under :ref:`Control surfaces <control-surfaces>`.

.. note::
   The angular velocity limit is not applied when the Ferram Aerospace Research mod is
   installed.

.. _engine-gimbals:

Engine gimbals
^^^^^^^^^^^^^^

Some engines move their gimbal toward the commanded angle at a response speed, set by
``gimbalResponseSpeed`` in the part's configuration. The KS-25 "Vector" responds in about
0.115 seconds, for example. The autopilot reads each gimbal's response speed and allows for
it when it tunes the gains. On an axis steered mostly by slow gimbals, it lowers the
inner loop's bandwidth below the one the time to peak sets, so the vessel holds its
attitude without a limit cycle.

The :ref:`info window <info-window>` shows the lag per axis, in the LAG row of its PID GAIN
section. The mechanism is described under :ref:`Gimbal lag <gimbal-lag-tuning>`.

.. _corner-cases:

Corner cases
^^^^^^^^^^^^

When sitting on the launchpad
"""""""""""""""""""""""""""""

While the vessel is held on the launch clamps it cannot rotate, and with its engines
unlit its available torque is near zero. The autopilot therefore does not try to control
it at all: it holds the pitch, yaw and roll controls at zero and keeps its internal state
in the freshly-engaged condition, until the clamps release.

This avoids two problems. First, because the vessel cannot move, the integral terms in the
controllers would otherwise wind up to a large value — even when the vessel is pointing
correctly, since small floating-point variations in the computed error still accumulate.
Second, the gain auto-tuning scales the gains by the moment of inertia divided by the
available torque, so against the near-zero pad torque it would compute enormous gains and
saturate the controls against sensor jitter — a full-deflection command that would then be
delivered as a violent kick the instant the clamps release and the gains collapse onto the
now-large engine torque.

The :ref:`engagement soft-start <first-engaging>` begins the moment the clamps release:
holding on the pad is equivalent to engaging the autopilot the instant the clamps drop.

When the available torque is zero
"""""""""""""""""""""""""""""""""

An axis can lose all of its control authority — for example if the reaction wheels run out
of electric charge — leaving it with no available torque to control attitude.

Two things are then done on any axis whose available torque is zero. First, its controller
output is forced to zero and its integral term is cleared. With no torque to act on, the
controller cannot reduce the error, so its integral would otherwise wind up to a large value
and deliver a kick the moment authority returned. Second, gain auto-tuning is skipped for that
axis: the auto-tuned gains scale as the moment of inertia divided by the available torque, so
they grow without bound as the torque falls towards zero — and would divide by zero at zero.
The gains are left at their last values until torque is available again.

When the controlling client disconnects
""""""""""""""""""""""""""""""""""""""""

The autopilot is engaged by a client over the network. If that client disconnects
while the autopilot is still engaged, the autopilot disengages, so that a dropped
connection does not leave the vessel locked under control with no way to release it.
Its configuration and target are left unchanged, so re-engaging resumes from where it
left off.

.. _autopilot-limitations:

Limitations
^^^^^^^^^^^

The autopilot models each axis as having a single maximum torque, which it reads afresh
every physics tick. That figure already reflects the current state of the vessel — the
engine gimbals at the current throttle, RCS at its current thrust limiter, control
surfaces at the current dynamic pressure — so the model follows these as they change
rather than assuming a fixed value. What it does not capture is finer structure within
that figure. It is a single number per axis, taken in one direction only, so it is exact
for reaction wheels but only approximate for a vessel whose authority is asymmetric
(different in the two directions of an axis). Because the torque is read reactively
rather than predicted, the auto-tuner adapts to a change in authority only as fast as
the inner loop can respond.

The same single-figure model can also affect *stability*, not just accuracy. A torque
source can respond with a lag the autopilot does not model, such as a control surface's
aerodynamic force building or a mod's gimbal slewing. The auto-tuner can then tune the
loop more aggressively than the delayed response can support, and the controller
limit-cycles: the nose orbits the target and the controls swing hard, even though the
craft is perfectly rigid. This is
distinct from structural flexibility — there is no bending, and the oscillation is genuine
rigid-body motion rather than a bending mode showing up in the measured angular velocity,
so the flexibility detector does not see it. Instead, the autopilot treats a sustained
*control* oscillation (its own output swinging) as the trigger and applies the same
:ref:`bandwidth floor <bandwidth-floor>` it uses for a flexible craft — but keeping the
feedforward, which the slower loop needs to hold attitude — which lets it hold cleanly. As
with a flexible craft, the reduced bandwidth makes it track a large, continuous slew less
precisely. The autopilot models the actuator speed of control surfaces and the response
speed of stock engine gimbals, as described under :ref:`Aircraft and control surfaces
<aircraft>` and :ref:`Engine gimbals <engine-gimbals>`.

While the autopilot detects and damps structural flexibility automatically, it leans
most heavily on **reducing the affected craft's control bandwidth** while it holds
attitude, rather than on the notch filter it also applies. In principle a notch placed
exactly at the bending frequency would damp the mode without reducing the bandwidth at
all, but the autopilot's online estimate of that frequency is not reliable enough on the
craft tested to make the notch carry the damping on its own, so the bandwidth reduction
does the heavy lifting. As a result a flexible craft is held more gently than a rigid
one. The bandwidth reduction is applied only while holding attitude — released during a
commanded slew so the craft stays responsive, and re-applied once it has settled — so
while holding, the craft rejects a *small* disturbance (a light nudge, or a gust) more
slowly than a rigid craft would, because it is deliberately running at a reduced
bandwidth. For the same reason, recovering from a maneuver that has excited the bending
mode runs at the reduced bandwidth and can take several seconds.

In atmosphere, the autopilot models the control surfaces' authority and speed, and the
rate the aerodynamics let the vessel turn at. Other aerodynamic torques, such as trim and
the moment at an angle of attack, appear to it as disturbances. The inner loop rejects
these only once an error has built up. In a thick atmosphere, during ascent through
maximum dynamic pressure or re-entry at a high angle of attack, the aerodynamic torque can
be large, fast-changing, and above the vessel's control authority. A low-authority craft
can then lag the target by many degrees, or fail to hold attitude at all.

The autopilot also does **not** manage angle of attack. Keeping the vessel within safe
structural and thermal limits in atmosphere is the responsibility of your script. It turns
the nose by the shortest rotation, so a heading change on an aircraft uses the rudder
instead of a banked turn. For a large heading change, bank the aircraft from your script.

.. _info-window:

The info window
^^^^^^^^^^^^^^^

For debugging, the autopilot can display an in-game window showing its live internal
state. It is enabled per vessel, and hidden again when the game restarts:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.py
         :language: python
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C#

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.cs
         :language: csharp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C++

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.cpp
         :language: cpp
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: C

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.c
         :language: c
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Java

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.java
         :language: java
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Lua

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.lua
         :language: lua
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.js
         :language: javascript
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Go

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.go
         :language: go
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

   .. group-tab:: Rust

      .. literalinclude:: /scripts/user-guide/autopilot/InfoUi.rs
         :language: rust
         :start-after: [docs]
         :end-before: [/docs]
         :dedent:

The window is laid out like a control panel of annunciator lamps and digital registers.
Lamps are dim when nominal and light amber to flag something worth attention; the
**ENGAGED** lamp reads green (amber **HELD** while the craft is held on the launch
clamps). Hovering the mouse over a row shows a tooltip with a short description of it,
and clicking a section title collapses or expands that section. From top to bottom it
shows:

* **TARGET** — the attitude being tracked, in pitch, heading and roll (``CURRENT``, the
  target the loop is currently tracking, and ``COMMAND``, the commanded target, shown only
  while a change is being :ref:`smoothed <target-smoothing>` in).
* **ATTITUDE ERROR** — the total and per-axis pointing error to that target.
* **PID GAIN** — the autotuned inner-loop gains (:math:`K_P` and :math:`K_I`) per axis,
  and the :ref:`engine gimbal lag <engine-gimbals>` the tuning allows for.
* **OSCILLATION** — the flexible-craft handling, mirroring the :ref:`detector, gates and
  mitigations <oscillation>` structure: the detector readouts (structural level,
  control-output envelope and estimated mode frequency), the gate weights (hold factor,
  latch, ramp, back-off and the net gate), and a lamp per mitigation showing its mode and
  how strongly it is engaged.
* **AERODYNAMICS** — the control surface handling: the share of the torque from control
  surfaces, the angular velocity limit (amber while it holds the target rate), the time for
  the surfaces to reverse, how often their speed holds back the command, and the bandwidth
  cut that follows.

It is purely a diagnostic aid, most useful on a flexible craft where it shows the
oscillation detector, gates and mitigations working in real time.

.. _how-it-works:

How it works
------------

This part explains the control law in detail: how the autopilot turns an attitude error
into control inputs, and how it tunes itself. It is not needed in order to use the
autopilot, but is useful if you want a deeper understanding of how it works, or want to
extend it.

The control cascade
^^^^^^^^^^^^^^^^^^^

Each physics tick, at the point chosen by the update mode described above, the autopilot
does the following:

#. It compares the current rotation with the target rotation to compute the
   :ref:`target angular velocity <target-angular-velocity>` needed to rotate
   the vessel towards the target.

#. It passes the target angular velocity to three PI controllers (one per axis),
   which compare it against the vessel's measured angular velocity. Two feedforward
   terms are added to each controller's output: an :ref:`acceleration feedforward
   <acceleration-feedforward>` — the time derivative of the target angular velocity,
   normalized by the maximum angular acceleration :math:`\alpha = \tau_{max} / I` — and
   a :ref:`gyroscopic feedforward <gyroscopic-feedforward>` that cancels the rigid-body
   cross-coupling between the axes. The sum is clamped to :math:`[-1, 1]` to give the
   pitch, yaw and roll control inputs for the vessel.

Together these two steps form a *cascade*: an outer loop converts the attitude error
into a target angular velocity, and an inner loop of three PI controllers drives the
vessel's measured angular velocity onto that target. The outer loop is the velocity
profile described in :ref:`Computing the target angular velocity
<target-angular-velocity>`; the inner loop is the set of PI controllers described in
:ref:`Controller gain tuning <tuning-the-controllers>`.

Pitch and yaw are not controlled independently of each other. They are computed
together, in a frame from which the vessel's current roll has been removed (the
:ref:`roll-invariant frame <roll-invariant-frame>`), so that the nose follows the
shortest, great-circle path to the target direction and so that rolling the vessel does
not disturb that path. Roll is controlled separately, and is only blended in once the
vessel is already pointing close to the target.

.. _roll-invariant-frame:

The roll-invariant frame
^^^^^^^^^^^^^^^^^^^^^^^^^

Pitch and yaw are computed in a *roll-invariant frame*: the vessel body frame with the
vessel's current roll removed. It shares the vessel's nose direction, but its pitch and
yaw axes are held fixed relative to the autopilot reference frame for the current
pointing direction, rather than turning with the vessel as it rolls.

The reason for this is decoupling. If the pitch and yaw controllers ran directly in the
body frame, then as the vessel rolled its body pitch and yaw axes would rotate around
the nose. A roll correction would then change which axis a given direction error
projects onto, disturbing the path the nose takes towards the target. Removing the roll
means that roll corrections and pitch/yaw corrections do not interfere with one another.

The roll angle :math:`\varphi` is recovered each tick from the vessel's body x-axis
expressed in the roll-invariant frame. Pitch/yaw quantities are rotated from the body
frame into the roll-invariant frame by a rotation of :math:`\varphi` about the nose:

.. math::
   \begin{pmatrix} p \\ y \end{pmatrix}_{\!ri} =
   \begin{pmatrix} \cos\varphi & \sin\varphi \\ -\sin\varphi & \cos\varphi \end{pmatrix}
   \begin{pmatrix} p \\ y \end{pmatrix}_{\!body}

The pitch and yaw controllers run in this frame, and their outputs are rotated back into
the body frame (by :math:`-\varphi`) to become the actual pitch and yaw control inputs.
Roll is measured about the nose itself, which the rotation leaves unchanged, so the roll
controller needs no transformation.

Continuity through the antipode
"""""""""""""""""""""""""""""""

To measure :math:`\varphi` the autopilot first needs the roll-invariant frame itself. That
frame is the autopilot reference frame turned by a *pointing-only rotation*: the shortest
rotation taking a fixed reference axis :math:`\hat{\boldsymbol{u}}` of the reference frame
onto the current nose direction :math:`\hat{\boldsymbol{c}}`. Applied to the reference
frame it produces a frame that shares the nose but adds no twist about it.

Computed directly, that shortest rotation is singular when the nose reaches the *antipode*
of the reference axis — pointing exactly opposite :math:`\hat{\boldsymbol{u}}`. (For the
surface reference frame, whose reference axis points north, that is due south along the
horizon.) There it is a half-turn whose axis is undefined, and — the same hyper-sensitivity
to transverse motion that makes a 180° flip's plane ill-defined (:ref:`Flipping to the
antipode <antipodal-flip>`) — a tiny jitter in the nose direction swings the whole frame
through nearly 180°. That is not cosmetic: the frame carries stateful quantities — the
integral terms and the :ref:`acceleration feedforward <acceleration-feedforward>` are
expressed in it — so reinterpreting it by half a turn in a single tick delivers a
full-deflection kick to the controls.

The frame is therefore not rebuilt from scratch each tick. Writing
:math:`\rho(\boldsymbol{a}, \boldsymbol{b})` for the shortest rotation taking
:math:`\boldsymbol{a}` onto :math:`\boldsymbol{b}`, the pointing rotation is seeded once,
at engagement, as :math:`\rho(\hat{\boldsymbol{u}}, \hat{\boldsymbol{c}})`, and thereafter
carried forward by composing it with the small rotation between the previous and current
nose directions:

.. math::
   R_{point}(t) = \rho\big(\hat{\boldsymbol{c}}_{t-1},\ \hat{\boldsymbol{c}}_{t}\big)\;
                  R_{point}(t-1)

The nose cannot reverse within a single physics tick, so this incremental rotation is
always through a tiny, well-conditioned angle and never approaches its own singularity. The
frame slides smoothly across the reference antipode instead of flipping across it.

Separating the direction and roll errors
"""""""""""""""""""""""""""""""""""""""""

The attitude error has two parts — a *direction* error (where the nose points) and a
*roll* error (the rotation about the nose) — and the autopilot computes them separately
rather than from a single combined error rotation.

The direction error is the shortest rotation that brings the nose from its current
direction onto the target direction. The axis of this rotation is perpendicular to the
nose, so it represents pure pitch and yaw with no roll component. This is what the
pitch/yaw velocity profile acts on.

The roll error is whatever rotation remains once the direction has been aligned. Its
axis is *not* generally aligned with the nose while the direction error is large, so
folding it into the direction error would contaminate the pitch and yaw errors and curve
the nose's path. Instead the residual rotation is projected onto the nose axis,
extracting only the part that is a genuine roll, and that component is scaled by the roll
blend weight (see :ref:`Roll <roll-control>` below) before being used.

.. _target-angular-velocity:

Computing the target angular velocity
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

The target angular velocity is the angular velocity that will rotate the vessel
towards the target direction. The core of the calculation is a one-dimensional
function that, given the angular error :math:`\theta` about an axis, returns the
target angular speed :math:`\omega` for that axis:

.. math::
   \omega &= -\frac{\theta}{\lvert\theta\rvert}
             \min \big(
                 \omega_{max},
                 \sqrt{2 \alpha \lvert\theta\rvert},
                 \kappa\,\text{bw}\,\lvert\theta\rvert
             \big) \cdot D(\theta) \\
   \text{where} & \\
   \alpha &= \frac{\tau_{max}}{I} \\
   D(\theta) &= \operatorname{clamp}\!\left(
       \frac{\lvert\theta\rvert - \theta_a/2}{\theta_a/2},\ 0,\ 1\right)

The reasoning and derivation for this is as follows.

Decelerating to the target
""""""""""""""""""""""""""

The vessel needs to rotate towards :math:`\theta = 0`. The target speed
:math:`\omega` must therefore be positive when :math:`\theta` is negative, and
negative when :math:`\theta` is positive. This is the role of the term
:math:`-\frac{\theta}{\lvert\theta\rvert}`, which is :math:`+1` when
:math:`\theta < 0` and :math:`-1` when :math:`\theta > 0`.

The autopilot plans to decelerate the vessel to rest exactly as it reaches the
target, using the maximum angular acceleration the vessel can produce. This is a
*bang-bang* deceleration profile. The maximum angular acceleration is:

.. math::
   \alpha = \frac{\tau_{max}}{I}

where :math:`\tau_{max}` is the maximum torque the vessel can generate and
:math:`I` is its moment of inertia.

Under a constant deceleration :math:`\alpha`, a vessel rotating at speed
:math:`\omega` comes to rest after rotating through an angle:

.. math::
   \theta = \frac{\omega^2}{2\alpha}

Rearranging gives the largest speed from which the vessel can still stop within
the remaining error :math:`\theta`:

.. math::
   \omega = \sqrt{2 \alpha \theta}

This is used as the target speed. It is the minimum-time profile: the vessel
accelerates up to this speed and then decelerates at full torque, coming to rest
on the target.

The target speed is capped at the maximum angular velocity :math:`\omega_{max}`. With the
**limit angular velocity** property set, :math:`\omega_{max}` is also capped by the
:ref:`aerodynamic rate limit <aerodynamic-rate-limit>`.

Speed cone
""""""""""

The square-root profile has infinite gradient at the origin, so near the target
it can command speeds that fall towards zero faster than the inner rate loop
(bandwidth :math:`\text{bw}`, described :ref:`below <tuning-the-controllers>`)
can follow. On a vessel with very high control authority this produces a
sustained oscillation just outside the pointing deadband: the profile commands a
large speed at a degree or so of error, the vessel cannot shed that speed inside
the band, coasts through the target, and is symmetrically re-accelerated on the
far side. The target speed is therefore also capped by a linear *speed cone*
:math:`\kappa\,\text{bw}\,\lvert\theta\rvert` (:math:`\kappa = 1/2`, with
:math:`\text{bw}` the rate loop's closed-loop bandwidth — see
:ref:`Tuning the controllers <tuning-the-controllers>`) — the steepest
straight-line decay the inner loop can actually track down to zero.
Far from the target the cone is above the other terms and has no effect; its
reach scales with the vessel's authority, covering the whole final approach on a
very agile vessel and only the last few degrees on a sluggish one.

Pointing deadband
"""""""""""""""""

To prevent the vessel from oscillating when it is pointing at the target, the
target speed must fall to zero as the error vanishes, rather than following the
square root all the way to the origin — where its infinite gradient would chase
sub-degree jitter into the actuators. The square-root profile is therefore
multiplied by a linear *pointing deadband* :math:`D(\theta)`:

.. math::
   D(\theta) = \operatorname{clamp}\!\left(
       \frac{\lvert\theta\rvert - \theta_a/2}{\theta_a/2},\ 0,\ 1\right)

where :math:`\theta_a` is the attenuation angle. The deadband is 1 at and above
:math:`\theta_a`, ramps linearly to 0 at :math:`\theta_a/2`, and is 0 below that.
The autopilot therefore uses the full bang-bang profile until the vessel is close
to the target direction, then eases the target speed cleanly to zero and lets the
vessel coast to a stop inside the band. The deadband is keyed on the pure pointing
error :math:`\theta`, not the stopping-point prediction :ref:`below
<stopping-distance-feedforward>`, so measured-rate jitter is not fed through its
ramp.

.. _stopping-distance-feedforward:

Stopping-distance feedforward
"""""""""""""""""""""""""""""

The profile above gives the speed to aim for assuming the vessel starts from
rest. In practice the vessel is usually already rotating — towards or away from
the target. Feeding the raw error :math:`\theta` into the profile would then
cause overshoot (when already rotating towards the target) or sluggishness (when
rotating away). To correct for this, the autopilot predicts how far the vessel
will rotate before it can stop, and evaluates the profile at that predicted
stopping point :math:`\theta_{ff}` instead of the current error :math:`\theta`:

.. math::
   \theta_{ff} = \theta + \Delta\theta

Two estimates of the stopping distance are computed, and the one with the larger
magnitude is used:

.. math::
   \Delta\theta = \max\nolimits_{\lvert\cdot\rvert}\big(
       \Delta\theta_{quad},\ \Delta\theta_{lin} \big)

The quadratic term is the stopping distance under full-torque (bang-bang)
deceleration, obtained from the same kinematic relation as above (signed to keep
the direction of the current angular velocity :math:`\omega`):

.. math::
   \Delta\theta_{quad} = \frac{\omega\lvert\omega\rvert}{2\alpha}

The linear term accounts for the finite bandwidth of the closed loop: a PI
controller that is not saturated decelerates more gently than full torque, so its
true stopping distance is larger. It is approximated by:

.. math::
   \Delta\theta_{lin} = \frac{\omega}{\text{bw}}, \quad
   \text{bw} = K_P \frac{\tau_{max}}{I}

where :math:`\text{bw}` is the closed-loop bandwidth (see :ref:`Controller gain tuning
<tuning-the-controllers>` for :math:`K_P`). It is :math:`2\zeta\omega_0`, less on an axis
with :ref:`gimbal lag <gimbal-lag-tuning>`. The
*unfloored* proportional gain is used here: on a flexible craft the :ref:`bandwidth floor
<oscillation>` deliberately lowers :math:`K_P` while holding, but the stopping-distance
term uses the gain *before* that reduction, so flooring the bandwidth does not inflate the
predicted :math:`1/\text{bw}` stopping distance. This term improves the approach on small,
rigid craft; on large flexible rockets the autopilot suppresses the bending mode
automatically — see :ref:`Oscillation detection and mitigation <oscillation>`.

Pitch and yaw together
""""""""""""""""""""""

If pitch and yaw were each driven by the one-dimensional profile above
independently, each axis would target a speed proportional to
:math:`\sqrt{\lvert\theta\rvert}` in that axis. The direction of the combined
rotation would then differ from the direction of the error, and the nose would
trace a curved path to the target.

To avoid this, pitch and yaw are treated as a single two-dimensional problem in
the roll-invariant frame. Rather than building a setpoint along the current error
direction, the autopilot predicts the **stopping point as a vector** — where the nose
would coast to if the current angular velocity :math:`\boldsymbol{\omega}` were braked
at full authority — and aims the velocity profile straight at it:

.. math::
   \boldsymbol{e}_{stop} &= \boldsymbol{\theta} + c\,\boldsymbol{\omega} \\
   \hat{s} &= \frac{\boldsymbol{e}_{stop}}{\lvert\boldsymbol{e}_{stop}\rvert} \\
   (\omega_{pitch},\,\omega_{yaw}) &= -\hat{s}\;
       \min\big(\omega_{max},\ \sqrt{2\alpha\lvert\boldsymbol{e}_{stop}\rvert},\
       \kappa\,\text{bw}\,\lvert\boldsymbol{e}_{stop}\rvert\big)\,
       D(\lvert\boldsymbol{\theta}\rvert)

where :math:`\boldsymbol{\theta} = (\theta_{pitch}, \theta_{yaw})` is the direction
error and :math:`c\,\boldsymbol{\omega}` is the predicted coasting displacement. The
coefficient :math:`c` is the same stopping distance as in the one-dimensional case —
the larger in magnitude of the quadratic (bang-bang) and linear (PI-lag) terms, which
are both collinear with :math:`\boldsymbol{\omega}` and so collapse to a single scalar.
The acceleration :math:`\alpha`, the cap :math:`\omega_{max}` and the speed-cone
bandwidth :math:`\text{bw}` are projected along :math:`\hat{\boldsymbol{\omega}}` for
the prediction and along :math:`\hat{s}` for the speed profile. This makes the nose
follow the shortest, great-circle path to the target. For a moving target,
:math:`\boldsymbol{\omega}` is the angular velocity relative to the :ref:`target rate
<moving-targets>` the autopilot follows.

Tangential damping
""""""""""""""""""

Aiming at the predicted stopping point gives tangential damping for free, with no
separate term. When the vessel has an angular velocity component *perpendicular* to the
error direction — for example after a keyboard nudge — the coasting displacement
:math:`c\,\boldsymbol{\omega}` tilts :math:`\boldsymbol{e}_{stop}` off-axis, rotating
:math:`\hat{s}` so that the command :math:`-\hat{s}\,(\dots)` acquires a component
opposing the sideways drift. The autopilot therefore leads the turn to place the
predicted stopping point on the target, rather than letting the nose enter a
self-sustaining circular orbit around the target direction and correcting it after the
fact.

When the angular velocity is purely along the error direction
(:math:`\boldsymbol{\omega}_{\perp} = 0`) the law reduces exactly to the
one-dimensional profile applied along that direction, so great-circle slews and ordinary
settling are unchanged; the off-axis behavior appears only in the nudge/orbit regime.
The singularity guard is on :math:`\lvert\boldsymbol{e}_{stop}\rvert` rather than
:math:`\theta`: only when both the error and the predicted drift vanish is there nothing
to command.

.. _moving-targets:

Moving targets
""""""""""""""

A target that moves, such as the pitch of a gravity turn or the direction of a maneuver node
during its burn, has its own rotation rate. The autopilot estimates it as the angular
velocity minus the rate of change of the error, low-pass filtered with a 0.5 second time
constant. A tick's estimate over 0.2 rad/s comes from a step in the target, and the filter
takes it as zero.

The estimated rate is added to the pitch and yaw target angular velocity, outside the profile
and its deadband. The profile then acts on the angular velocity relative to the target, so
at zero error the vessel turns with the target.

Without this the vessel would follow the target only by trailing it, holding an error at the
deadband's edge where the profile is steepest, and could oscillate as it follows.

The estimate is only good while the vessel tracks the target. In a large slew the error's
axis turns, and at the antipode it jumps, both of which read as target motion. So the target
rate is followed in full up to 5° of pointing error, and fades out by 10°.

A slow target rate is lost in the estimate's noise, and following it adds error. So the
rate fades in from 0.001 rad/s, and is followed in full from 0.003 rad/s. A gravity turn or
a burn in low orbit turns faster than that, and an aircraft holding a pitch turns slower.

.. _antipodal-flip:

Flipping to the antipode
""""""""""""""""""""""""

Everything above acts on the direction error :math:`\boldsymbol{\theta}`, whose axis is
the rotation that carries the nose onto the target — equivalently, the normal of the
great-circle plane the nose should sweep along. Writing the current nose direction as
:math:`\boldsymbol{c}`, the target direction as :math:`\boldsymbol{t}`, and the angle
between them as :math:`\theta`, that plane normal is

.. math::
   \hat{\boldsymbol{n}} = \frac{\boldsymbol{c} \times \boldsymbol{t}}
                               {\lvert \boldsymbol{c} \times \boldsymbol{t} \rvert},
   \qquad
   \lvert \boldsymbol{c} \times \boldsymbol{t} \rvert = \sin\theta

This is well behaved for an ordinary slew, but it degenerates for a **180° flip** —
commanding the nose to the point exactly opposite where it currently points.
There :math:`\boldsymbol{c}` and :math:`\boldsymbol{t}` are antipodal,
:math:`\sin\theta \to 0`, and *every* plane through the antipodal pair is an equally
valid geodesic, so :math:`\hat{\boldsymbol{n}}` is undefined.

The difficulty is not confined to exactly 180°. Suppose the nose has drifted a small
angle :math:`\delta` out of the intended plane. The cross product then gains an
out-of-plane component, and because it is divided by :math:`\sin\theta`, the resulting
tilt of :math:`\hat{\boldsymbol{n}}` away from the intended plane is

.. math::
   \Delta\hat{\boldsymbol{n}} \sim \frac{\delta}{\sin\theta}

which diverges as :math:`\theta \to 180°`. Near the antipode the geodesic axis is
therefore *hyper-sensitive*: a tiny out-of-plane offset swings the commanded rotation
plane by a large angle.

This interacts badly with the fact that a large flip is slow to leave the antipode. The
rate loop can only build angular velocity at the available acceleration :math:`\alpha`,
so the vessel unavoidably crawls through the near-antipodal region while it accelerates.
During that crawl, if the profile tracks the live :math:`\hat{\boldsymbol{n}}`, each
small out-of-plane disturbance swings the hyper-sensitive axis, the commanded plane
rotates under the nose, and the disturbance is fed back and amplified — the nose bows out
of the intended plane, pitching away from the great circle. The slower the crawl the more
it accumulates, so a flip started from rest bows the worst, while a 90° slew — which never
comes near the antipode — is entirely unaffected.

To avoid this, within a band of the antipode the autopilot stops tracking the live
geodesic axis and instead **latches a fixed flip plane**, commanding the rotation about
it. The normal is captured once, on entering the band, from the vessel's perpendicular
angular velocity :math:`\boldsymbol{\omega}_{\perp}` if it is already committed to a
rotation, or from the (arbitrary but consistent) geodesic axis for a flip started from
rest:

.. math::
   \hat{\boldsymbol{n}}_{latched} = \begin{cases}
       \hat{\boldsymbol{\omega}}_{\perp}
           & \lvert \boldsymbol{\omega}_{\perp} \rvert \ge \omega_{lead} \\
       \hat{\boldsymbol{n}} & \text{otherwise}
   \end{cases}

Because the latched plane is a great circle through the nose and its antipode — which
*is* the target — rotating within it still carries the nose all the way to the target;
the flip simply commits to one plane instead of chasing a singular one. The latched
normal is held in full within the hold angle :math:`\theta_{hold}` of the antipode
(spanning the crawl), then blended smoothly back to the live geodesic axis by the blend
angle :math:`\theta_{blend}`, using a weight :math:`w` on the latched plane:

.. math::
   w = \begin{cases}
       1 & 180° - \theta \le \theta_{hold} \\
       \text{smoothstep}\!\left(
           \dfrac{\theta_{blend} - (180° - \theta)}{\theta_{blend} - \theta_{hold}}
       \right) & \theta_{hold} < 180° - \theta < \theta_{blend} \\
       0 & 180° - \theta \ge \theta_{blend}
   \end{cases}

The commanded axis is rebuilt from the latched-plane and geodesic tangents blended by
:math:`w`. Outside the band (:math:`w = 0`) the live geodesic axis is recovered exactly,
so ordinary slews are untouched — and there :math:`\sin\theta` is no longer small, so
:math:`\hat{\boldsymbol{n}}` is well conditioned and correctly steers to a target that is
no longer antipodal. The mitigation changes only the *plane* the flip is commanded in, not
the speed profile, so the flip still runs at the full :math:`\omega_{max}`; no control
authority is given up.

The thresholds are the hold angle :math:`\theta_{hold} = 35°` and blend angle
:math:`\theta_{blend} = 50°` (both measured from the antipode), and the perpendicular-rate
threshold :math:`\omega_{lead} = 0.004` rad/s, above which the plane is latched from the
vessel's own rotation rather than from the geodesic axis.

One caveat follows from holding the plane only *partially* across the blend band. A slew
that starts within the band while rotating **towards** the target simply moves away from
the antipode and holds plane cleanly. But if the vessel enters the band rotating *away*
from the target — for example when a near-full reversal is commanded while it is already
slewing the other way — it must decelerate and pass back through the near-antipodal region,
where the partial latch does not fully suppress the out-of-plane growth. The nose can then
wobble a few degrees out of plane before settling. This is bounded and self-correcting,
unlike the unmitigated case, and it only arises from the unusual combination of a
near-180° reversal commanded in the middle of a slew.

.. _roll-control:

Roll
""""

Roll is controlled separately, using the one-dimensional profile directly on the roll
axis. It is only worth controlling once the vessel is pointing close to the target;
holding a roll angle while the nose is still slewing wastes control authority and can
curve the path. The target roll speed is therefore scaled by a weight that is 0 above
the roll start angle, 1 below the roll engage angle, and blends linearly between the
two. When no target roll is set, the roll target speed is simply 0, so that the
autopilot damps roll rotation without holding a specific angle.

Feedforward
^^^^^^^^^^^

Two feedforward terms are added to the PI controllers' output before the final clamp to
:math:`[-1, 1]`: an *acceleration feedforward* derived from the velocity setpoint, and a
*gyroscopic feedforward* that cancels the rigid-body cross-coupling between the axes.

.. _acceleration-feedforward:

Acceleration feedforward
""""""""""""""""""""""""

The velocity setpoint :math:`\omega_{ref}` changes from tick to tick as the vessel
rotates and the bang-bang profile is re-evaluated. Its time derivative is the angular
acceleration the vessel must produce to stay on the trajectory:

.. math::
   \alpha_{ref} = \frac{d\omega_{ref}}{dt}

Rather than estimate this by differencing the setpoint between ticks — which would amplify
the measured-rate jitter by :math:`1/\Delta t` — the autopilot computes it *analytically*
from the profile's own branch decisions. The commanded speed is the product
:math:`g = \text{speed}\cdot D` of the square-root (or capped) speed and the
:ref:`pointing deadband <target-angular-velocity>`, and its rate :math:`\dot g` has a
closed form on each branch of the profile:

.. math::
   \dot g = \begin{cases}
       -\tfrac{1}{2}\,\alpha\,D & \text{quadratic (bang-bang) braking} \\[4pt]
       -\dfrac{\alpha\,\text{bw}\,\text{speed}}{\text{bw}\,\text{speed} + \alpha}\,D
           & \text{linear (PI-lag) braking} \\[4pt]
       0 & \text{velocity cap} \\[4pt]
       -\dfrac{c_{\kappa}\,\text{bw}\,\text{speed}}{\text{bw} + c_{\kappa}}\,D
           & \text{speed cone, linear stopping} \\[4pt]
       -\dfrac{c_{\kappa}\,\alpha\,\text{speed}}{\alpha + c_{\kappa}\,\text{speed}}\,D
           & \text{speed cone, quadratic stopping}
   \end{cases}
   \;+\; \text{speed}\,D'\,\dot\theta

where :math:`c_{\kappa} = \kappa\,\text{bw}` is the speed cone's slope: on the cone the
profile's gradient is the constant :math:`c_{\kappa}` rather than the square root's
:math:`\alpha/\text{speed}`, and the same self-consistent on-profile error rate gives the
two sub-cases above.

The final term is the deadband's own contribution while it is on its ramp
(:math:`D' = 2/\theta_a` is constant there, and :math:`\dot\theta` is the rate of change
of the pointing error); like the braking terms it is scaled by the *tracking fraction*
described below, since it too is an on-profile value — the acceleration needed for the
measured rate to follow the collapsing command through the band, meaningful only while
the vessel is actually tracking the command. Every term is an algebraic product of the current state with
bounded coefficients — there is no :math:`1/\Delta t`, so jitter is never amplified. The
result is normalized by the maximum angular acceleration and aimed along the commanded
direction :math:`-\hat{s}` to give the feedforward control fraction:

.. math::
   x_{ff} = -\hat{s}\,\frac{\dot g}{\alpha}

which is added to the PI controller's output before clamping to :math:`[-1, 1]`:

.. math::
   x = \operatorname{clamp}(x_{ff} + x_{PI},\ -1,\ 1)

When the vessel is following the trajectory perfectly, the PI error
:math:`\omega_{ref} - \omega` is near zero and the feedforward alone drives the
actuators. The PI controller then only needs to correct for disturbances (atmospheric
drag, center-of-mass offsets) rather than the trajectory itself, cleanly separating the
two concerns so they can be tuned independently.

The closed forms above are the *on-profile* accelerations — exact only while the vessel is
actually tracking the profile down towards the target. At the start of a maneuver the
vessel is nearly at rest, far below the commanded speed, and the planned braking is
fiction; applying it there would fight the saturated PI. The braking terms are therefore
scaled by the *tracking fraction* — the attained fraction of the commanded speed along the
command direction, clamped to :math:`[0, 1]` — which is near zero at spin-up (leaving the
saturated PI to provide the acceleration phase) and rises to one as the vessel settles
onto the profile.

The tracking fraction guards only the *slow* side of the profile — the vessel moving below
the commanded speed. The opposite case also needs handling. A vessel with very high control
authority can reach the target region still rotating far *faster* than the profile plans,
and cross the target before it can stop. As it nears the crossing the commanded speed
collapses towards zero, but the predicted stopping point :math:`\boldsymbol{e}_{stop}` swings
past the target and flips the command direction :math:`\hat{s}` to the far side; the
feedforward — dominated near the target by the deadband term
:math:`\text{speed}\,D'\,\dot\theta`, which is large when the vessel sweeps quickly through
the band — then drives *towards* the overshoot instead of braking it, and can pump a
sustained oscillation about the target. To prevent this the whole feedforward is scaled by an
*overshoot gate*, the complementary factor

.. math::
   \min\!\left(1,\ \frac{\text{speed}}{\omega_{\parallel}}\right)

where :math:`\omega_{\parallel}` is the measured angular rate along the command direction
:math:`-\hat{s}`, relative to the followed :ref:`target rate <moving-targets>` on pitch and
yaw. It is one while the vessel is on the profile
(:math:`\omega_{\parallel} \approx \text{speed}`) or rotating away from the command
(:math:`\omega_{\parallel} \le 0`), so ordinary slews, holds and the feedforward's normal role
are untouched, and it falls below one only once the vessel is crossing faster than the profile
commands — handing the braking there back to the PI controller, which is well damped on its
own.

While a :ref:`smoothed <target-smoothing>` change is fed in, the effective target moves
away at the slew rate :math:`\omega_s`, and the error grows at that rate. The braking terms
add :math:`\omega_s` to the on-profile error rate, outside the tracking fraction, and
:math:`\dot\theta` in the deadband term includes it. On pitch and yaw the :ref:`followed
target rate <moving-targets>` already carries part of the slew, so only
:math:`(1 - w)\,\omega_s` is added, where :math:`w` is the weight, from 0 to 1, with which
the autopilot follows the target rate. Roll follows no target rate, and takes the whole
slew.

The setpoint is continuous but not smooth: :math:`\dot g` steps by a bounded amount at the
seams where the profile switches branch (the velocity cap engaging, the quadratic and
linear stopping terms swapping). To smear these few genuine transitions the feedforward is
passed through a short first-order low-pass filter, with a time constant of a few physics
ticks. The lag this introduces is small and is absorbed by the PI controller, which sees
the unfiltered velocity error.

On a craft the autopilot has detected as structurally flexible, this feedforward is cut
while the craft is holding attitude. As an open-loop plant inversion its gain is largest
at high frequency, making it the control path most able to re-excite the bending mode once
the inner-loop bandwidth has been floored (see :ref:`Oscillation detection and mitigation
<oscillation>`). It is restored in full while the craft is slewing, and is always present
on a rigid craft.

.. _gyroscopic-feedforward:

Gyroscopic feedforward
""""""""""""""""""""""

The :ref:`controller gain tuning <tuning-the-controllers>` models each axis as an independent
plant :math:`\tau = I\dot\omega`. The true rigid-body equation of motion, however,
couples the axes through a gyroscopic term:

.. math::
   \boldsymbol{\tau} = I\dot{\boldsymbol{\omega}} +
       \boldsymbol{\omega} \times (I\boldsymbol{\omega})

The cross term :math:`\boldsymbol{\omega}\times(I\boldsymbol{\omega})` is a torque that
the per-axis model ignores; left uncorrected the PI controllers would have to reject it
as a disturbance. The autopilot instead cancels it directly, adding a feedforward control
fraction equal to the negative of that torque normalized by the available torque on each
axis:

.. math::
   x_{gyro} = -\frac{\boldsymbol{\omega} \times (I\boldsymbol{\omega})}{\tau_{max}}

This is computed in the body frame, where the moment of inertia and available torque are
defined per axis, and summed with the other control terms before clamping to
:math:`[-1, 1]`. A diagonal moment of inertia is assumed, matching the rest of the
controller.

Because the term is quadratic in :math:`\boldsymbol{\omega}`, it is negligible at the low
angular rates of normal attitude holding — including the structural bending oscillation
that affects flexible craft — and only becomes significant for fast slews or vessels with
strongly asymmetric inertia.

.. _tuning-the-controllers:

Controller gain tuning
^^^^^^^^^^^^^^^^^^^^^^^

Three PI controllers, one for each of the pitch, roll and yaw control axes, are
used to control the vessel. Each controller takes the relevant component of the
target angular velocity as its setpoint and the vessel's current angular velocity
as its input, and outputs a control input in the range :math:`[-1, 1]`. The
following describes how the gains for these controllers are automatically tuned
based on the vessel's available torque and moment of inertia.

Consider the system in a single control axis. The input to the system is the
target angular speed :math:`\omega`. The error in the angular speed
:math:`\omega_\epsilon` is passed to the controller :math:`C`, whose output is
the control input :math:`x` passed to the vessel. The plant :math:`H` describes
how that control input affects the vessel's angular acceleration; integrating it
gives the new angular speed, which is fed back to compute the new error.

For the controller :math:`C` we use a proportional-integral controller. It has no
derivative term, so that the closed loop behaves like a second order system and
is therefore easy to tune. Its transfer function in the :math:`s` domain is:

.. math::
   C(s) = K_P + K_I s^{-1}

The control input :math:`x` is the fraction of the available torque
:math:`\tau_{max}` being applied, so the applied torque is
:math:`\tau = x\tau_{max}`. Combining this with the angular equation of motion
gives the angular acceleration in terms of the control input:

.. math::
   I &= \text{moment of inertia of the vessel} \\
   \tau &= I \dot\omega_\epsilon \\
   \Rightarrow \dot\omega_\epsilon &= \frac{x\tau_{max}}{I}

Taking the Laplace transform of this gives the transfer function for the plant
:math:`H`:

.. math::
   \mathcal{L}(\dot\omega_\epsilon(t)) &= s\omega_\epsilon(s)
                                = \frac{X(s)\tau_{max}}{I} \\
   \Rightarrow H(s) = \frac{\omega_\epsilon(s)}{X(s)} &= \frac{\tau_{max}}{Is}

The open loop transfer function for the entire system is:

.. math::
   G_{OL}(s) &= C(s) \cdot H(s) \\
             &= (K_P + K_I s^{-1}) \frac{\tau_{max}}{Is}

The closed loop transfer function is then:

.. math::
   G(s) &= \frac{G_{OL}(s)}{1 + G_{OL}(s)} \\
        &= \frac{a K_P s + a  K_I}{s^2 + a K_P s + a K_I}
           \text{ where } a = \frac{\tau_{max}}{I}

The characteristic equation for the system is therefore:

.. math::
   \Phi = s^2 + \frac{\tau_{max}}{I} K_P s + \frac{\tau_{max}}{I} K_I

The characteristic equation for a standard second order system is:

.. math::
   \Phi_{standard} &= s^2 + 2 \zeta \omega_0 s + \omega_0^2 \\

where :math:`\zeta` is the damping ratio and :math:`\omega_0` is the natural
frequency of the system.

Equating coefficients between these equations, and rearranging, gives the gains
for the PI controller in terms of :math:`\zeta` and :math:`\omega_0`:

.. math::
   K_P &= \frac{2 \zeta \omega_0 I}{\tau_{max}} \\
   K_I &= \frac{I\omega_0^2}{\tau_{max}}

We now need some performance requirements to place on the system, which determine
the values of :math:`\zeta` and :math:`\omega_0`, and therefore the gains. The
fraction by which a second order system overshoots is:

.. math::
   O = e^{-\frac{\pi\zeta}{\sqrt{1-\zeta^2}}}

and the time it takes to reach the first peak in its output is:

.. math::
   T_P = \frac{\pi}{\omega_0\sqrt{1-\zeta^2}}

These can be rearranged to give :math:`\zeta` and :math:`\omega_0` in terms of
the overshoot and time to peak:

.. math::
   \zeta &= \sqrt{\frac{\ln^2(O)}{\pi^2+\ln^2(O)}} \\
   \omega_0 &= \frac{\pi}{T_P\sqrt{1-\zeta^2}}

By default, kRPC uses the values :math:`O = 0.01` and :math:`T_P = 1`. Note that
the closed-loop bandwidth :math:`\text{bw} = 2\zeta\omega_0` used in the
:ref:`stopping-distance feedforward <stopping-distance-feedforward>` is
proportional to :math:`\omega_0`; increasing the time to peak :math:`T_P` lowers
both. With gimbal lag, the feedforward uses :math:`K_P \tau_{max} / I` from the gains below.

.. _gimbal-lag-tuning:

Gimbal lag
""""""""""

A gimbal with response speed :math:`v` moves a fraction :math:`v\,\Delta t` of the way to
its target each physics tick of length :math:`\Delta t`. That is a first-order lag with
time constant:

.. math::
   T_g = -\frac{\Delta t}{\ln(1 - v\,\Delta t)}

Only the gimbals' share of the torque lags. An axis therefore lags the command by each
gimbal's lag, weighted by its share :math:`\tau_i / \tau_{max}` of the axis's torque:

.. math::
   T = \sum_i \frac{\tau_i}{\tau_{max}} T_{g,i}

The lag adds a third pole to the closed loop. Its characteristic polynomial is:

.. math::
   T s^3 + s^2 + \frac{K_P \tau_{max}}{I} s + \frac{K_I \tau_{max}}{I}

The autopilot keeps the pair of poles above and puts the third at
:math:`p = 1/T - \text{bw}`. Equating coefficients gives:

.. math::
   K_P &= \frac{I}{\tau_{max}} \left( \text{bw} + T (\omega_0^2 - \text{bw}^2) \right) \\
   K_I &= \frac{I}{\tau_{max}} \omega_0^2 (1 - T\,\text{bw})

With no lag these are the gains above. A third pole slower than the pair would dominate
the response, so :math:`\omega_0` is capped to keep :math:`p \ge \omega_0`:

.. math::
   \omega_0 \le \frac{1}{(2\zeta + 1)\,T}

The cap scales :math:`\text{bw}` and :math:`\omega_0` by the same factor, so the damping
ratio is kept. With the default overshoot it is :math:`\omega_0 \le 0.38 / T`. On a vessel
steered only by the KS-25 "Vector", with :math:`T = 0.115` seconds, that is a time to peak
of 1.7 seconds.

The gains are recomputed every physics tick, so the autopilot adapts as the
vessel's available torque and moment of inertia change — for example as fuel is
burned, stages are dropped, or engines are throttled. The available torque is
smoothed slightly before being used, so that a sudden drop (such as an engine
shutting down while a reaction wheel keeps a small amount of torque available)
does not cause a momentary spike in the gains.

Because the :ref:`acceleration feedforward <acceleration-feedforward>` carries the
nominal trajectory demand, the PI controller only needs to reject disturbances — the
small, slowly-varying corrections from atmospheric drag, off-axis thrust, or mass
changes. The gains :math:`K_P` and :math:`K_I` derived from the overshoot and
time-to-peak parameters remain valid for this purpose, and the same settings produce a
less loaded controller that relies more on the feedforward for large maneuvers.

Integral anti-windup
""""""""""""""""""""

The integral term of a PI controller can *wind up* — accumulate a large value — whenever
the controller is unable to reduce the error for a sustained period, for example during a
long slew while the output is already saturated. A wound-up integral then overshoots
badly once the error finally clears, because it takes time to unwind. To prevent this,
the controllers use *conditional integration*: the integral stops accumulating whenever
it is already at the :math:`[-1, 1]` output limit and the new contribution would only
push it further into saturation. The integral term is also reset outright in the special
cases described under :ref:`Corner cases <corner-cases>` — on the launchpad, and on any
axis that currently has no available torque.

.. _oscillation:

Oscillation detection and mitigation
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

The autopilot measures angular velocity at the vessel's root part, so on a structurally
flexible craft (see :ref:`Flexible craft <flexible-craft>`) this measured value contains
an oscillating component from the structural bending modes — typically of the order of
0.01 to 0.1 rad/s — even when the vessel as a whole is barely rotating. If the autopilot
reacted to this oscillation it would pump energy into the bending mode and drive a growing
wobble. A single always-on broadband filter would remove it, but at the cost of phase lag
that destabilizes a responsive, high-authority craft, so the suppression must be applied
only when, and only as strongly as, it is actually needed.

The machinery is organized in three layers. An *observation* layer watches the craft and
decides whether it is flexible and, if so, at what frequency it is oscillating. A *gating*
layer turns those observations into a per-tick, per-axis decision about which mitigations
to apply and how strongly. Four independent *mitigation* primitives — the rate filter,
bandwidth floor, feedforward cut and output filter — carry out the suppression. Because
each primitive only consumes the gating layer's output, any one can be forced or disabled
on its own without disturbing the others (see :ref:`Flexible craft <flexible-craft>` for
the manual controls).

In outline, the signals flow from the two measured inputs, through the observation and
gating layers, to the four mitigations that tap into the control loop:

.. figure:: /images/user-guide/autopilot-oscillation.png
   :align: center

   Oscillation observation, gating and mitigation pipeline.

The observation layer never acts on the craft; it only sets the latch, frequency and
envelope. The gating layer combines those with the pointing error into the per-axis
weights and the tool choice. Each of the four mitigations then reads only what it needs
from the gating layer, which is why any one can be overridden without disturbing the rest.

Observation: detection and frequency estimation
"""""""""""""""""""""""""""""""""""""""""""""""

The primary signal is the *measured angular velocity*. The autopilot watches for the
tell-tale signature of a bending-mode limit cycle: the measured rate changing from one tick
to the next by more than the available torque could physically cause. This test is
independent of the loop gains and of any commanded maneuver. It produces a level between 0
and 1 per axis — rising quickly when excitation appears, decaying slowly once it subsides —
and once that level is high enough the axis is *latched* as flexible. The latch persists if
the autopilot is briefly disengaged and re-engaged, so a craft known to be flexible stays
damped. A change to the craft's parts clears it. Pitch and yaw are treated together: a
long vehicle's bending mode appears in both, so if one is found flexible the other is too.

In parallel, a frequency estimator tracks the oscillation frequency from the intervals
between sign changes of the high-passed rate. It is used only to route and tune the rate
filter, not to carry the suppression, and stays not-a-number until several half-periods
agree. It is the weak link — noisy and sometimes multi-modal — which is why the bandwidth
floor, not the notch, does the heavy lifting.

The secondary signal is the autopilot's *own control output*. On an axis already latched as
flexible, the autopilot measures the amplitude of its delivered command about the command's
slowly-varying mean: a genuine slew is a steady, one-sided push, whereas a limit cycle shows
up as a large oscillating command. This is used only for maneuver recovery, described under
:ref:`the hold gate <hold-gate>` below.

The rate filter
"""""""""""""""

The rate filter removes the oscillation from the *measured* angular velocity before any
control loop consumes it, so the loop has no gain at the bending frequency. It uses the
frequency estimate to pick the right tool: a **notch** for a low-frequency mode near the
control band (such as the roughly 1 Hz bending mode of a tall launch vehicle held vertical
on ascent), or a **low-pass** for a high-frequency mode well above the band, with its corner
derived from the estimate (at roughly a third of it). A notch is transparent everywhere
except at the mode frequency, so it can stay on permanently without slowing the craft's
response. Until the estimator has acquired a frequency the autopilot does not guess: rather
than risk a notch at the wrong place it falls back to a fixed, broadband low-pass with a
corner of about 2 Hz. This fallback — together with the bandwidth floor — is what keeps the
suppression robust when the frequency estimate is poor. The rate filter is kept up on a
latched axis whether the craft is holding or slewing.

The bandwidth floor
"""""""""""""""""""

The bandwidth floor is the *primary* stabilizer. On a latched axis it reduces the
inner-loop bandwidth (see :ref:`Controller gain tuning <tuning-the-controllers>`) towards
the oscillation bandwidth floor, dropping the loop's crossover well below the bending
frequency so the loop has little authority left with which to excite the mode. It only ever
*lowers* the bandwidth, so a rigid craft — which is never latched — is untouched. Crucially
it needs no frequency estimate, which is why it, rather than the surgical notch, carries the
suppression. Because the floored gain would otherwise distort the outer loop's
stopping-distance prediction, that prediction uses the *unfloored* gain instead (see
:ref:`Stopping-distance feedforward <stopping-distance-feedforward>`).

The feedforward cut
"""""""""""""""""""

Lowering the bandwidth alone is not enough, because the residual wobble can still leak into
the actuators through the feedforward. The :ref:`acceleration feedforward
<acceleration-feedforward>` is an open-loop plant inversion whose gain rises with frequency,
so once the bandwidth has been floored it becomes the path most able to re-drive the mode.
The feedforward cut removes it on a flexible axis while holding.

The output filter
"""""""""""""""""

Finally, a light first-order low-pass is applied to the delivered actuator command, as a
frequency-independent backstop on any residual chatter that leaks through the other paths. A
lighter version of the same filter is blended in — in proportion to the detector level — on
an axis that is *firing but not yet latched*, a noisy-but-controllable craft, to take the
buzz off the controls without committing to the full latched regime.

.. _hold-gate:

The hold gate
"""""""""""""

The rate filter stays on whenever an axis is latched, but the bandwidth floor, feedforward
cut and output filter are gated on whether the axis is *holding* attitude or *slewing*. The
gating layer computes a continuous hold factor from the pointing error — 1 while holding, 0
while slewing — and applies these three mitigations only while holding, so that a commanded
maneuver runs at full authority and responsiveness. The factor is per axis group: pitch and
yaw key on the pointing error, while roll keys on the larger of the pointing and roll
errors, so a pure roll maneuver releases the roll axis.

This gate has a blind spot. A large maneuver on a very flexible craft can itself excite the
bending mode into a sustained oscillation that holds the pointing error just large enough to
keep the gate released — so the craft never settles. This is where the control-output signal
comes in: when a latched axis shows a sustained control oscillation, the holding mitigations
are re-engaged regardless of the pointing error, until the oscillation dies away. This
recovery runs at the floored bandwidth and so takes a few seconds. Because it is OR-ed into
the hold gate, it only matters while the axis would otherwise be slewing, and cannot cause
hunting once the craft has settled.

A rigid or high-authority craft never latches and so triggers none of this; the adaptation
is safe to leave always on.

.. _control-surfaces:

Control surfaces
^^^^^^^^^^^^^^^^

A control surface's torque scales with dynamic pressure, and the surface moves to a new
deflection at a fixed actuator speed. The autopilot models the surfaces through the share
:math:`s` of each axis's available torque they provide. An axis with no surfaces has
:math:`s = 0`, and the mechanisms below then leave it unchanged.

Torque and roll gain
""""""""""""""""""""

Each surface's torque is the cross product of its offset from the center of mass and the
change in lift between no deflection and full deflection. For roll, the game deflects each
surface by its roll input :math:`u` times a roll gain :math:`K_i`, clamped to its range.
The gain grows with the surface's distance from the center of mass. The roll torque is
therefore linear in the input until each surface in turn reaches its range:

.. math::
   \tau(u) = \tau_{lin}\,u + \sum_i \tau_i \min(1, K_i u)

where :math:`\tau_i` is surface :math:`i`'s torque at full deflection and
:math:`\tau_{lin}` is the torque of the other sources. The roll PI controller outputs a
fraction :math:`x` of the available roll torque, and the autopilot solves
:math:`\tau(u) = x\,\tau(1)` for :math:`u` by bisection. A surface with :math:`K_i < 1`
never reaches full deflection, so its available roll torque is scaled by :math:`K_i`.

Actuator model
""""""""""""""

A surface swings through its range :math:`r` at its actuator speed :math:`v` in
:math:`r/v` seconds. An axis's swing time :math:`T_s` is that of its slowest surface. The
other torque sources respond at once, so the axis lags the command by:

.. math::
   T = s\,T_s

The autopilot tracks a modeled delivered command that moves toward the command at
:math:`1/T` per second. On a tick where the model lags the command, the axis's integral
term holds, and the tick counts toward the bandwidth back-off below. The command itself
goes to the game unchanged.

Reversal lag
""""""""""""

A rotating vessel keeps turning for about :math:`T` after the command reverses, while the
surfaces swing back. The :ref:`stopping-distance feedforward
<stopping-distance-feedforward>` adds this to the predicted stopping point:

.. math::
   \theta_{ff} = \theta + \Delta\theta + T\,(\omega - \omega_t)

The rate :math:`\omega_t` is the target's own rotation, as a surface tracking a steadily
moving target never reverses. On roll it is the :ref:`estimated target rate
<moving-targets>`. On pitch and yaw the profile's :math:`\omega` is already relative to the
target rate it follows, so :math:`\omega_t` is zero there.

Bandwidth back-off
""""""""""""""""""

A step lags the surfaces for a few tenths of a second. A limit cycle through the rate
limit lags them most of the time. The autopilot tells the two apart by the fraction
:math:`f` of ticks on which the model lags the command, and sets each axis's bandwidth
scale :math:`b` from it:

* :math:`f` is low-pass filtered with a 2 second time constant.
* While :math:`f > 0.5`, :math:`b` decays by half its value per second, to a floor of 0.2.
* Otherwise :math:`b` recovers at 0.1 per second.

The scale multiplies :math:`\omega_0` in the :ref:`gain tuning <tuning-the-controllers>`,
so :math:`K_P` scales with :math:`b`, :math:`K_I` with :math:`b^2`, and the damping ratio
is kept.

.. _aerodynamic-rate-limit:

Aerodynamic rate limit
""""""""""""""""""""""

The steady rate a vessel holds on an axis is set by the spare control torque: the
available torque less the trim, the slowly varying average of the command over 3 seconds.
Every 0.5 seconds the autopilot evaluates the vessel's aerodynamics at a range of
attitudes and rates, and finds that steady rate for each axis:

* **Pitch and yaw.** It searches for the incidence :math:`i`, up to 30°, at which the
  aerodynamic restoring moment uses up the spare torque. At that incidence the aerodynamic
  force :math:`F`, the thrust :math:`T_h` and the weight across the flight path
  :math:`W_\perp` turn the flight path at:

  .. math::
     \omega = \frac{F + T_h \sin i \pm W_\perp}{m v}

  where :math:`m` is the vessel's mass and :math:`v` its airspeed. The weight helps a turn
  toward it and opposes a turn away from it, so each axis has a limit per direction. Each
  limit is at least the rate that leans the nose to :math:`i` in 10 seconds, so the vessel
  still corrects a small error in a direction it cannot sustain a turn in.

* **Roll.** It finds the roll rate, up to 3 rad/s, at which the aerodynamic damping moment
  uses up the spare torque.

The limit is 0.7 times that rate, divided by the surface share :math:`s`, as only the
surfaces' share of the torque lags the command. Pitch and yaw are controlled in the
:ref:`roll-invariant frame <roll-invariant-frame>`, so each takes the radius along it of
the ellipse with the body-axis limits as its semi-axes. The limit is infinite out of the
atmosphere.
