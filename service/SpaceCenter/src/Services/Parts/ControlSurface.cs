using System;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using Tuple3 = System.Tuple<double, double, double>;
using TupleV3 = System.Tuple<Vector3d, Vector3d>;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// An aerodynamic control surface. Obtained by calling <see cref="Part.ControlSurface"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter", GameScene = GameScene.Flight)]
    public class ControlSurface : Equatable<ControlSurface>, IGameObjectState
    {
        ModuleRef controlSurfaceRef;

        internal static bool Is (Part part)
        {
            return Is (part.InternalPart);
        }

        internal static bool Is (global::Part part)
        {
            return part.HasModule<ModuleControlSurface> ();
        }

        internal ControlSurface (Part part)
        {
            Part = part;
            controlSurfaceRef = ModuleRef.ForType<ModuleControlSurface> (part.InternalPart);
            if (controlSurfaceRef.Find (part.InternalPart) == null)
                throw new ArgumentException ("Part does not have a ModuleControlSurface PartModule");
        }

        ModuleControlSurface InternalControlSurface {
            get { return (ModuleControlSurface)controlSurfaceRef.Get (Part.InternalPart); }
        }

        /// <summary>
        /// The state of the part carrying the control surface, or destroyed once that part
        /// loses the module.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return controlSurfaceRef.StateOn (Part); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (ControlSurface other)
        {
            return !ReferenceEquals (other, null) && Part == other.Part && controlSurfaceRef == other.controlSurfaceRef;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Part).And (controlSurfaceRef);
        }

        /// <summary>
        /// The part object for this control surface.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public Part Part { get; private set; }

        /// <summary>
        /// Whether the control surface has pitch control enabled.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public bool PitchEnabled {
            get { return !InternalControlSurface.ignorePitch; }
            set { InternalControlSurface.ignorePitch = !value; }
        }

        /// <summary>
        /// Whether the control surface has yaw control enabled.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public bool YawEnabled {
            get { return !InternalControlSurface.ignoreYaw; }
            set { InternalControlSurface.ignoreYaw = !value; }
        }

        /// <summary>
        /// Whether the control surface has roll control enabled.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public bool RollEnabled {
            get { return !InternalControlSurface.ignoreRoll; }
            set { InternalControlSurface.ignoreRoll = !value; }
        }

        /// <summary>
        /// The authority limiter for the control surface, which controls how far the
        /// control surface will move.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float AuthorityLimiter {
            get { return InternalControlSurface.authorityLimiter; }
            set { InternalControlSurface.Fields ["authorityLimiter"].SetValue (value, InternalControlSurface); }
        }

        /// <summary>
        /// Whether the control surface movement is inverted.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public bool Inverted {
            get { return InternalControlSurface.deployInvert; }
            set { InternalControlSurface.deployInvert = value; }
        }

        /// <summary>
        /// Whether the control surface has been fully deployed. Throws an exception if set
        /// while <see cref="DeflectionOverride"/> is enabled, which holds the surface deployed.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public bool Deployed {
            get { return InternalControlSurface.deploy; }
            set {
                var surface = InternalControlSurface;
                if (ActuatorControlAddon.GetControlSurfaceOverride (surface))
                    throw new InvalidOperationException (
                        "Control surface deflection is being overridden");
                surface.deploy = value;
            }
        }

        /// <summary>
        /// The deploy angle of the control surface, in degrees.
        /// </summary>
        /// <remarks>
        /// Applied when <see cref="Deployed"/> is true, and clamped to the range given by
        /// <see cref="MinDeployAngle"/> and <see cref="MaxDeployAngle"/>. While
        /// <see cref="DeflectionOverride"/> is enabled, <see cref="Deflection"/> drives the
        /// angle. A value set here takes effect when the override is released.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float DeployAngle {
            get { return ActuatorControlAddon.GetControlSurfaceDeployAngle (InternalControlSurface); }
            set {
                var surface = InternalControlSurface;
                var limits = surface.deployAngleLimits;
                ActuatorControlAddon.SetControlSurfaceDeployAngle (
                    surface, value.Clamp (limits.x, limits.y));
            }
        }

        /// <summary>
        /// The minimum <see cref="DeployAngle"/> of the control surface, in degrees.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float MinDeployAngle {
            get { return InternalControlSurface.deployAngleLimits.x; }
        }

        /// <summary>
        /// The maximum <see cref="DeployAngle"/> of the control surface, in degrees.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float MaxDeployAngle {
            get { return InternalControlSurface.deployAngleLimits.y; }
        }

        /// <summary>
        /// Whether the control surface deflection is being set directly, bypassing the vessel's
        /// normal flight control. When enabled, the surface holds the deflection set by
        /// <see cref="Deflection"/> instead of responding to pitch, yaw and roll control inputs.
        /// The prior state is restored when the override is released, when the
        /// controlling client disconnects, or when the vessel changes.
        /// </summary>
        [KRPCProperty]
        public bool DeflectionOverride {
            get { return ActuatorControlAddon.GetControlSurfaceOverride (InternalControlSurface); }
            set { ActuatorControlAddon.SetControlSurfaceOverride (InternalControlSurface, value); }
        }

        /// <summary>
        /// The deflection command applied when <see cref="DeflectionOverride"/> is enabled, as a
        /// value between -1 and 1, mapped onto the surface's deploy angle range.
        /// </summary>
        [KRPCProperty]
        public float Deflection {
            get { return ActuatorControlAddon.GetControlSurfaceDeflection (InternalControlSurface); }
            set { ActuatorControlAddon.SetControlSurfaceDeflection (InternalControlSurface, value); }
        }

        /// <summary>
        /// The current angle of the control surface from its neutral position, in degrees.
        /// Includes the <see cref="DeployAngle"/> while the surface is deployed.
        /// </summary>
        [KRPCProperty]
        public float DeflectionAngle {
            get { return StockAerodynamics.GetControlSurfaceDeflection (InternalControlSurface); }
        }

        /// <summary>
        /// The angle the control surface deflects by for a full control input, in degrees,
        /// before the <see cref="AuthorityLimiter"/> is applied.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float ControlRange {
            get { return InternalControlSurface.ctrlSurfaceRange; }
        }

        /// <summary>
        /// The rate the control surface deflects at, in degrees per second.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float ActuatorSpeed {
            get { return InternalControlSurface.actuatorSpeed; }
        }

        /// <summary>
        /// Surface area of the control surface in <unit>m^2</unit>.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float SurfaceArea {
            get { return InternalControlSurface.ctrlSurfaceArea; }
        }

        /// <summary>
        /// The available torque, in <unit>N.m</unit>, that can be produced by this control surface,
        /// in the positive and negative pitch, roll and yaw axes of the vessel. These axes
        /// correspond to the coordinate axes of the <see cref="Vessel.ReferenceFrame"/>.
        /// </summary>
        [KRPCProperty]
        public AxisRange AvailableTorque {
            get { return new AxisRange (AvailableTorqueVectors); }
        }

        internal TupleV3 AvailableTorqueVectors {
            get {
                double rollGain, rollTorque;
                return ComputeAvailableTorque (InternalControlSurface, out rollGain, out rollTorque);
            }
        }

        /// <summary>
        /// The available torque of a control surface, in N.m, with the positive torque
        /// non-negative and the negative torque non-positive, as in
        /// ITorqueProviderExtensions.Sum. Also the surface's roll
        /// gain, and its roll torque at full deflection, which a full roll input reaches only
        /// when the gain is at least one.
        /// </summary>
        internal static TupleV3 ComputeAvailableTorque (
            ModuleControlSurface surface, out double rollGain, out double rollTorque)
        {
            rollGain = RollGain (surface);
            TupleV3 torque;
            if (surface.displaceVelocity) {
                // A rotor blade takes its torque from the game's blade lift model
                torque = surface.GetPotentialTorque ();
                rollTorque = Math.Abs (torque.Item1.y);
            } else {
                torque = PotentialTorque (surface);
                rollTorque = Math.Abs (torque.Item1.y);
                var reach = Math.Min (1.0, rollGain);
                torque = new TupleV3 (
                    new Vector3d (torque.Item1.x, torque.Item1.y * reach, torque.Item1.z),
                    new Vector3d (torque.Item2.x, torque.Item2.y * reach, torque.Item2.z));
            }
            return new TupleV3 (
                new Vector3d (Math.Abs (torque.Item1.x), Math.Abs (torque.Item1.y), Math.Abs (torque.Item1.z)),
                new Vector3d (-Math.Abs (torque.Item2.x), -Math.Abs (torque.Item2.y), -Math.Abs (torque.Item2.z)));
        }

        /// <summary>
        /// The fraction of its range the surface deflects by per unit of roll input, before the
        /// game clamps the deflection to the range. The game scales the roll input by the
        /// surface's offset from the center of mass, in meters. An outboard surface reaches full
        /// deflection at part of full roll input, and an inboard one never does.
        /// </summary>
        static double RollGain (ModuleControlSurface surface)
        {
            if (surface.ignoreRoll)
                return 0;
            var baseTransform = StockAerodynamics.GetControlSurfaceBaseTransform (surface);
            if (baseTransform == null)
                return 1;
            // As ModuleControlSurface.FixedCtrlSurfaceUpdate
            var vessel = surface.vessel;
            var com = baseTransform.InverseTransformPoint (vessel.CurrentCoM);
            var offset = new UnityEngine.Vector3 (com.x, 0, com.z);
            var up = UnityEngine.Quaternion.Inverse (baseTransform.rotation) * vessel.ReferenceTransform.up;
            var tilt = Math.Abs (UnityEngine.Vector3.Dot (offset.normalized, up));
            return Math.Abs (offset.x * (1 - (tilt * 0.5 + 0.5)));
        }

        /// <summary>
        /// The torque of a full deflection each way, in N.m, in the vessel's axes.
        /// ModuleControlSurface.GetPotentialTorque scales each axis of this by the lever arm
        /// along that same axis, so we compute it from the lift the surface reports.
        /// GetPotentialLift applies the authority limiter and is zero out of the airstream.
        /// </summary>
        static TupleV3 PotentialTorque (ModuleControlSurface surface)
        {
            var part = surface.part;
            var rigidbody = part.Rigidbody;
            if (rigidbody == null)
                return new TupleV3 (Vector3d.zero, Vector3d.zero);
            var vessel = surface.vessel;
            var transform = vessel.ReferenceTransform;
            var arm = rigidbody.worldCenterOfMass - vessel.CurrentCoM;
            Vector3d pos = transform.InverseTransformDirection (UnityEngine.Vector3.Cross (arm, surface.GetPotentialLift (true)));
            Vector3d neg = transform.InverseTransformDirection (UnityEngine.Vector3.Cross (arm, surface.GetPotentialLift (false)));
            if (surface.ignorePitch)
                pos.x = neg.x = 0;
            if (surface.ignoreRoll)
                pos.y = neg.y = 0;
            if (surface.ignoreYaw)
                pos.z = neg.z = 0;
            return new TupleV3 (pos * 1000d, neg * 1000d);
        }
    }
}
