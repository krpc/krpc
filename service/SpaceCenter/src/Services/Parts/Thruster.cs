using System;
using System.Reflection;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using UnityEngine;
using Tuple3 = System.Tuple<double, double, double>;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The component of an <see cref="Engine"/> or <see cref="RCS"/> part that generates thrust.
    /// Can obtained by calling <see cref="Engine.Thrusters"/> or <see cref="RCS.Thrusters"/>.
    /// </summary>
    /// <remarks>
    /// Engines can consist of multiple thrusters.
    /// For example, the S3 KS-25x4 "Mammoth" has four rocket nozzels, and so consists of
    /// four thrusters.
    /// </remarks>
    [KRPCClass (Service = "SpaceCenter")]
    public class Thruster : Equatable<Thruster>, IGameObjectState
    {
        readonly Part part;
        // A thruster belongs either to an engine or to a set of RCS thrusters, so one of
        // these two references is unset. A part can carry both. The transform index runs
        // within a module, so a thruster is identified by its module as well
        ModuleRef engineRef;
        ModuleRef rcsRef;
        ModuleRef gimbalRef;
        readonly int transformIndex;

        internal Thruster (Part thrusterPart, ModuleEngines thrusterEngine, ModuleGimbal thrusterGimbal, int thrusterTransformIndex)
        {
            part = thrusterPart;
            var internalPart = thrusterPart.InternalPart;
            engineRef = ModuleRef.ForModule (thrusterEngine);
            rcsRef = ModuleRef.None;
            gimbalRef = thrusterGimbal == null
                ? ModuleRef.None
                : ModuleRef.ForModule (thrusterGimbal);
            transformIndex = thrusterTransformIndex;
        }

        internal Thruster (Part thrusterPart, ModuleRCS thrusterRCS, int thrusterTransformIndex)
        {
            part = thrusterPart;
            engineRef = ModuleRef.None;
            rcsRef = ModuleRef.ForModule (thrusterRCS);
            gimbalRef = ModuleRef.None;
            transformIndex = thrusterTransformIndex;
        }

        ModuleEngines InternalEngine {
            get { return (ModuleEngines)engineRef.Find (part.InternalPart); }
        }

        ModuleRCS InternalRCS {
            get { return (ModuleRCS)rcsRef.Find (part.InternalPart); }
        }

        ModuleGimbal InternalGimbal {
            get { return (ModuleGimbal)gimbalRef.Find (part.InternalPart); }
        }

        /// <summary>
        /// The state of the engine or RCS module the thruster is part of. Either is enough,
        /// so the thruster takes the more alive of their states.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return engineRef.StateOn (part).MostAlive (rcsRef.StateOn (part)); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Thruster other)
        {
            return
            !ReferenceEquals (other, null) &&
            part == other.part &&
            engineRef == other.engineRef &&
            rcsRef == other.rcsRef &&
            transformIndex == other.transformIndex;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (part)
                .And (engineRef)
                .And (rcsRef)
                .And (transformIndex);
        }

        /// <summary>
        /// The <see cref="Part"/> that contains this thruster.
        /// </summary>
        [KRPCProperty]
        public Part Part {
            get { return part; }
        }

        /// <summary>
        /// The thrust being produced by the thruster, in Newtons.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float Thrust {
            get {
                var engine = InternalEngine;
                if (engine != null) {
                    // The engine's thrust is split across its nozzles by these weights
                    var multipliers = engine.thrustTransformMultipliers;
                    if (multipliers == null || transformIndex >= multipliers.Count)
                        return 0f;
                    return engine.finalThrust * multipliers [transformIndex] * 1000f;
                }
                // ModuleRCS records the thrust it allocated to each nozzle, in kilonewtons
                var forces = InternalRCS.thrustForces;
                if (RCS.ThrustAllocationStale || forces == null || transformIndex >= forces.Length)
                    return 0f;
                return forces [transformIndex] * 1000f;
            }
        }

        /// <summary>
        /// Commanded thruster level, setting it requires <see cref="RCS.ThrustersOverride"/> or
        /// <see cref="Engine.IndependentThrottle"/> to be enabled.
        ///
        /// IndividualRCS (<see cref="SpaceCenter.IndividualRCSAvailable"/>) is required to set on RCS.
        /// Engine works the same as <see cref="Engine.Throttle"/>.
        ///
        /// Reading returns commanded thrust level in the previous physics frame.
        /// Value is normalized between 0 and 1.
        /// </summary>
        [KRPCProperty]
        public float ThrustLevel
        {
            get
            {
                if (InternalEngine)
                    return InternalEngine.currentThrottle;

                return Mathf.Clamp(InternalRCS.thrustForces[transformIndex] / InternalRCS.CalculateThrust(1f, out _), 0f, 1f);
            }
            set
            {
                if (InternalEngine)
                    InternalEngine.independentThrottlePercentage = value * 100;
                else
                    ActuatorControlAddon.SetRCSThruster(InternalRCS, transformIndex, value);
            }
        }

        /// <summary>
        /// Minimum commanded thrust level for it to fire.
        ///
        /// Value is normalized between 0 and 1.
        /// </summary>
        [KRPCProperty]
        public float MinThrustLevel
        {
            get
            {
                var engine = InternalEngine;

                // Keeping unimplemented for now, maybe it's useful for RO ?
                if (engine != null)
                {
                    return float.NaN;
                }

                return InternalRCS.EPSILON;
            }
        }

        /// <summary>
        /// Thrust produced at minimum throttle that produces thrust,
        /// for RCS this is at <see cref="MinThrustLevel"/>.
        ///
        /// Value is normalized between 0 and 1.
        /// </summary>
        [KRPCProperty]
        public float MinThrust
        {
            get
            {
                var engine = InternalEngine;

                // Keeping unimplemented for now, maybe it's useful for RO ?
                if (engine != null)
                {
                    return float.NaN;
                }

                return InternalRCS.EPSILON * MaxThrust;
            }
        }

        /// <summary>
        /// Maximum force thruster can produce, in Newtons.
        ///
        /// Takes the current atmospheric conditions into account.
        /// Value may be zero until a thruster has fired.
        /// </summary>
        [KRPCProperty]
        public float MaxThrust
        {
            get
            {
                var engine = InternalEngine;

                if (engine != null)
                {
                    // The engine's thrust is split across its nozzles by these weights
                    var multipliers = engine.thrustTransformMultipliers;
                    if (multipliers == null || transformIndex >= multipliers.Count)
                        return 0f;

                    return engine.MaxThrustOutputAtm() * multipliers[transformIndex] * 1000f;
                }

                MethodInfo method = InternalRCS.GetType().GetMethod("IsAdjusterBreakingRCS", BindingFlags.NonPublic | BindingFlags.Instance);
                bool isRCSBroken = (bool)method.Invoke(InternalRCS, new object[] { });

                // Check if capable of producing thrust
                if (isRCSBroken || (InternalRCS.part.ShieldedFromAirstream && !InternalRCS.shieldedCanThrust))
                {
                    return 0f;
                }
                else
                {
                    // All nozzles produce the same maximum thrust
                    return InternalRCS.CalculateThrust(1f, out _) * 1000f;
                }
            }
        }

        /// <summary>
        /// The position at which the thruster generates thrust, in the given reference frame.
        /// For gimballed engines, this takes into account the current rotation of the gimbal.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        [KRPCMethod]
        public Tuple3 ThrustPosition (ReferenceFrame referenceFrame)
        {
            return referenceFrame.PositionFromWorldSpace (WorldTransform.position).ToTuple ();
        }

        /// <summary>
        /// The direction of the force generated by the thruster, in the given reference frame.
        /// This is opposite to the direction in which the thruster expels propellant.
        /// For gimballed engines, this takes into account the current rotation of the gimbal.
        /// </summary>
        /// <returns>The direction as a unit vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// direction is in.</param>
        [KRPCMethod]
        public Tuple3 ThrustDirection (ReferenceFrame referenceFrame)
        {
            return referenceFrame.DirectionFromWorldSpace (WorldThrustDirection).ToTuple ();
        }

        /// <summary>
        /// The position at which the thruster generates thrust, when the engine is in its
        /// initial position (no gimballing), in the given reference frame.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        /// <remarks>
        /// This position can move when the gimbal rotates. This is because the thrust position and
        /// gimbal position are not necessarily the same.
        /// </remarks>
        [KRPCMethod]
        public Tuple3 InitialThrustPosition (ReferenceFrame referenceFrame)
        {
            StashGimbalRotation ();
            var position = WorldTransform.position;
            RestoreGimbalRotation ();
            return referenceFrame.PositionFromWorldSpace (position).ToTuple ();
        }

        /// <summary>
        /// The direction of the force generated by the thruster, when the engine is in its
        /// initial position (no gimballing), in the given reference frame.
        /// This is opposite to the direction in which the thruster expels propellant.
        /// </summary>
        /// <returns>The direction as a unit vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// direction is in.</param>
        [KRPCMethod]
        public Tuple3 InitialThrustDirection (ReferenceFrame referenceFrame)
        {
            StashGimbalRotation ();
            var direction = WorldThrustDirection;
            RestoreGimbalRotation ();
            return referenceFrame.DirectionFromWorldSpace (direction).ToTuple ();
        }

        /// <summary>
        /// A reference frame that is fixed relative to the thruster and orientated with
        /// its thrust direction (<see cref="ThrustDirection"/>).
        /// For gimballed engines, this takes into account the current rotation of the gimbal.
        /// <list type="bullet">
        /// <item><description>
        /// The origin is at the position of thrust for this thruster
        /// (<see cref="ThrustPosition"/>).</description></item>
        /// <item><description>
        /// The axes rotate with the thrust direction.
        /// This is the direction in which the thruster expels propellant, including any gimballing.
        /// </description></item>
        /// <item><description>The y-axis points along the thrust direction.</description></item>
        /// <item><description>The x-axis and z-axis are perpendicular to the thrust direction.
        /// </description></item>
        /// </list>
        /// </summary>
        [KRPCProperty]
        public ReferenceFrame ThrustReferenceFrame {
            get { return ReferenceFrame.Thrust (this); }
        }

        /// <summary>
        /// Whether the thruster is gimballed.
        /// </summary>
        [KRPCProperty]
        public bool Gimballed {
            get { return InternalGimbal != null; }
        }

        void CheckGimballed ()
        {
            if (!Gimballed)
                throw new InvalidOperationException ("The engine is not gimballed");
        }

        /// <summary>
        /// Position around which the gimbal pivots.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        [KRPCMethod]
        public Tuple3 GimbalPosition (ReferenceFrame referenceFrame)
        {
            CheckGimballed ();
            return referenceFrame.PositionFromWorldSpace (InternalGimbal.gimbalTransforms [transformIndex].position).ToTuple ();
        }

        /// <summary>
        /// The current gimbal angle in the pitch, roll and yaw axes, in degrees.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Tuple3 GimbalAngle {
            get {
                CheckGimballed ();
                return InternalGimbal.actuation.ToTuple ();
            }
        }

        /// <summary>
        /// Transform of the thrust vector in world space.
        /// </summary>
        internal Transform WorldTransform {
            get { return (InternalEngine != null ? InternalEngine.thrustTransforms : InternalRCS.thrusterTransforms) [transformIndex]; }
        }

        /// <summary>
        /// The direction of the thrust vector in world space.
        /// </summary>
        internal Vector3d WorldThrustDirection {
            get {
                var transform = WorldTransform;
                return (InternalRCS != null && !InternalRCS.useZaxis) ? -transform.up : -transform.forward;
            }
        }

        /// <summary>
        /// A direction perpendicular to <see cref="WorldThrustDirection"/>.
        /// </summary>
        internal Vector3d WorldThrustPerpendicularDirection {
            get { return WorldTransform.right; }
        }

        Quaternion savedRotation;

        /// <summary>
        /// Save the gimbal rotation and set it to its initial position. A thruster with no
        /// gimbal is always in its initial position.
        /// </summary>
        void StashGimbalRotation ()
        {
            if (!Gimballed)
                return;
            savedRotation = InternalGimbal.gimbalTransforms [transformIndex].localRotation;
            InternalGimbal.gimbalTransforms [transformIndex].localRotation = InternalGimbal.initRots [transformIndex];
        }

        /// <summary>
        /// Restore the previously saved gimbal rotation.
        /// </summary>
        void RestoreGimbalRotation ()
        {
            if (!Gimballed)
                return;
            InternalGimbal.gimbalTransforms [transformIndex].localRotation = savedRotation;
        }
    }
}
