using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using UnityEngine;
using Tuple3 = System.Tuple<double, double, double>;
using TupleV3 = System.Tuple<Vector3d, Vector3d>;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// An RCS block or thruster. Obtained by calling <see cref="Part.RCS"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public class RCS : Equatable<RCS>, IGameObjectState
    {
        ModuleRef rcsRef;

        internal static bool Is (Part part)
        {
            return Is (part.InternalPart);
        }

        internal static bool Is (global::Part part)
        {
            return part.HasModule<ModuleRCS> ();
        }

        internal RCS (Part part)
        {
            Part = part;
            rcsRef = ModuleRef.ForType<ModuleRCS> (part.InternalPart);
            if (rcsRef.Find (part.InternalPart) == null)
                throw new ArgumentException ("Part does not have a ModuleRCS PartModule");
        }

        ModuleRCS InternalRCS {
            get { return (ModuleRCS)rcsRef.Get (Part.InternalPart); }
        }

        /// <summary>
        /// The state of the part carrying the RCS thrusters, or destroyed once that part
        /// loses the module.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return rcsRef.StateOn (Part); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (RCS other)
        {
            return !ReferenceEquals (other, null) && Part == other.Part && rcsRef == other.rcsRef;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Part).And (rcsRef);
        }

        /// <summary>
        /// The part object for this RCS.
        /// </summary>
        [KRPCProperty]
        public Part Part { get; private set; }

        /// <summary>
        /// Whether the RCS thrusters are active.
        /// An RCS thruster is inactive if the RCS action group is disabled
        /// (<see cref="Control.RCS"/>), the RCS thruster itself is not enabled
        /// (<see cref="Enabled"/>), or it is covered by a fairing
        /// (<see cref="Part.Shielded"/>) and cannot thrust while shielded.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Active {
            get {
                var p = Part.InternalPart;
                return
                p.vessel.ActionGroups.groups [BaseAction.GetGroupIndex (KSPActionGroup.RCS)] &&
                (!p.ShieldedFromAirstream || InternalRCS.shieldedCanThrust) &&
                InternalRCS.rcsEnabled &&
                InternalRCS.isEnabled &&
                !InternalRCS.isJustForShow;
            }
        }

        /// <summary>
        /// Whether the RCS thrusters are enabled.
        /// </summary>
        [KRPCProperty]
        public bool Enabled {
            get { return InternalRCS.rcsEnabled; }
            set { InternalRCS.rcsEnabled = value; }
        }

        /// <summary>
        /// Whether the RCS thruster will fire when pitch control input is given.
        /// </summary>
        [KRPCProperty]
        public bool PitchEnabled {
            get { return InternalRCS.enablePitch; }
            set { InternalRCS.enablePitch = value; }
        }

        /// <summary>
        /// Whether the RCS thruster will fire when yaw control input is given.
        /// </summary>
        [KRPCProperty]
        public bool YawEnabled {
            get { return InternalRCS.enableYaw; }
            set { InternalRCS.enableYaw = value; }
        }

        /// <summary>
        /// Whether the RCS thruster will fire when roll control input is given.
        /// </summary>
        [KRPCProperty]
        public bool RollEnabled {
            get { return InternalRCS.enableRoll; }
            set { InternalRCS.enableRoll = value; }
        }

        /// <summary>
        /// Whether the RCS thruster will fire when forward control input is given.
        /// </summary>
        [KRPCProperty]
        public bool ForwardEnabled {
            get { return InternalRCS.enableZ; }
            set { InternalRCS.enableZ = value; }
        }

        /// <summary>
        /// Whether the RCS thruster will fire when up control input is given.
        /// </summary>
        [KRPCProperty]
        public bool UpEnabled {
            get { return InternalRCS.enableY; }
            set { InternalRCS.enableY = value; }
        }

        /// <summary>
        /// Whether the RCS thruster will fire when right control input is given.
        /// </summary>
        [KRPCProperty]
        public bool RightEnabled {
            get { return InternalRCS.enableX; }
            set { InternalRCS.enableX = value; }
        }

        /// <summary>
        /// Whether the RCS control is being set directly, bypassing the vessel's
        /// normal flight controls. When enabled, the rotation and translation demand is set by
        /// <see cref="RotationOverride"/> and <see cref="TranslationOverride"/> instead of the
        /// normal control inputs. The override is automatically released if the
        /// controlling client disconnects or the vessel changes.
        /// Precision mode leaves an overridden block at full thrust.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool InputOverride {
            get { return ActuatorControlAddon.GetRCSOverride (InternalRCS); }
            set { ActuatorControlAddon.SetRCSOverride (InternalRCS, value); }
        }

        /// <summary>
        /// The rotation demand applied when <see cref="InputOverride"/> is enabled, in the pitch,
        /// roll and yaw axes. Each component is a normalized control input between -1 and 1.
        /// </summary>
        /// <remarks>
        /// The block ignores the component for an axis it is disabled for, such as pitch when
        /// <see cref="PitchEnabled"/> is <c>false</c>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Tuple3 RotationOverride {
            get { return ActuatorControlAddon.GetRCSRotation (InternalRCS).ToTuple (); }
            set { ActuatorControlAddon.SetRCSRotation (InternalRCS, value.ToVector ()); }
        }

        /// <summary>
        /// The translation demand applied when <see cref="InputOverride"/> is enabled, in the
        /// right, up and forward axes. Each component is a normalized control input between -1
        /// and 1.
        /// </summary>
        /// <remarks>
        /// The block ignores the component for an axis it is disabled for, such as right when
        /// <see cref="RightEnabled"/> is <c>false</c>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Tuple3 TranslationOverride {
            get { return ActuatorControlAddon.GetRCSTranslation (InternalRCS).ToTuple (); }
            set { ActuatorControlAddon.SetRCSTranslation (InternalRCS, value.ToVector ()); }
        }

        /// <summary>
        /// Whether the thrusters are being set individually, bypassing the vessel's normal flight
        /// controls and <see cref="InputOverride"/>. When enabled, each thruster in
        /// <see cref="Thrusters"/> fires at its <see cref="Thruster.ThrustLevel"/>, which starts
        /// at zero. The override is automatically released if the controlling client disconnects
        /// or the vessel changes.
        /// Precision mode and the axis toggles, such as <see cref="PitchEnabled"/>, do not affect
        /// an overridden block.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        [KRPCRequiresMod (typeof (ExternalAPI.Harmony))]
        public bool ThrustersOverride {
            get { return ActuatorControlAddon.GetRCSThrustersOverride (InternalRCS); }
            set { ActuatorControlAddon.SetRCSThrustersOverride (InternalRCS, value); }
        }

        /// <summary>
        /// The thrust level at or below which a thruster does not fire, between 0 and 1.
        /// </summary>
        [KRPCProperty]
        public float MinThrustLevel {
            get { return InternalRCS.EPSILON; }
        }

        /// <summary>
        /// The available torque, in <unit>N.m</unit>, that can be produced by this RCS,
        /// in the positive and negative pitch, roll and yaw axes of the vessel. These axes
        /// correspond to the coordinate axes of the <see cref="Vessel.ReferenceFrame"/>.
        /// Returns zero if RCS is disable.
        /// </summary>
        /// <remarks>
        /// Precision mode weakens the block, and the available torque follows it. A block
        /// driven by <see cref="InputOverride"/> or <see cref="ThrustersOverride"/> is exempt, so
        /// <see cref="OverrideWrench"/> can report the larger torque an override reaches.
        /// The axis toggles, such as <see cref="PitchEnabled"/>, remove the torque in their axes,
        /// except from a block driven by <see cref="ThrustersOverride"/>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public AxisRange AvailableTorque {
            get { return new AxisRange (AvailableTorqueVectors); }
        }

        internal TupleV3 AvailableTorqueVectors {
            get {
                if (!Active)
                    return ITorqueProviderExtensions.zero;
                return GetTorqueVectors();
            }
        }

        /// <summary>
        /// The available force, in Newtons, that can be produced by this RCS,
        /// in the positive and negative x, y and z axes of the vessel. These axes
        /// correspond to the coordinate axes of the <see cref="Vessel.ReferenceFrame"/>.
        /// Returns zero if RCS is disabled.
        /// </summary>
        /// <remarks>
        /// Precision mode weakens the block, and the available force follows it. A block
        /// driven by <see cref="InputOverride"/> or <see cref="ThrustersOverride"/> is exempt, so
        /// <see cref="OverrideWrench"/> can report the larger force an override reaches.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public AxisRange AvailableForce {
            get { return new AxisRange (AvailableForceVectors); }
        }

        internal TupleV3 AvailableForceVectors {
            get {
                if (!Active)
                    return ITorqueProviderExtensions.zero;
                return GetForceVectors ();
            }
        }

        /// <summary>
        /// The force being applied by the RCS thrusters, in Newtons. The vector is in the
        /// vessel's reference frame (<see cref="Vessel.ReferenceFrame"/>).
        /// Returns zero if the RCS is inactive.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Tuple3 Force {
            get { return AppliedForceAndTorque ().Item1.ToTuple (); }
        }

        /// <summary>
        /// The torque being applied by the RCS thrusters about the vessel's center of mass,
        /// in <unit>N.m</unit>. The vector is in the vessel's reference frame
        /// (<see cref="Vessel.ReferenceFrame"/>). Returns zero if the RCS is inactive.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Tuple3 Torque {
            get { return AppliedForceAndTorque ().Item2.ToTuple (); }
        }

        /// <summary>
        /// The force and torque the given demands would produce, in Newtons and <unit>N.m</unit>.
        /// </summary>
        /// <returns>The force, and the torque about the vessel's center of mass, in the vessel's
        /// reference frame (<see cref="Vessel.ReferenceFrame"/>), or zero if the RCS is
        /// inactive.</returns>
        /// <param name="rotation">A rotation demand, as set by
        /// <see cref="RotationOverride"/>.</param>
        /// <param name="translation">A translation demand, as set by
        /// <see cref="TranslationOverride"/>.</param>
        /// <remarks>
        /// The demands do not have to be applied. The prediction leaves out full thrust, which
        /// <see cref="Force"/> and <see cref="Torque"/> include.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Wrench OverrideWrench (Tuple3 rotation, Tuple3 translation)
        {
            var forceAndTorque = DemandForceAndTorque (rotation, translation);
            return new Wrench (forceAndTorque.Item1, forceAndTorque.Item2);
        }

        /// <summary>
        /// Whether the game has stopped allocating thrust to the nozzles. ModuleRCS returns
        /// early from its update in high warp, leaving the last allocation in place.
        /// </summary>
        internal static bool ThrustAllocationStale {
            get { return TimeWarp.CurrentRate > 1f && TimeWarp.WarpMode == TimeWarp.Modes.HIGH; }
        }

        /// <summary>
        /// Sums the force and torque the game allocated to each nozzle in the last physics
        /// frame, in the vessel's reference frame.
        /// </summary>
        TupleV3 AppliedForceAndTorque ()
        {
            if (!Active || ThrustAllocationStale)
                return ITorqueProviderExtensions.zero;
            var frame = Part.Vessel.ReferenceFrame;
            var force = Vector3d.zero;
            var torque = Vector3d.zero;
            foreach (var thruster in Thrusters) {
                var thrust = thruster.Thrust;
                if (thrust <= 0f)
                    continue;
                var thrusterForce = thruster.ThrustDirection (frame).ToVector () * thrust;
                force += thrusterForce;
                torque += Vector3d.Cross (thruster.ThrustPosition (frame).ToVector (), thrusterForce);
            }
            return new TupleV3 (force, torque);
        }

        /// <summary>
        /// Runs the game's thrust allocation over the nozzles for the given demands, in the
        /// vessel's reference frame. A nozzle fires when its exhaust aligns with the demand,
        /// hence the sign of each dot product, and the two terms are summed before the clamp.
        /// </summary>
        TupleV3 DemandForceAndTorque (Tuple3 rotationDemand, Tuple3 translationDemand)
        {
            if (!Active)
                return ITorqueProviderExtensions.zero;
            // The demands go through the mapping the override applies, clamped as its setters
            // clamp them
            Vector3 rotationInput = rotationDemand.ToVector ();
            Vector3 translationInput = translationDemand.ToVector ();
            Vector3d rotation = ActuatorControlAddon.RCSRotationInput (InternalRCS, rotationInput.Clamp (-1f, 1f));
            Vector3d translation = ActuatorControlAddon.RCSTranslationInput (InternalRCS, translationInput.Clamp (-1f, 1f));
            var frame = Part.Vessel.ReferenceFrame;
            var thrust = AvailableThrust;
            var force = Vector3d.zero;
            var torque = Vector3d.zero;
            foreach (var thruster in Thrusters) {
                var direction = thruster.ThrustDirection (frame).ToVector ();
                var position = thruster.ThrustPosition (frame).ToVector ();
                var demand = Math.Max (0, -Vector3d.Dot (direction, translation));
                if (rotation != Vector3d.zero) {
                    var lever = Vector3d.Exclude (rotation, position);
                    if (lever.sqrMagnitude > 0)
                        demand += Math.Max (0, -Vector3d.Dot (direction, Vector3d.Cross (rotation, lever.normalized)));
                }
                var thrusterForce = direction * Math.Min (demand, 1) * thrust;
                force += thrusterForce;
                torque += Vector3d.Cross (position, thrusterForce);
            }
            return new TupleV3 (force, torque);
        }

        /// <summary>
        /// The factor precision mode applies to a nozzle's thrust. The game either divides by
        /// the nozzle's lever arm about the center of mass, or scales by a fixed factor. The
        /// vessel reference frame is centered on the center of mass, so the thrust position is
        /// the lever arm. Reading the module's own two fields keeps a block with an input
        /// override, whose install neutralizes them, at full thrust. A thruster level replaces
        /// the demand after the game has applied the factor to it.
        /// </summary>
        double PrecisionFactor (Tuple3 direction, Tuple3 position)
        {
            var handler = FlightInputHandler.fetch;
            if (handler == null || !handler.precisionMode || ActuatorControlAddon.GetRCSThrustersOverride (InternalRCS))
                return 1;
            if (!InternalRCS.useLever)
                return InternalRCS.precisionFactor;
            var lever = Vector3d.Exclude (direction.ToVector (), position.ToVector ()).magnitude;
            return lever > 1 ? 1 / lever : 1;
        }

        /// <summary>
        /// Calculates available torque vectors.
        /// We use this custom code rather than KSPs ITorqueProvider as it produces erroneous values.
        /// </summary>
        private TupleV3 GetTorqueVectors()
        {
            var frame = Part.Vessel.ReferenceFrame;
            var thrust = AvailableThrust;
            // The thruster levels bypass the axis toggles
            var allAxes = ActuatorControlAddon.GetRCSThrustersOverride (InternalRCS);
            double torqueX = 0;
            double torqueXn = 0;
            double torqueY = 0;
            double torqueYn = 0;
            double torqueZ = 0;
            double torqueZn = 0;
            foreach (var thruster in Thrusters) {
                // torque = cross product of position and force
                var thrustPosition = thruster.ThrustPosition(frame);
                var thrustDirection = thruster.ThrustDirection(frame);
                var nozzleThrust = thrust * PrecisionFactor (thrustDirection, thrustPosition);
                var forceX = thrustDirection.Item1 * nozzleThrust;
                var forceY = thrustDirection.Item2 * nozzleThrust;
                var forceZ = thrustDirection.Item3 * nozzleThrust;
                var posX = thrustPosition.Item1;
                var posY = thrustPosition.Item2;
                var posZ = thrustPosition.Item3;
                double torque = 0;
                // Torque around X axis (pitch)
                torque = allAxes || InternalRCS.enablePitch ? posY * forceZ - posZ * forceY : 0d;
                if (torque > 0) torqueX += torque;
                else torqueXn += -torque;
                // Torque around Y axis (roll)
                torque = allAxes || InternalRCS.enableRoll ? posZ * forceX - posX * forceZ : 0d;
                if (torque > 0) torqueY += torque;
                else torqueYn += -torque;
                // Torque around Z axis (yaw)
                torque = allAxes || InternalRCS.enableYaw ? posX * forceY - posY * forceX : 0d;
                if (torque > 0) torqueZ += torque;
                else torqueZn += -torque;
            }
            return new TupleV3(
                new Vector3d(torqueX, torqueY, torqueZ),
                new Vector3d(-torqueXn, -torqueYn, -torqueZn));
        }

        /// <summary>
        /// Calculates available force vectors.
        /// </summary>
        private TupleV3 GetForceVectors ()
        {
            var frame = Part.Vessel.ReferenceFrame;
            // Thrust-limited (and fuel-gated) thrust, so available force reflects the thrust limiter
            // (consistent with GetTorqueVectors).
            var thrust = AvailableThrust;
            var force = Vector3d.zero;
            var forceN = Vector3d.zero;
            foreach (var thruster in Thrusters) {
                var thrustDirection = thruster.ThrustDirection (frame);
                var thrustPosition = thruster.ThrustPosition (frame);
                var nozzleThrust = thrust * PrecisionFactor (thrustDirection, thrustPosition);
                var forceX = thrustDirection.Item1 * nozzleThrust;
                var forceY = thrustDirection.Item2 * nozzleThrust;
                var forceZ = thrustDirection.Item3 * nozzleThrust;
                if (forceX > 0)
                    force.x += forceX;
                else
                    forceN.x += forceX;
                if (forceY > 0)
                    force.y += forceY;
                else
                    forceN.y += forceY;
                if (forceZ > 0)
                    force.z += forceZ;
                else
                    forceN.z += forceZ;
            }
            return new TupleV3(force, forceN);
        }

        /// <summary>
        /// Get the thrust of the RCS thruster with the given atmospheric conditions, in Newtons.
        /// </summary>
        float GetThrust (double throttle, double pressure)
        {
            pressure *= PhysicsGlobals.KpaToAtmospheres;
            return 1000f * (float)InternalRCS.maxFuelFlow * (float)throttle * (float)InternalRCS.G * InternalRCS.atmosphereCurve.Evaluate ((float)pressure);
        }

        /// <summary>
        /// The amount of thrust, in Newtons, that would be produced by the thruster when activated.
        /// Returns zero if the thruster does not have any fuel.
        /// Takes the thrusters current <see cref="ThrustLimit"/> and atmospheric conditions
        /// into account.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float AvailableThrust {
            get {
                if (!HasFuel)
                    return 0f;
                return GetThrust (ThrustLimit, InternalRCS.vessel.staticPressurekPa);
            }
        }

        /// <summary>
        /// The maximum amount of thrust that can be produced by the RCS thrusters when active,
        /// in Newtons, with the <see cref="ThrustLimit"/> set to 100%.
        /// Takes atmospheric conditions into account.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float MaxThrust {
            get { return GetThrust (1f, InternalRCS.vessel.staticPressurekPa); }
        }

        /// <summary>
        /// The maximum amount of thrust that can be produced by the RCS thrusters when active
        /// in a vacuum, in Newtons.
        /// </summary>
        [KRPCProperty]
        public float MaxVacuumThrust {
            get { return InternalRCS.thrusterPower * 1000f; }
        }

        /// <summary>
        /// The thrust limiter of the thruster. A value between 0 and 1.
        /// </summary>
        [KRPCProperty]
        public float ThrustLimit {
            get { return InternalRCS.thrustPercentage / 100f; }
            set { InternalRCS.thrustPercentage = (value * 100f).Clamp (0f, 100f); }
        }

        /// <summary>
        /// A list of thrusters, one of each nozzel in the RCS part.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public IList<Thruster> Thrusters {
            get {
                // The mesh carries the nozzles of every part variant, and the game fires only the
                // ones the chosen variant leaves active in the hierarchy
                var transforms = InternalRCS.thrusterTransforms;
                return Enumerable.Range (0, transforms.Count)
                    .Where (i => transforms [i].gameObject.activeInHierarchy)
                    .Select (i => new Thruster (Part, InternalRCS, i))
                    .ToList ();
            }
        }

        /// <summary>
        /// The current specific impulse of the RCS, in seconds. Returns zero
        /// if the RCS is not active.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float SpecificImpulse {
            get { return InternalRCS.realISP; }
        }

        /// <summary>
        /// The vacuum specific impulse of the RCS, in seconds.
        /// </summary>
        [KRPCProperty]
        public float VacuumSpecificImpulse {
            get { return InternalRCS.atmosphereCurve.Evaluate (0); }
        }

        /// <summary>
        /// The specific impulse of the RCS at sea level on Kerbin, in seconds.
        /// </summary>
        [KRPCProperty]
        public float KerbinSeaLevelSpecificImpulse {
            get { return InternalRCS.atmosphereCurve.Evaluate (1); }
        }

        /// <summary>
        /// Ensures the propellant amounts have been updated, which may not have
        /// happened if the engine has not been activated.
        /// </summary>
        void UpdateConnectedResources()
        {
            foreach (var propellant in InternalRCS.propellants)
                propellant.UpdateConnectedResources(InternalRCS.part);
        }

        /// <summary>
        /// The names of resources that the RCS consumes.
        /// </summary>
        [KRPCProperty]
        public IList<string> Propellants {
            get { return InternalRCS.propellants.Select (x => x.name).ToList (); }
        }

        /// <summary>
        /// The ratios of resources that the RCS consumes. A dictionary mapping resource names
        /// to the ratios at which they are consumed by the RCS.
        /// </summary>
        [KRPCProperty]
        public IDictionary<string, float> PropellantRatios {
            get
            {
                var max = InternalRCS.propellants.Max (p => p.ratio);
                return InternalRCS.propellants.ToDictionary (p => p.name, p => p.ratio / max);
            }
        }

        /// <summary>
        /// Whether the RCS has fuel available.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool HasFuel {
            get
            {
                UpdateConnectedResources();
                foreach (var propellant in InternalRCS.propellants)
                    if (propellant.actualTotalAvailable < 0.001)
                        return false;
                return true;
            }
        }
    }
}
