using System;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// A propellant for an engine. Obtains by calling <see cref="Engine.Propellants"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public class Propellant : Equatable<Propellant>, IGameObjectState
    {
        readonly int resourceId;
        readonly Part part;

        internal Propellant (global::Propellant propellantResource, Part enginePart)
        {
            resourceId = propellantResource.id;
            part = enginePart;
        }

        /// <summary>
        /// The state of the part this belongs to.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return part.GameObjectState; }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Propellant other)
        {
            return !ReferenceEquals (other, null) && part == other.part && resourceId == other.resourceId;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (part).And (resourceId);
        }

        /// <summary>
        /// The KSP part.
        /// </summary>
        public global::Part InternalPart {
            get { return part.InternalPart; }
        }

        /// <summary>
        /// The KSP propellant.
        /// </summary>
        public global::Propellant InternalPropellant {
            get {
                foreach (var engineModule in InternalPart.GetComponents<ModuleEngines> ()) {
                    var propellant = engineModule.propellants.Find (p => p.id == resourceId);
                    if (propellant != null)
                        return propellant;
                }
                throw new InvalidOperationException ("Propellant not found in any engine module");
            }
        }

        // The propellant, with its totals over the resources it can reach brought up to date
        global::Propellant ConnectedPropellant {
            get {
                var propellant = InternalPropellant;
                propellant.UpdateConnectedResources (InternalPart);
                return propellant;
            }
        }

        /// <summary>
        /// The name of the propellant.
        /// </summary>
        [KRPCProperty]
        public string Name {
            get { return InternalPropellant.name; }
        }

        /// <summary>
        /// The current amount of propellant consumed in the current physics update.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double CurrentAmount {
            get
            { return InternalPropellant.currentAmount; }
        }

        /// <summary>
        /// The required amount of propellant for the current physics update.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double CurrentRequirement {
            get
            { return InternalPropellant.currentRequirement; }
        }

        /// <summary>
        /// The total amount of the underlying resource currently reachable given
        /// resource flow rules.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double TotalResourceAvailable {
            get { return ConnectedPropellant.totalResourceAvailable; }
        }

        /// <summary>
        /// The total vehicle capacity for the underlying propellant resource,
        /// restricted by resource flow rules.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double TotalResourceCapacity {
            get { return ConnectedPropellant.totalResourceCapacity; }
        }

        /// <summary>
        /// If this propellant should be ignored when calculating required mass flow
        /// given specific impulse.
        /// </summary>
        [KRPCProperty]
        public bool IgnoreForIsp {
            get
            { return InternalPropellant.ignoreForIsp; }
        }

        /// <summary>
        /// If this propellant should be ignored for thrust curve calculations.
        /// </summary>
        [KRPCProperty]
        public bool IgnoreForThrustCurve {
            get
            { return InternalPropellant.ignoreForThrustCurve; }
        }

        /// <summary>
        /// If this propellant has a stack gauge or not.
        /// </summary>
        [KRPCProperty]
        public bool DrawStackGauge {
            get
            { return InternalPropellant.drawStackGauge; }
        }

        /// <summary>
        /// If this propellant is deprived.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool IsDeprived {
            get
            { return InternalPropellant.isDeprived; }
        }

        /// <summary>
        /// The propellant ratio.
        /// </summary>
        [KRPCProperty]
        public float Ratio {
            get
            { return InternalPropellant.ratio; }
        }
    }
}
