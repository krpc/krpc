using System;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using UnityEngine;
using Tuple3 = System.Tuple<double, double, double>;
using Tuple4 = System.Tuple<double, double, double, double>;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// A docking port. Obtained by calling <see cref="Part.DockingPort"/>
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public class DockingPort : Equatable<DockingPort>, IGameObjectState
    {
        ModuleRef portRef;
        ModuleRef shieldRef;

        internal static bool Is (Part part)
        {
            return part.InternalPart.HasModule<ModuleDockingNode> ();
        }

        internal DockingPort (Part part)
        {
            Part = part;
            var internalPart = part.InternalPart;
            portRef = ModuleRef.ForType<ModuleDockingNode> (internalPart);
            shieldRef = ModuleRef.ForType<ModuleAnimateGeneric> (internalPart);
            if (portRef.Find (internalPart) == null)
                throw new ArgumentException ("Part is not a docking port");
        }

        ModuleAnimateGeneric InternalShield {
            get { return (ModuleAnimateGeneric)shieldRef.Find (Part.InternalPart); }
        }

        /// <summary>
        /// The state of the part carrying the docking port, or destroyed once that part
        /// loses the module.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return portRef.StateOn (Part); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (DockingPort other)
        {
            return
            !ReferenceEquals (other, null) &&
            Part == other.Part &&
            portRef == other.portRef &&
            shieldRef == other.shieldRef;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Part).And (portRef).And (shieldRef);
        }

        /// <summary>
        /// The KSP docking node object.
        /// </summary>
        public ModuleDockingNode InternalPort {
            get { return (ModuleDockingNode)portRef.Get (Part.InternalPart); }
        }

        /// <summary>
        /// The part object for this docking port.
        /// </summary>
        [KRPCProperty]
        public Part Part { get; private set; }

        /// <summary>
        /// The current state of the docking port.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public DockingPortState State {
            get {
                // Get the state of this docking port
                var state = IndividualState (InternalPort);
                // Get the part and port docked to this docking port, if any
                var dockedPart = GetDockedPart;
                var dockedPort = dockedPart != null ? dockedPart.Module<ModuleDockingNode> () : null;

                if (state == DockingPortState.Docked) {
                    // If this docking port is "Docked" to another docking port, and that docking port is also "Docked", we are docked
                    if (dockedPort != null && IndividualState (dockedPort) == DockingPortState.Docked)
                        return DockingPortState.Docked;
                    // If this docking port is "Docked" and connected to a non-docking port part, we are docked
                    if (dockedPart != null)
                        return DockingPortState.Docked;
                    // Otherwise, this docking port is actually "Docking"
                    return DockingPortState.Docking;
                }
                // This docking port is not "Docked", but check if it is connected to another docking port
                // If it is, this docking port is "Docking"
                return dockedPort != null ? DockingPortState.Docking : state;
            }
        }

        /// <summary>
        /// The part that this docking port is docked to. Returns <c>null</c> if this
        /// docking port is not docked to anything.
        /// </summary>
        [KRPCProperty (Nullable = true, GameScene = GameScene.Flight)]
        public Part DockedPart {
            get {
                var dockedPart = GetDockedPart;
                return dockedPart != null ? new Part (dockedPart) : null;
            }
        }

        /// <summary>
        /// Undocks the docking port and returns the new <see cref="Vessel" /> that is created.
        /// This method can be called for either docking port in a docked pair.
        /// Throws an exception if the docking port is not docked to anything.
        /// </summary>
        /// <remarks>
        /// When called, the active vessel may change. It is therefore possible that,
        /// after calling this function, the object(s) returned by previous call(s) to
        /// <see cref="SpaceCenter.ActiveVessel"/> no longer refer to the active vessel.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Operation<Vessel> Undock ()
        {
            // Error if we're not docked
            if (State != DockingPortState.Docked)
                throw new InvalidOperationException ("The docking port is not docked");

            var dockedPart = GetDockedPart;
            var dockedPort = dockedPart != null ? dockedPart.Module<ModuleDockingNode> () : null;
            var preVesselIds = FlightGlobals.Vessels.Select (v => v.id).ToList ();

            // Try decoupling or undocking this part, and then the port we are docked to, if any.
            // Decouple detaches a port that was attached in the editor, Undock separates two ports
            // that docked in flight; a given port only ever offers one of them.
            if (InternalPort.InvokeEvent ("Decouple") || InternalPort.InvokeEvent ("Undock") ||
                (dockedPort != null && (dockedPort.InvokeEvent ("Decouple") || dockedPort.InvokeEvent ("Undock")))) {
                return Operation.Of<Vessel> (
                    PartSeparation.NewVessel (Part, preVesselIds, () => State != DockingPortState.Docked));
            }

            // Failed to undock
            throw new InvalidOperationException ("Failed to undock, a suitable event to trigger was not found");
        }

        /// <summary>
        /// The distance a docking port must move away when it undocks before it
        /// becomes ready to dock with another port, in meters.
        /// </summary>
        [KRPCProperty]
        public float ReengageDistance {
            get { return InternalPort.minDistanceToReEngage; }
        }

        /// <summary>
        /// Whether the docking port has a shield.
        /// </summary>
        [KRPCProperty]
        public bool HasShield {
            get { return InternalShield != null; }
        }

        /// <summary>
        /// The state of the docking ports shield, if it has one.
        ///
        /// Returns <c>true</c> if the docking port has a shield, and the shield is
        /// closed. Otherwise returns <c>false</c>. When set to <c>true</c>, the shield is
        /// closed, and when set to <c>false</c> the shield is opened. If the docking
        /// port does not have a shield, setting this attribute has no effect.
        /// </summary>
        [KRPCProperty]
        public bool Shielded {
            get {
                var shield = InternalShield;
                if (shield == null)
                    return false;
                if (Part.InternalPart.vessel != null)
                    return State == DockingPortState.Shielded;
                // A port in the editor has no vessel to give it a state. Its shield is closed
                // at the start of its animation
                return shield.aniState != ModuleAnimateGeneric.animationStates.MOVING && shield.animTime < 1f;
            }
            set {
                // Don't do anything if there is no shield, or it is moving
                var shield = InternalShield;
                if (shield == null || shield.aniState == ModuleAnimateGeneric.animationStates.MOVING)
                    return;
                // Don't do anything if the port is docked or docking. A port in the editor has
                // no vessel, and is never docked
                if (Part.InternalPart.vessel != null) {
                    var state = State;
                    if (state != DockingPortState.Shielded && state != DockingPortState.Ready)
                        return;
                }
                // A single event toggles the shield open or closed. It is looked up by id,
                // the name of the method implementing it, which the game does not translate,
                // unlike the display name shown on the button
                if (value != Shielded)
                    shield.Events ["Toggle"].Invoke ();
            }
        }

        /// <summary>
        /// Whether the docking port can be commanded to rotate while docked.
        /// </summary>
        [KRPCProperty]
        public bool CanRotate
        {
            get { return InternalPort.canRotate; }
        }

        /// <summary>
        /// Maximum rotation angle in degrees.
        /// </summary>
        [KRPCProperty]
        public float MaximumRotation
        {
            get { return InternalPort.hardMinMaxLimits.y; }
        }

        /// <summary>
        /// Minimum rotation angle in degrees.
        /// </summary>
        [KRPCProperty]
        public float MinimumRotation
        {
            get { return InternalPort.hardMinMaxLimits.x; }
        }

        /// <summary>
        /// Rotation target angle in degrees.
        /// </summary>
        [KRPCProperty]
        public float RotationTarget
        {
            get { return InternalPort.targetAngle; }
            set { InternalPort.targetAngle = value; }
        }

        /// <summary>
        /// Lock rotation. When locked, allows auto-strut to work across the joint.
        /// </summary>
        [KRPCProperty]
        public bool RotationLocked
        {
            get { return InternalPort.nodeIsLocked; }
            set { InternalPort.Fields ["nodeIsLocked"].SetValue (value, InternalPort); }
        }

        /// <summary>
        /// The position of the docking port, in the given reference frame.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        [KRPCMethod]
        public Tuple3 Position (ReferenceFrame referenceFrame)
        {
            return referenceFrame.PositionFromWorldSpace (InternalPort.nodeTransform.position).ToTuple ();
        }

        /// <summary>
        /// The direction that docking port points in, in the given reference frame.
        /// </summary>
        /// <returns>The direction as a unit vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// direction is in.</param>
        [KRPCMethod]
        public Tuple3 Direction (ReferenceFrame referenceFrame)
        {
            return referenceFrame.DirectionFromWorldSpace (InternalPort.nodeTransform.forward).ToTuple ();
        }

        /// <summary>
        /// The rotation of the docking port, in the given reference frame.
        /// </summary>
        /// <returns>The rotation as a quaternion of the form <c>(x, y, z, w)</c>.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// rotation is in.</param>
        [KRPCMethod]
        public Tuple4 Rotation (ReferenceFrame referenceFrame)
        {
            return referenceFrame.RotationFromWorldSpace (InternalPort.nodeTransform.rotation * Quaternion.Euler (90, 0, 0)).ToTuple ();
        }

        /// <summary>
        /// The reference frame that is fixed relative to this docking port, and
        /// oriented with the port.
        /// <list type="bullet">
        /// <item><description>The origin is at the position of the docking port.
        /// </description></item>
        /// <item><description>The axes rotate with the docking port.</description></item>
        /// <item><description>The x-axis points out to the right side of the docking port.
        /// </description></item>
        /// <item><description>The y-axis points in the direction the docking port is facing.
        /// </description></item>
        /// <item><description>The z-axis points out of the bottom off the docking port.
        /// </description></item>
        /// </list>
        /// </summary>
        /// <remarks>
        /// This reference frame is not necessarily equivalent to the reference frame
        /// for the part, returned by <see cref="Part.ReferenceFrame"/>.
        /// </remarks>
        [KRPCProperty]
        public ReferenceFrame ReferenceFrame {
            get { return ReferenceFrame.Object (InternalPort); }
        }

        /// <summary>
        /// Gets the part docked to this port, if any. Returns null if there is nothing docked.
        /// </summary>
        global::Part GetDockedPart {
            get {
                var part = Part.InternalPart;
                if (InternalPort.state == "PreAttached") {
                    // If the port is "PreAttached" (docked from the VAB/SPH) find the connected part
                    // If the docking port points at an axially connected child part, return it
                    var child = part.children.SingleOrDefault (p => p.attachMode == AttachModes.STACK);
                    if (child != null && PointsTowards (child))
                        return child;
                    // If the docking port points at an axially connected parent part, return it
                    var parent = part.attachMode == AttachModes.STACK ? part.parent : null;
                    if (parent != null && PointsTowards (parent))
                        return parent;
                    throw new InvalidOperationException ("Docking port is 'PreAttached' but is not docked to any parts");
                }
                // Find the port that is "Docked" to this port, if any
                return part.vessel [InternalPort.dockedPartUId];
            }
        }

        /// <summary>
        /// Returns true if this docking port points towards the given part
        /// </summary>
        bool PointsTowards (global::Part otherPart)
        {
            return Vector3d.Dot (InternalPort.nodeTransform.forward, otherPart.transform.position - InternalPort.transform.position) > 0;
        }

        /// <summary>
        /// Gets the state of a docking port. Does not consider the state of
        /// an attached docking port.
        /// </summary>
        static DockingPortState IndividualState (ModuleDockingNode node)
        {
            // These are the names of the port's finite state machine states, which the game
            // does not translate, unlike the status text shown in the right-click menu.
            var state = node.state;
            if (state == "Ready")
                return DockingPortState.Ready;
            if (state.StartsWith ("Docked", StringComparison.Ordinal) || state == "PreAttached")
                return DockingPortState.Docked;
            if (state.Contains ("Acquire"))
                return DockingPortState.Docking;
            if (state == "Disengage")
                return DockingPortState.Undocking;
            if (state == "Disabled") {
                var shieldModule = node.part.Module<ModuleAnimateGeneric> ();
                if (shieldModule == null)
                    throw new InvalidOperationException ("Docking port state is '" + node.state + "', but it does not have a shield!");
                return shieldModule.aniState == ModuleAnimateGeneric.animationStates.MOVING
                    ? DockingPortState.Moving : DockingPortState.Shielded;
            }
            throw new ArgumentException ("Unknown docking port state '" + node.state + "'");
        }

    }
}
