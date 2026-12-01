using System;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using Tuple3 = System.Tuple<double, double, double>;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The base class of landing legs and wheels.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public abstract class Undercarriage : DeployablePart, IGameObjectState
    {
        readonly ModuleRef wheelRef;
        readonly ModuleRef deploymentRef;
        readonly ModuleRef damageRef;
        readonly ModuleRef suspensionRef;

        /// <summary>
        /// Create the undercarriage of a part with a wheel module.
        /// </summary>
        protected Undercarriage (Part part) : base (part)
        {
            var internalPart = part.InternalPart;
            wheelRef = ModuleRef.ForType<ModuleWheelBase> (internalPart);
            deploymentRef = ModuleRef.ForType<ModuleWheels.ModuleWheelDeployment> (internalPart);
            damageRef = ModuleRef.ForType<ModuleWheels.ModuleWheelDamage> (internalPart);
            suspensionRef = ModuleRef.ForType<ModuleWheels.ModuleWheelSuspension> (internalPart);
        }

        /// <summary>
        /// The part's wheel module.
        /// </summary>
        protected ModuleWheelBase InternalWheel {
            get { return (ModuleWheelBase)wheelRef.Get (Part.InternalPart); }
        }

        ModuleWheels.ModuleWheelDeployment InternalDeployment {
            get { return (ModuleWheels.ModuleWheelDeployment)deploymentRef.Find (Part.InternalPart); }
        }

        /// <summary>
        /// The part's damage module, or null if it is not breakable.
        /// </summary>
        protected ModuleWheels.ModuleWheelDamage InternalDamage {
            get { return (ModuleWheels.ModuleWheelDamage)damageRef.Find (Part.InternalPart); }
        }

        /// <summary>
        /// The part's damage module. Throws an exception if it is not breakable.
        /// </summary>
        protected ModuleWheels.ModuleWheelDamage CheckedDamage {
            get {
                var damage = InternalDamage;
                if (damage == null)
                    throw new InvalidOperationException ("The part is not breakable");
                return damage;
            }
        }

        ModuleWheels.ModuleWheelSuspension InternalSuspension {
            get { return (ModuleWheels.ModuleWheelSuspension)suspensionRef.Find (Part.InternalPart); }
        }

        void CheckSuspension ()
        {
            if (InternalSuspension == null)
                throw new InvalidOperationException ("The part does not have suspension");
        }

        /// <summary>
        /// The state of the part carrying the wheel module, or destroyed once that part loses
        /// the module.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return wheelRef.StateOn (Part); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (DeployablePart other)
        {
            var undercarriage = other as Undercarriage;
            return !ReferenceEquals (undercarriage, null) && Part == undercarriage.Part && wheelRef == undercarriage.wheelRef;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Part).And (wheelRef);
        }

        /// <inheritdoc />
        protected override bool CanDeploy {
            get { return InternalDeployment != null; }
        }

        /// <inheritdoc />
        protected override DeployableState DeploymentState {
            get { return InternalDeployment.ToDeployableState (InternalDamage); }
        }

        /// <inheritdoc />
        protected override void Deploy (bool value)
        {
            InternalDeployment.ActionToggle (new KSPActionParam (0, value ? KSPActionType.Activate : KSPActionType.Deactivate));
        }

        /// <summary>
        /// Whether the part is touching the ground.
        /// </summary>
        [KRPCProperty]
        public bool Grounded {
            get { return InternalWheel.isGrounded; }
        }

        /// <summary>
        /// Whether the part has suspension.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public bool HasSuspension {
            get { return InternalSuspension != null; }
        }

        /// <summary>
        /// Suspension spring strength, as set in the editor.
        /// Throws an exception if the part has no suspension.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float SuspensionSpringStrength {
            get {
                CheckSuspension ();
                return InternalSuspension.springTweakable;
            }
        }

        /// <summary>
        /// Suspension damper strength, as set in the editor.
        /// Throws an exception if the part has no suspension.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float SuspensionDamperStrength {
            get {
                CheckSuspension ();
                return InternalSuspension.damperTweakable;
            }
        }

        /// <summary>
        /// The spring constant of the suspension, in <unit>kN/m</unit>, or <c>null</c> while
        /// the part is not grounded.
        /// Throws an exception if the part has no suspension.
        /// </summary>
        /// <remarks>
        /// The game updates it while the part is grounded, from
        /// <see cref="SuspensionSpringStrength"/>, the vessel's mass, the part's compression and
        /// the local gravity.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float? SuspensionSpring {
            get {
                CheckSuspension ();
                return WheelPhysics.Spring (InternalWheel);
            }
        }

        /// <summary>
        /// The damping constant of the suspension, in <unit>kN.s/m</unit>, or <c>null</c>
        /// while the part is not grounded.
        /// Throws an exception if the part has no suspension.
        /// </summary>
        /// <remarks>
        /// The game updates it while the part is grounded, from
        /// <see cref="SuspensionDamperStrength"/> and <see cref="SuspensionSpring"/>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float? SuspensionDamper {
            get {
                CheckSuspension ();
                return WheelPhysics.Damper (InternalWheel);
            }
        }

        /// <summary>
        /// The travel of the suspension, in meters.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float SuspensionTravel {
            get { return WheelPhysics.Collider (InternalWheel).suspensionDistance; }
        }

        /// <summary>
        /// The force pressing the part into the ground, in <unit>kN</unit>.
        /// </summary>
        /// <remarks>
        /// The game raises the load of a grounded landing leg to at least 10 kN, and of a
        /// grounded wheel to at least 0.5 kN, or 10 kN with the old friction model.
        /// <see cref="ImpactTolerance"/> applies to the rise in this value.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float Load {
            get { return WheelPhysics.Load (InternalWheel); }
        }

        /// <summary>
        /// The rise in <see cref="Load"/> over one physics tick that breaks the part, in
        /// <unit>kN</unit>.
        /// Throws an exception if the part is not breakable.
        /// </summary>
        /// <remarks>
        /// The game scales the rise by the local gravity divided by standard gravity before
        /// comparing it with this tolerance.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float ImpactTolerance {
            get { return CheckedDamage.impactTolerance; }
        }

        /// <summary>
        /// The multiple of <see cref="ImpactTolerance"/> that destroys the part, in place of
        /// breaking it.
        /// Throws an exception if the part is not breakable.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float ExplodeMultiplier {
            get { return CheckedDamage.explodeMultiplier; }
        }

        /// <summary>
        /// The position of the bottom of the part, in the given reference frame. While the
        /// part is grounded, this is where it touches the ground.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Tuple3 ContactPosition (ReferenceFrame referenceFrame)
        {
            if (ReferenceEquals (referenceFrame, null))
                throw new ArgumentNullException (nameof (referenceFrame));
            return referenceFrame.PositionFromWorldSpace (WheelPhysics.ContactPosition (InternalWheel)).ToTuple ();
        }
    }
}
