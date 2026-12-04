using System;
using System.Collections.Generic;
using System.Linq;
using CompoundParts;
using KRPC.Mods;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Service.StdLib;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.SpaceCenter.ExternalAPI;
using KRPC.Utils;
using UnityEngine;
using Tuple3 = System.Tuple<double, double, double>;
using Tuple4 = System.Tuple<double, double, double, double>;
using TupleV3 = System.Tuple<Vector3d, Vector3d>;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// Represents an individual part. Vessels are made up of multiple parts.
    /// Instances of this class can be obtained by several methods in <see cref="Parts"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public class Part : Equatable<Part>, IGameObjectState
    {
        readonly PartId partId;
        CachedObject<global::Part> cache;

        /// <summary>
        /// Create a part object for the given KSP part
        /// </summary>
        public Part (global::Part part)
        {
            partId = new PartId (part);
        }

        /// <summary>
        /// Create a part object for the part in flight with the given flight identifier,
        /// which the game need not currently have.
        /// </summary>
        internal Part (uint flightId)
        {
            partId = new PartId (flightId);
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Part other)
        {
            return !ReferenceEquals (other, null) && partId == other.partId;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return partId.GetHashCode ();
        }

        /// <summary>
        /// The KSP part. Looked up by identifier whenever the last part looked up is gone,
        /// so the object keeps working across a reload that destroys the part and
        /// recreates it.
        /// </summary>
        public global::Part InternalPart {
            get {
                var part = cache.Get ();
                if (part != null)
                    return part;
                part = partId.Resolve ();
                cache.Set (part);
                return part;
            }
        }

        /// <summary>
        /// The state of the part.
        /// </summary>
        /// <remarks>
        /// A part looked up in this game state and still there is the part, so there is
        /// nothing to search for. That is what makes this affordable to a caller that asks
        /// on every update, such as a force being applied or a resource being transferred.
        /// It holds in flight only: a part in an editor belongs to the vessel it was taken
        /// from, and one of a vessel the editor has loaded over is gone however alive the
        /// game object it was is.
        /// </remarks>
        public GameObjectState GameObjectState {
            get {
                if (!partId.InEditor && cache.Get () != null)
                    return GameObjectState.Live;
                return partId.GameObjectState;
            }
        }

        /// <summary>
        /// Internal name of the part, as used in
        /// <a href="https://wiki.kerbalspaceprogram.com/wiki/CFG_File_Documentation">part cfg files</a>.
        /// For example "Mark1-2Pod".
        /// </summary>
        [KRPCProperty]
        public string Name {
            get { return InternalPart.partInfo.name; }
        }

        /// <summary>
        /// Title of the part, as shown when the part is right clicked in-game. For example "Mk1-2 Command Pod".
        /// </summary>
        [KRPCProperty]
        public string Title {
            get { return InternalPart.partInfo.title; }
        }

        /// <summary>
        /// The static configuration of the part, as found in its
        /// <a href="https://wiki.kerbalspaceprogram.com/wiki/CFG_File_Documentation">part cfg file</a>.
        /// This provides access to data that is not exposed elsewhere, such as the
        /// configuration of the part's modules. Returns <c>null</c> if the part has no
        /// associated configuration node.
        /// </summary>
        [KRPCProperty]
        public ConfigNode Config {
            get {
                var info = InternalPart.partInfo;
                if (info == null || info.partConfig == null)
                    return null;
                return new ConfigNode (info.partConfig);
            }
        }

        /// <summary>
        /// The name tag for the part. Can be set to a custom string using the
        /// in-game user interface. Throws an exception if no name tag part module is installed.
        /// </summary>
        /// <remarks>
        /// Requires KSPCommunityPartModules 0.5 or later, or kOS, which share one name tag.
        /// </remarks>
        [KRPCProperty]
        [RequiresMod (typeof (KSPCommunityPartModules))]
        [RequiresMod (typeof (KOS))]
        public string Tag {
            get { return NameTag.Get (TagModule); }
            set { NameTag.Set (TagModule, value); }
        }

        PartModule TagModule {
            get {
                var module = NameTag.Module (InternalPart);
                if (module == null)
                    throw new InvalidOperationException (
                        "Part has no name tag module. Install KSPCommunityPartModules 0.5 or later, or kOS.");
                return module;
            }
        }

        /// <summary>
        /// The asset URL for the part's flag.
        /// </summary>
        [KRPCProperty]
        public string FlagURL
        {
            get { return InternalPart.flagURL; }
            set { InternalPart.flagURL = value; }
        }

        /// <summary>
        /// Whether the part is highlighted.
        /// </summary>
        /// <remarks>
        /// The highlighting is removed when the client that enabled it disconnects.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Highlighted {
            get { return InternalPart.HighlightActive; }
            set {
                var part = InternalPart;
                if (value)
                    PartHighlightAddon.Add (part);
                else
                    PartHighlightAddon.Remove (part);
            }
        }

        /// <summary>
        /// The color used to highlight the part.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public ColorRGB HighlightColor {
            get { return InternalPart.highlightColor.ToColorRGB (); }
            set { InternalPart.highlightColor = value.ToColor (); }
        }

        /// <summary>
        /// The cost of the part with its resources full, in units of funds.
        /// </summary>
        [KRPCProperty]
        public double Cost {
            get {
                var cost = InternalPart.partInfo.cost;
                return cost + InternalPart.GetModuleCosts (cost, ModifierStagingSituation.CURRENT);
            }
        }

        /// <summary>
        /// The vessel that contains this part.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Vessel Vessel {
            get { return new Vessel (InternalPart.vessel); }
        }

        bool HasParent {
            get { return InternalPart.parent != null; }
        }

        /// <summary>
        /// The parts parent. Returns <c>null</c> if the part does not have a parent.
        /// This, in combination with <see cref="Children"/>, can be used to traverse the vessels
        /// parts tree.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Part Parent {
            get { return HasParent ? new Part (InternalPart.parent) : null; }
        }

        /// <summary>
        /// The parts children. Returns an empty list if the part has no children.
        /// This, in combination with <see cref="Parent"/>, can be used to traverse the vessels
        /// parts tree.
        /// </summary>
        [KRPCProperty]
        public IList<Part> Children {
            get { return InternalPart.children.Select (p => new Part (p)).ToList (); }
        }

        /// <summary>
        /// Whether the part is axially attached to its parent, i.e. on the top
        /// or bottom of its parent. If the part has no parent, returns <c>false</c>.
        /// </summary>
        [KRPCProperty]
        public bool AxiallyAttached {
            get { return HasParent && InternalPart.attachMode == AttachModes.STACK; }
        }

        /// <summary>
        /// Whether the part is radially attached to its parent, i.e. on the side of its parent.
        /// If the part has no parent, returns <c>false</c>.
        /// </summary>
        [KRPCProperty]
        public bool RadiallyAttached {
            get { return HasParent && InternalPart.attachMode == AttachModes.SRF_ATTACH; }
        }

        /// <summary>
        /// The stage in which this part will be activated. Returns -1 if the part is not
        /// activated by staging.
        /// </summary>
        [KRPCProperty]
        public int Stage {
            get {
                var part = InternalPart;
                return part.hasStagingIcon ? part.inverseStage : -1;
            }
        }

        /// <summary>
        /// The stage in which this part will be decoupled. Returns -1 if the part is never
        /// decoupled from the vessel.
        /// </summary>
        [KRPCProperty]
        public int DecoupleStage {
            get { return InternalPart.DecoupledAt (); }
        }

        /// <summary>
        /// Whether the part is
        /// <a href="https://wiki.kerbalspaceprogram.com/wiki/Massless_part">massless</a>.
        /// </summary>
        [KRPCProperty]
        public bool Massless {
            get { return InternalPart.IsMassless (); }
        }

        /// <summary>
        /// The current mass of the part, including resources it contains, in kilograms.
        /// Returns zero if the part is massless.
        /// </summary>
        [KRPCProperty]
        public double Mass {
            get { return InternalPart.WetMass (); }
        }

        /// <summary>
        /// The mass of the part, not including any resources it contains, in kilograms.
        /// Returns zero if the part is massless.
        /// </summary>
        [KRPCProperty]
        public double DryMass {
            get { return InternalPart.DryMass (); }
        }

        /// <summary>
        /// Whether the part is shielded from the exterior of the vessel, for example by a fairing.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Shielded {
            get { return InternalPart.ShieldedFromAirstream; }
        }

        /// <summary>
        /// The dynamic pressure acting on the part, in Pascals.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float DynamicPressure {
            get { return (float)InternalPart.dynamicPressurekPa * 1000f; }
        }

        /// <summary>
        /// The static pressure acting on the part, in Pascals. Below the waterline this
        /// includes the pressure of the water.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float StaticPressure {
            get { return (float)(InternalPart.staticPressureAtm * 101325d); }
        }

        /// <summary>
        /// The volume of water the part displaces when fully submerged, in <unit>m^3</unit>.
        /// </summary>
        /// <remarks>
        /// See <see cref="DisplacedVolume"/> for the volume it is displacing now.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public double Displacement {
            get { return StockBuoyancy.Displacement (InternalPart); }
        }

        /// <summary>
        /// The multiplier applied to the buoyant force on the part. One for most parts.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float BuoyancyMultiplier {
            get { return InternalPart.buoyancy; }
        }

        /// <summary>
        /// The buoyant force on the part when fully submerged in a fluid of the given
        /// density, in Newtons.
        /// </summary>
        /// <param name="density">The density of the fluid, in <unit>kg/m^3</unit>.</param>
        /// <param name="gravity">The acceleration due to gravity, in <unit>m/s^2</unit>.</param>
        /// <remarks>
        /// Applies <see cref="SpaceCenter.BuoyancyScalar"/> and
        /// <see cref="BuoyancyMultiplier"/>, so the result is what the game would do to the
        /// part rather than what
        /// <a href="https://en.wikipedia.org/wiki/Archimedes%27_principle">Archimedes'
        /// principle</a> alone gives.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public double BuoyantForceAt (double density, double gravity)
        {
            return StockBuoyancy.BuoyantForceAt (InternalPart, density * 0.001d, gravity) * 1000d;
        }

        /// <summary>
        /// Whether the part is in contact with water.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Splashed {
            get {
                var buoyancy = Buoyancy;
                return buoyancy != null && buoyancy.splashed;
            }
        }

        /// <summary>
        /// The fraction of the part below the waterline, between 0 and 1.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double SubmergedPortion {
            get { return Buoyancy == null ? 0d : InternalPart.submergedPortion; }
        }

        /// <summary>
        /// The volume of water the part is displacing, in <unit>m^3</unit>.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double DisplacedVolume {
            get { return Displacement * SubmergedPortion; }
        }

        /// <summary>
        /// The depth of the part below the waterline, in meters, measured at
        /// <see cref="CenterOfDisplacement"/>. Negative above the waterline. Returns zero
        /// if the body the vessel is at has no ocean.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double Depth {
            get { return Buoyancy == null ? 0d : InternalPart.depth; }
        }

        /// <summary>
        /// The depth of the shallowest point of the part below the waterline, in meters.
        /// Returns zero if the body the vessel is at has no ocean.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double MinDepth {
            get { return Buoyancy == null ? 0d : InternalPart.minDepth; }
        }

        /// <summary>
        /// The depth of the deepest point of the part below the waterline, in meters.
        /// Returns zero if the body the vessel is at has no ocean.
        /// </summary>
        /// <remarks>
        /// The game ramps the buoyant force in over the first fraction of a meter of this
        /// depth.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double MaxDepth {
            get { return Buoyancy == null ? 0d : InternalPart.maxDepth; }
        }

        /// <summary>
        /// The dynamic pressure of the water acting on the part, in Pascals.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float SubmergedDynamicPressure {
            get {
                if (Buoyancy == null)
                    return 0f;
                return (float)InternalPart.submergedDynamicPressurekPa * 1000f;
            }
        }

        /// <summary>
        /// The multiplier applied to the drag on the part while it is submerged.
        /// </summary>
        /// <remarks>
        /// The game sets this high on splashdown and eases it down as the part moves through
        /// the water. It climbs back once the part slows to a crawl, so a hull under way
        /// reads lower than one lying still.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double SubmergedDragMultiplier {
            get { return Buoyancy == null ? 0d : InternalPart.submergedDragScalar; }
        }

        /// <summary>
        /// The multiplier applied to the lift on the part while it is submerged.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double SubmergedLiftMultiplier {
            get { return Buoyancy == null ? 0d : InternalPart.submergedLiftScalar; }
        }

        /// <summary>
        /// The multiplier applied to the angular drag on the part while it is submerged.
        /// </summary>
        /// <remarks>
        /// Part of the part's configuration rather than a live readout, so it reads the same
        /// in the editor and at a body with no ocean.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float WaterAngularDragMultiplier {
            get { return InternalPart.waterAngularDragMultiplier; }
        }

        /// <summary>
        /// The game's buoyancy state for the part, or <c>null</c> when the body the vessel
        /// is at has no ocean.
        /// </summary>
        PartBuoyancy Buoyancy {
            get {
                var part = InternalPart;
                return StockBuoyancy.HasOcean (part) ? part.partBuoyancy : null;
            }
        }

        /// <summary>
        /// The crash tolerance of the part, in <unit>m/s</unit>.
        /// </summary>
        [KRPCProperty]
        public double ImpactTolerance {
            get { return InternalPart.crashTolerance; }
        }

        /// <summary>
        /// The breaking force of the part's attachments, in <unit>kN</unit>.
        /// </summary>
        /// <remarks>
        /// The joint to the parent part takes the lower breaking force of the two parts,
        /// scaled by the size of the attachment node. See <see cref="JointBreakForce"/>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float BreakingForce {
            get { return InternalPart.breakingForce; }
        }

        /// <summary>
        /// The breaking torque of the part's attachments, in <unit>kN.m</unit>.
        /// </summary>
        /// <remarks>
        /// The joint to the parent part takes the lower breaking torque of the two parts,
        /// scaled by the size of the attachment node. See <see cref="JointBreakTorque"/>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public float BreakingTorque {
            get { return InternalPart.breakingTorque; }
        }

        IList<ConfigurableJoint> Joints {
            get {
                var joint = InternalPart.attachJoint;
                if (joint == null || joint.joints == null || joint.joints.Count == 0)
                    throw new InvalidOperationException ("Part has no joint to its parent");
                return joint.joints;
            }
        }

        /// <summary>
        /// The force that breaks the joint to the parent part, in <unit>kN</unit>.
        /// Throws an exception if the part has no joint to its parent part.
        /// </summary>
        /// <remarks>
        /// The sum over the joint's physics joints. It is infinite for a short time after
        /// the vessel loads, such as just after launch. The root part and a physicsless
        /// part have no joint to their parent.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float JointBreakForce {
            get { return Joints.Sum (x => x.breakForce); }
        }

        /// <summary>
        /// The torque that breaks the joint to the parent part, in <unit>kN.m</unit>.
        /// Throws an exception if the part has no joint to its parent part.
        /// </summary>
        /// <remarks>
        /// The sum over the joint's physics joints. It is infinite for a short time after
        /// the vessel loads. On a stack node of size 2 or more, the physics joints sit apart
        /// around the node. A bending moment then breaks the joint when one physics joint's
        /// force exceeds its share of <see cref="JointBreakForce"/>, usually at a much
        /// larger moment than this torque.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float JointBreakTorque {
            get { return Joints.Sum (x => x.breakTorque); }
        }

        /// <summary>
        /// The spring constant of the joint to the parent part against translation, in
        /// <unit>kN/m</unit>.
        /// Throws an exception if the part has no joint to its parent part.
        /// </summary>
        /// <remarks>
        /// The sum over the joint's physics joints. A rigid attachment locks the joint, and
        /// this spring then has no effect.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float JointSpring {
            get { return Joints.Sum (x => x.xDrive.positionSpring); }
        }

        /// <summary>
        /// The damping constant of the joint to the parent part against translation, in
        /// <unit>kN.s/m</unit>.
        /// Throws an exception if the part has no joint to its parent part.
        /// </summary>
        /// <remarks>
        /// The sum over the joint's physics joints. The stock game sets it to zero, and
        /// mods such as Kerbal Joint Reinforcement change it.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float JointDamper {
            get { return Joints.Sum (x => x.xDrive.positionDamper); }
        }

        /// <summary>
        /// The spring constant of the joint to the parent part against bending, in
        /// <unit>kN.m/rad</unit>.
        /// Throws an exception if the part has no joint to its parent part.
        /// </summary>
        /// <remarks>
        /// The sum over the joint's physics joints, about the two axes perpendicular to the
        /// joint axis. The joint is far stiffer against twisting about its axis. On a stack
        /// node of size 2 or more, the physics joints sit apart around the node, and the joint
        /// bends much less than this spring gives. A rigid attachment makes it infinite.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float JointAngularSpring {
            get { return Joints.Sum (x => x.angularYZDrive.positionSpring); }
        }

        /// <summary>
        /// The damping constant of the joint to the parent part against bending, in
        /// <unit>kN.m.s/rad</unit>.
        /// Throws an exception if the part has no joint to its parent part.
        /// </summary>
        /// <remarks>
        /// The sum over the joint's physics joints. The stock game sets it to zero, and
        /// mods such as Kerbal Joint Reinforcement change it.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float JointAngularDamper {
            get { return Joints.Sum (x => x.angularYZDrive.positionDamper); }
        }

        /// <summary>
        /// Temperature of the part, in Kelvin.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double Temperature {
            get { return InternalPart.temperature; }
        }

        /// <summary>
        /// Temperature of the skin of the part, in Kelvin.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double SkinTemperature {
            get { return InternalPart.skinTemperature; }
        }

        /// <summary>
        /// Maximum temperature that the part can survive, in Kelvin.
        /// </summary>
        [KRPCProperty]
        public double MaxTemperature {
            get { return InternalPart.maxTemp; }
        }

        /// <summary>
        /// Maximum temperature that the skin of the part can survive, in Kelvin.
        /// </summary>
        [KRPCProperty]
        public double MaxSkinTemperature {
            get { return InternalPart.skinMaxTemp; }
        }

        /// <summary>
        /// Maximum pressure that the part can survive, in Pascals.
        /// </summary>
        /// <remarks>
        /// With part pressure limits enabled in the difficulty settings, the part is destroyed
        /// when <see cref="StaticPressure"/> plus <see cref="DynamicPressure"/> exceeds this.
        /// </remarks>
        [KRPCProperty]
        public double MaxPressure {
            get { return InternalPart.maxPressure * 1000d; }
        }

        /// <summary>
        /// A measure of how much energy it takes to increase the internal temperature of the part,
        /// in Joules per Kelvin.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalMass {
            get { return (float)InternalPart.thermalMass / 1000f; }
        }

        /// <summary>
        /// A measure of how much energy it takes to increase the skin temperature of the part,
        /// in Joules per Kelvin.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalSkinMass {
            get { return (float)InternalPart.skinThermalMass / 1000f; }
        }

        /// <summary>
        /// A measure of how much energy it takes to increase the temperature of the resources
        /// contained in the part, in Joules per Kelvin.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalResourceMass {
            get { return (float)InternalPart.resourceThermalMass / 1000f; }
        }

        /// <summary>
        /// The rate at which heat energy is begin generated by the part.
        /// For example, some engines generate heat by combusting fuel.
        /// Measured in energy per unit time, or power, in Watts.
        /// A positive value means the part is gaining heat energy, and negative means it is losing
        /// heat energy.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalInternalFlux {
            get { return (float)InternalPart.thermalInternalFluxPrevious / 1000f; }
        }

        /// <summary>
        /// The rate at which heat energy is conducting into or out of the part via contact with
        /// other parts. Measured in energy per unit time, or power, in Watts.
        /// A positive value means the part is gaining heat energy, and negative means it is
        /// losing heat energy.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalConductionFlux {
            get { return (float)InternalPart.thermalConductionFlux / 1000f; }
        }

        /// <summary>
        /// The rate at which heat energy is convecting into or out of the part from the
        /// surrounding atmosphere. Measured in energy per unit time, or power, in Watts.
        /// A positive value means the part is gaining heat energy, and negative means it is
        /// losing heat energy.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalConvectionFlux {
            get { return (float)InternalPart.thermalConvectionFlux / 1000f; }
        }

        /// <summary>
        /// The rate at which heat energy is radiating into or out of the part from the surrounding
        /// environment. Measured in energy per unit time, or power, in Watts.
        /// A positive value means the part is gaining heat energy, and negative means it is
        /// losing heat energy.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalRadiationFlux {
            get { return (float)InternalPart.thermalRadiationFlux / 1000f; }
        }

        /// <summary>
        /// The rate at which heat energy is transferring between the part's skin and its internals.
        /// Measured in energy per unit time, or power, in Watts.
        /// A positive value means the part's internals are gaining heat energy,
        /// and negative means its skin is gaining heat energy.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float ThermalSkinToInternalFlux {
            get { return (float)InternalPart.skinToInternalFlux / 1000f; }
        }

        /// <summary>
        /// A <see cref="Resources"/> object for the part.
        /// </summary>
        [KRPCProperty]
        public Resources Resources {
            get { return new Resources (InternalPart); }
        }

        /// <summary>
        /// The number of crew members that can occupy the part.
        /// </summary>
        [KRPCProperty]
        public int CrewCapacity {
            get { return InternalPart.CrewCapacity; }
        }

        /// <summary>
        /// The crew members occupying the part.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public IList<CrewMember> Crew {
            get { return InternalPart.protoModuleCrew.Select (x => new CrewMember (x)).ToList (); }
        }

        /// <summary>
        /// How many open seats the part has.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public uint AvailableSeats
        {
            get
            {
                var model = InternalPart.internalModel;
                return model ? (uint)model.GetAvailableSeatCount() : 0;
            }
        }

        /// <summary>
        /// Whether this part is crossfeed capable.
        /// </summary>
        [KRPCProperty]
        public bool Crossfeed {
            get { return InternalPart.fuelCrossFeed; }
        }

        /// <summary>
        /// Whether this part is a fuel line.
        /// </summary>
        [KRPCProperty]
        public bool IsFuelLine {
            get { return InternalPart.HasModule<CModuleFuelLine> (); }
        }

        void CheckPartIsNotAFuelLine ()
        {
            if (IsFuelLine)
                throw new InvalidOperationException ("Part is a fuel line");
        }

        /// <summary>
        /// The parts that are connected to this part via fuel lines, where the direction of the
        /// fuel line is into this part.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public IList<Part> FuelLinesFrom {
            get {
                CheckPartIsNotAFuelLine ();
                return InternalPart.fuelLookupTargets.Select (x => new Part (x.parent)).ToList ();
            }
        }

        /// <summary>
        /// The parts that are connected to this part via fuel lines, where the direction of the
        /// fuel line is out of this part.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public IList<Part> FuelLinesTo {
            get {
                CheckPartIsNotAFuelLine ();
                var part = InternalPart;
                var result = new List<global::Part> ();
                foreach (var otherPart in part.vessel.parts) {
                    foreach (var target in otherPart.fuelLookupTargets.Select (x => x.parent)) {
                        if (target.flightID == part.flightID)
                            result.Add (otherPart);
                    }
                }
                return result.Select (x => new Part (x)).ToList ();
            }
        }

        /// <summary>
        /// The modules for this part.
        /// </summary>
        /// <remarks>
        /// A module that a service exposes as a class of its own, such as <c>ScanSat.Scanner</c>,
        /// is returned as that class.
        /// </remarks>
        [KRPCProperty]
        public IList<Module> Modules {
            get {
                IList<Module> modules = new List<Module> ();
                foreach (PartModule partModule in InternalPart.Modules)
                    modules.Add (Module.Create (this, partModule));
                return modules;
            }
        }

        /// <summary>
        /// An <see cref="Antenna"/> if the part is an antenna, otherwise <c>null</c>.
        /// </summary>
        /// <remarks>
        /// For a part with several antennas, this is the first. <see cref="Parts.Antennas"/>
        /// lists them all.
        /// If RemoteTech is installed, this will always return <c>null</c>.
        /// To interact with RemoteTech antennas, use the RemoteTech service APIs.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public Antenna Antenna {
            get { return Antenna.Is (this) ? new Antenna (this) : null; }
        }

        /// <summary>
        /// A <see cref="CargoBay"/> if the part is a cargo bay, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public CargoBay CargoBay {
            get { return CargoBay.Is (this) ? new CargoBay (this) : null; }
        }

        /// <summary>
        /// A <see cref="ControlSurface"/> if the part is an aerodynamic control surface,
        /// otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public ControlSurface ControlSurface {
            get { return ControlSurface.Is (this) ? new ControlSurface (this) : null; }
        }

        /// <summary>
        /// A <see cref="Decoupler"/> if the part is a decoupler, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Decoupler Decoupler {
            get { return Decoupler.Is (this) ? new Decoupler (this) : null; }
        }

        /// <summary>
        /// A <see cref="DockingPort"/> if the part is a docking port, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public DockingPort DockingPort {
            get { return DockingPort.Is (this) ? new DockingPort (this) : null; }
        }

        /// <summary>
        /// A <see cref="ResourceDrain"/> if the part is a resource drain, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public ResourceDrain ResourceDrain
        {
            get { return ResourceDrain.Is(this) ? new ResourceDrain(this) : null; }
        }

        /// <summary>
        /// An <see cref="Engine"/> if the part is an engine, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Engine Engine {
            get { return Engine.Is (this) ? new Engine (this) : null; }
        }

        /// <summary>
        /// An <see cref="Experiment"/> if the part contains a
        /// single science experiment, otherwise <c>null</c>.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the part contains more than one experiment.
        /// In that case, use <see cref="Experiments"/> to get the list of experiments in the part.
        /// </remarks>
        [KRPCProperty(Nullable = true)]
        public Experiment Experiment
        {
            get {
                var modules = InternalPart.Modules.OfType<ModuleScienceExperiment>();
                if (modules.Count() > 1)
                    throw new InvalidOperationException("Part contains multiple experiments.");
                if (!modules.Any())
                    return null;
                return new Experiment(this, modules.First());
            }
        }

        /// <summary>
        /// A list of <see cref="Experiment"/> objects that the part contains.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public IList<Experiment> Experiments
        {
            get {
                return InternalPart.Modules.OfType<ModuleScienceExperiment>()
                    .Select((module) => new Experiment(this, module)).ToList();
            }
        }

        /// <summary>
        /// A <see cref="Fairing"/> if the part is a fairing, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Fairing Fairing {
            get { return Fairing.Is (this) ? new Fairing (this) : null; }
        }

        /// <summary>
        /// An <see cref="Intake"/> if the part is an intake, otherwise <c>null</c>.
        /// </summary>
        /// <remarks>
        /// This includes any part that generates thrust. This covers many different types
        /// of engine, including liquid fuel rockets, solid rocket boosters and jet engines.
        /// For RCS thrusters see <see cref="RCS"/>.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public Intake Intake {
            get { return Intake.Is (this) ? new Intake (this) : null; }
        }

        /// <summary>
        /// A <see cref="Leg"/> if the part is a landing leg, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Leg Leg {
            get { return Leg.Is (this) ? new Leg (this) : null; }
        }

        /// <summary>
        /// A <see cref="LaunchClamp"/> if the part is a launch clamp, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public LaunchClamp LaunchClamp {
            get { return LaunchClamp.Is (this) ? new LaunchClamp (this) : null; }
        }

        /// <summary>
        /// A <see cref="Light"/> if the part is a light, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Light Light {
            get { return Light.Is (this) ? new Light (this) : null; }
        }

        /// <summary>
        /// A <see cref="Parachute"/> if the part is a parachute, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Parachute Parachute {
            get { return Parachute.Is (this) ? new Parachute (this) : null; }
        }

        /// <summary>
        /// A <see cref="Radiator"/> if the part is a radiator, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Radiator Radiator {
            get { return Radiator.Is (this) ? new Radiator (this) : null; }
        }

        /// <summary>
        /// A <see cref="RCS"/> if the part is an RCS block/thruster, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public RCS RCS {
            get { return RCS.Is (this) ? new RCS (this) : null; }
        }

        /// <summary>
        /// A <see cref="ReactionWheel"/> if the part is a reaction wheel, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public ReactionWheel ReactionWheel {
            get { return ReactionWheel.Is (this) ? new ReactionWheel (this) : null; }
        }

        /// <summary>
        /// A <see cref="ResourceConverter"/> if the part is a resource converter,
        /// otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public ResourceConverter ResourceConverter {
            get { return ResourceConverter.Is (this) ? new ResourceConverter (this) : null; }
        }

        /// <summary>
        /// A <see cref="ResourceHarvester"/> if the part is a resource harvester,
        /// otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public ResourceHarvester ResourceHarvester {
            get { return ResourceHarvester.Is (this) ? new ResourceHarvester (this) : null; }
        }

        /// <summary>
        /// A <see cref="Sensor"/> if the part is a sensor, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Sensor Sensor {
            get { return Sensor.Is (this) ? new Sensor (this) : null; }
        }

        /// <summary>
        /// A <see cref="SolarPanel"/> if the part is a solar panel, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public SolarPanel SolarPanel {
            get { return SolarPanel.Is (this) ? new SolarPanel (this) : null; }
        }

        /// <summary>
        /// A <see cref="Wheel"/> if the part is a wheel, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Wheel Wheel {
            get { return Wheel.Is (this) ? new Wheel (this) : null; }
        }

        /// <summary>
        /// A <see cref="RoboticController"/> if the part is a robotic controller,
        /// otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public RoboticController RoboticController
        {
            get { return RoboticController.Is(this) ? new RoboticController(this) : null; }
        }

        /// <summary>
        /// A <see cref="RoboticHinge"/> if the part is a robotic hinge, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public RoboticHinge RoboticHinge
        {
            get { return RoboticHinge.Is(this) ? new RoboticHinge(this) : null; }
        }


        /// <summary>
        /// A <see cref="RoboticPiston"/> if the part is a robotic piston, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public RoboticPiston RoboticPiston
        {
            get { return RoboticPiston.Is(this) ? new RoboticPiston(this) : null; }
        }

        /// <summary>
        /// A <see cref="RoboticRotation"/> if the part is a robotic rotation servo, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public RoboticRotation RoboticRotation
        {
            get { return RoboticRotation.Is(this) ? new RoboticRotation(this) : null; }
        }

        /// <summary>
        /// A <see cref="RoboticRotor"/> if the part is a robotic rotor, otherwise <c>null</c>.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public RoboticRotor RoboticRotor
        {
            get { return RoboticRotor.Is(this) ? new RoboticRotor(this) : null; }
        }

        /// <summary>
        /// The position of the part in the given reference frame.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        /// <remarks>
        /// This is a fixed position in the part, defined by the parts model.
        /// It s not necessarily the same as the parts center of mass.
        /// Use <see cref="CenterOfMass"/> to get the parts center of mass.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public Tuple3 Position (ReferenceFrame referenceFrame)
        {
            return referenceFrame.PositionFromWorldSpace (InternalPart.transform.position).ToTuple ();
        }

        /// <summary>
        /// The position of the parts center of mass in the given reference frame.
        /// If the part is physicsless in flight, this is equivalent to <see cref="Position"/>.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public Tuple3 CenterOfMass (ReferenceFrame referenceFrame)
        {
            return referenceFrame.PositionFromWorldSpace (InternalPart.CenterOfMass ()).ToTuple ();
        }

        /// <summary>
        /// The axis-aligned bounding box of the part in the given reference frame.
        /// </summary>
        /// <returns>The positions of the minimum and maximum vertices of the box.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vectors are in.</param>
        /// <remarks>
        /// This is computed from the meshes that make up the parts model, and covers only
        /// this part - the models of any child parts are excluded.
        /// If the part has no visible model, the box has zero volume and is centered on
        /// the <see cref="CenterOfMass"/> of the part.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public BoundingBox BoundingBox (ReferenceFrame referenceFrame)
        {
            return new BoundingBox (InternalPart.GetBounds (referenceFrame));
        }

        /// <summary>
        /// The direction the part points in, in the given reference frame.
        /// </summary>
        /// <returns>The direction as a unit vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// direction is in.</param>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public Tuple3 Direction (ReferenceFrame referenceFrame)
        {
            return referenceFrame.DirectionFromWorldSpace (InternalPart.transform.up).ToTuple ();
        }

        /// <summary>
        /// The linear velocity of the part in the given reference frame.
        /// </summary>
        /// <returns>The velocity as a vector. The vector points in the direction of travel,
        /// and its magnitude is the speed of the body in <unit>m/s</unit>.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// velocity vector is in.</param>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Tuple3 Velocity (ReferenceFrame referenceFrame)
        {
            var part = InternalPart;
            return referenceFrame.VelocityFromWorldSpace (part.transform.position, part.orbit.GetVel ()).ToTuple ();
        }

        /// <summary>
        /// The rotation of the part, in the given reference frame.
        /// </summary>
        /// <returns>The rotation as a quaternion of the form <c>(x, y, z, w)</c>.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// rotation is in.</param>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public Tuple4 Rotation (ReferenceFrame referenceFrame)
        {
            return referenceFrame.RotationFromWorldSpace (InternalPart.transform.rotation).ToTuple ();
        }

        /// <summary>
        /// The aerodynamic <a href="https://en.wikipedia.org/wiki/Aerodynamic_force">lift</a>
        /// currently acting on the part.
        /// </summary>
        /// <returns>A vector pointing in the direction that the force acts,
        /// with its magnitude equal to the strength of the force in Newtons.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// vector is in.</param>
        /// <remarks>
        /// Not available when Ferram Aerospace Research is installed.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Tuple3 Lift (ReferenceFrame referenceFrame)
        {
            CheckNoFAR ();
            return referenceFrame.DirectionFromWorldSpace (WorldLift).ToTuple ();
        }

        /// <summary>
        /// The aerodynamic <a href="https://en.wikipedia.org/wiki/Aerodynamic_force">drag</a>
        /// currently acting on the part.
        /// </summary>
        /// <returns>A vector pointing in the direction that the force acts,
        /// with its magnitude equal to the strength of the force in Newtons.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// vector is in.</param>
        /// <remarks>
        /// Not available when Ferram Aerospace Research is installed.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Tuple3 Drag (ReferenceFrame referenceFrame)
        {
            CheckNoFAR ();
            return referenceFrame.DirectionFromWorldSpace (WorldDrag).ToTuple ();
        }

        /// <summary>
        /// The point the buoyant force on the part acts at, in the given reference frame.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        /// <remarks>
        /// A submerged part reports the point the game applied the force at, which it shifts
        /// towards the submerged part of the hull. Any other part reports its configured
        /// center of buoyancy.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public Tuple3 CenterOfBuoyancy (ReferenceFrame referenceFrame)
        {
            return referenceFrame.PositionFromWorldSpace (
                StockBuoyancy.CenterOfBuoyancy (InternalPart)).ToTuple ();
        }

        /// <summary>
        /// The point the depth of the part is measured at, in the given reference frame.
        /// </summary>
        /// <returns>The position as a vector.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// position vector is in.</param>
        [KRPCMethod (GameScene = GameScene.Flight | GameScene.Editor)]
        public Tuple3 CenterOfDisplacement (ReferenceFrame referenceFrame)
        {
            return referenceFrame.PositionFromWorldSpace (
                StockBuoyancy.CenterOfDisplacement (InternalPart)).ToTuple ();
        }

        /// <summary>
        /// The buoyant force currently acting on the part.
        /// </summary>
        /// <returns>A vector pointing in the direction that the force acts,
        /// with its magnitude equal to the strength of the force in Newtons.</returns>
        /// <param name="referenceFrame">The reference frame that the returned
        /// vector is in.</param>
        /// <remarks>
        /// The buoyant force on its own. The water drag and lift the game applies alongside
        /// it are reported by <see cref="SubmergedDragMultiplier"/> and
        /// <see cref="SubmergedLiftMultiplier"/>.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Tuple3 BuoyantForce (ReferenceFrame referenceFrame)
        {
            return referenceFrame.DirectionFromWorldSpace (WorldBuoyantForce).ToTuple ();
        }

        /// <summary>
        /// The buoyant force acting on the part, in world space, in Newtons.
        /// </summary>
        Vector3d WorldBuoyantForce {
            get { return StockBuoyancy.BuoyantForce (InternalPart) * 1000d; }
        }

        /// <summary>
        /// The lift force acting on the part, in world space, in Newtons.
        /// </summary>
        Vector3d WorldLift {
            get { return StockAeroReadout.Lift (InternalPart) * 1000d; }
        }

        /// <summary>
        /// The drag force acting on the part, in world space, in Newtons.
        /// </summary>
        Vector3d WorldDrag {
            get { return StockAeroReadout.Drag (InternalPart) * 1000d; }
        }

        /// <summary>
        /// Throws if the Ferram Aerospace Research mod is installed, as it replaces
        /// the stock aerodynamic model these forces are read from.
        /// </summary>
        static void CheckNoFAR ()
        {
            if (ModAPI.Get<FAR> ().IsInstalled)
                throw new InvalidOperationException ("Not available; FAR is installed");
        }

        /// <summary>
        /// The moment of inertia of the part in <unit>kg.m^2</unit> around its center of mass
        /// in the parts center of mass reference frame (<see cref="CenterOfMassReferenceFrame"/>).
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public Tuple3 MomentOfInertia {
            get { return ComputeInertiaTensor ().Diagonal ().ToTuple (); }
        }

        /// <summary>
        /// The inertia tensor of the part around its center of mass, in the parts center of
        /// mass reference frame (<see cref="CenterOfMassReferenceFrame"/>).
        /// Returns the 3x3 matrix as a list of elements, in row-major order.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public IList<double> InertiaTensor {
            get { return ComputeInertiaTensor ().ToList (); }
        }

        /// <summary>
        /// Computes the inertia tensor of the part in the parts reference frame.
        /// In flight this is the rigidbody's tensor, and zero for a part without one.
        /// In the editor the rigidbody is an unconfigured placeholder, so the tensor
        /// is worked out from the colliders.
        /// </summary>
        Matrix4x4 ComputeInertiaTensor ()
        {
            var part = InternalPart;
            if (part.HasPhysicsBody ())
                return part.RigidbodyInertiaTensor (Quaternion.identity).MultiplyScalar (1000f);
            if (HighLogic.LoadedSceneIsEditor)
                return part.ColliderInertiaTensor ().MultiplyScalar (1000f);
            return Matrix4x4.zero;
        }

        /// <summary>
        /// The reference frame that is fixed relative to this part, and centered on a fixed
        /// position within the part, defined by the parts model.
        /// <list type="bullet">
        /// <item><description>The origin is at the position of the part, as returned by
        /// <see cref="Position"/>.</description></item>
        /// <item><description>The axes rotate with the part.</description></item>
        /// <item><description>The x, y and z axis directions depend on the design of the part.
        /// </description></item>
        /// </list>
        /// </summary>
        /// <remarks>
        /// For docking port parts, this reference frame is not necessarily equivalent to the
        /// reference frame for the docking port, returned by
        /// <see cref="DockingPort.ReferenceFrame"/>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public ReferenceFrame ReferenceFrame {
            get { return ReferenceFrame.Object (InternalPart); }
        }

        /// <summary>
        /// The reference frame that is fixed relative to this part, and centered on its
        /// center of mass.
        /// <list type="bullet">
        /// <item><description>The origin is at the center of mass of the part, as returned by
        /// <see cref="CenterOfMass"/>.</description></item>
        /// <item><description>The axes rotate with the part.</description></item>
        /// <item><description>The x, y and z axis directions depend on the design of the part.
        /// </description></item>
        /// </list>
        /// </summary>
        /// <remarks>
        /// For docking port parts, this reference frame is not necessarily equivalent to the
        /// reference frame for the docking port, returned by
        /// <see cref="DockingPort.ReferenceFrame"/>.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public ReferenceFrame CenterOfMassReferenceFrame {
            get { return ReferenceFrame.ObjectCenterOfMass (InternalPart); }
        }

        /// <summary>
        /// Exert a constant force on the part, acting at the given position.
        /// </summary>
        /// <returns>An object that can be used to remove or modify the force.</returns>
        /// <param name="force">A vector pointing in the direction that the force acts,
        /// with its magnitude equal to the strength of the force in Newtons.</param>
        /// <param name="position">The position at which the force acts, as a vector.</param>
        /// <param name="referenceFrame">The reference frame that the
        /// force and position are in.</param>
        /// <remarks>
        /// The force is removed when the client that added it disconnects.
        /// </remarks>
        [Obsolete ("Use <c>Debug.AddForce</c> instead.")]
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Force AddForce (Tuple3 force, Tuple3 position, ReferenceFrame referenceFrame)
        {
            return Force.Add (this, force, position, referenceFrame);
        }

        /// <summary>
        /// Exert an instantaneous force on the part, acting at the given position.
        /// </summary>
        /// <param name="force">A vector pointing in the direction that the force acts,
        /// with its magnitude equal to the strength of the force in Newtons.</param>
        /// <param name="position">The position at which the force acts, as a vector.</param>
        /// <param name="referenceFrame">The reference frame that the
        /// force and position are in.</param>
        /// <remarks>The force is applied instantaneously in a single physics update.</remarks>
        [Obsolete ("Use <c>Debug.InstantaneousForce</c> instead.")]
        [KRPCMethod (GameScene = GameScene.Flight)]
        public void InstantaneousForce (Tuple3 force, Tuple3 position, ReferenceFrame referenceFrame)
        {
            Force.AddInstantaneous (this, force, position, referenceFrame);
        }

        /// <summary>
        /// Whether the part is glowing.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Glow
        {
            set
            {
                var internalPart = InternalPart;
                if (value == false)
                    internalPart.SetHighlightDefault();
                else
                {
                    internalPart.SetHighlight(true, true);
                    internalPart.SetHighlightColor(Color.yellow);
                    internalPart.SetHighlightType(global::Part.HighlightType.AlwaysOn);
                }
            }
        }

        /// <summary>
        /// Auto-strut mode.
        /// </summary>
        [KRPCProperty]
        public AutoStrutMode AutoStrutMode
        {
            get { return (AutoStrutMode)InternalPart.autoStrutMode; }
        }

        /// <summary>
        /// The part's RealFuels tank, resolved afresh on each access as the part itself is.
        /// Throws if the part is not one, so that callers get the same error whichever member
        /// they reached for.
        /// </summary>
        RealFuelsTank RealFuelsTankModule {
            get {
                var tank = RealFuelsTank.Create (InternalPart);
                if (tank == null)
                    throw new InvalidOperationException ("Part is not a RealFuels fuel tank");
                return tank;
            }
        }

        /// <summary>
        /// Whether the part is a fuel tank managed by RealFuels.
        /// The remaining properties in this section are only available when it is.
        /// </summary>
        [KRPCProperty]
        public bool HasRealFuelsTank {
            get { return RealFuelsTank.Is (InternalPart); }
        }

        /// <summary>
        /// Whether the tank is highly pressurized, which is what a pressure-fed engine needs to
        /// draw from (see <see cref="Engine.PressureFed"/>). Throws an exception if the part is
        /// not a RealFuels fuel tank (see <see cref="HasRealFuelsTank"/>).
        /// </summary>
        /// <remarks>
        /// Requires RealFuels.
        /// </remarks>
        [KRPCProperty]
        [RequiresMod (typeof (RealFuels))]
        public bool HighlyPressurized {
            get { return RealFuelsTankModule.HighlyPressurized; }
        }

        /// <summary>
        /// The rate at which the tank's cryogenic contents are boiling off, in kilograms per
        /// second of in-game time, measured over the last update RealFuels computed it in.
        /// The contents keep boiling off under time warp, where that update covers a much
        /// longer span of in-game time than a physics frame does. The rate is zero for a
        /// tank holding nothing cryogenic, for one still being fed by a launch clamp, whose
        /// temperature RealFuels holds down instead, and in the editor. Throws an exception
        /// if the part is not a RealFuels fuel tank (see <see cref="HasRealFuelsTank"/>).
        /// </summary>
        /// <remarks>
        /// Requires RealFuels.
        /// </remarks>
        [KRPCProperty]
        [RequiresMod (typeof (RealFuels))]
        public double BoiloffRate {
            get { return RealFuelsTankModule.BoiloffRate; }
        }
    }
}
