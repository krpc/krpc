using System;
using FinePrint.Utilities;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using KSP.UI.Screens;

namespace KRPC.SpaceCenter.Services
{
    /// <summary>
    /// An asteroid or comet, and its tracking by the tracking station.
    /// Obtained by calling <see cref="Vessel.SpaceObject"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public class SpaceObject : Equatable<SpaceObject>, IGameObjectState
    {
        readonly Vessel vessel;

        /// <summary>
        /// Construct from the vessel.
        /// </summary>
        public SpaceObject (Vessel vessel)
        {
            if (ReferenceEquals (vessel, null))
                throw new ArgumentNullException (nameof (vessel));
            this.vessel = vessel;
        }

        /// <summary>
        /// Whether the vessel is an asteroid or a comet.
        /// </summary>
        public static bool Is (global::Vessel vessel)
        {
            return vessel.vesselType == global::VesselType.SpaceObject;
        }

        /// <summary>
        /// The state of the vessel this belongs to.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return vessel.GameObjectState; }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (SpaceObject other)
        {
            return !ReferenceEquals (other, null) && vessel == other.vessel;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return vessel.GetHashCode ();
        }

        /// <summary>
        /// The KSP vessel object.
        /// </summary>
        public global::Vessel InternalVessel {
            get { return vessel.InternalVessel; }
        }

        DiscoveryInfo Discovery {
            get { return InternalVessel.DiscoveryInfo; }
        }

        /// <summary>
        /// The vessel.
        /// </summary>
        [KRPCProperty]
        public Vessel Vessel {
            get { return vessel; }
        }

        /// <summary>
        /// Whether the space object is an asteroid or a comet.
        /// </summary>
        [KRPCProperty]
        public SpaceObjectKind Kind {
            get { return IsComet (InternalVessel) ? SpaceObjectKind.Comet : SpaceObjectKind.Asteroid; }
        }

        /// <summary>
        /// The size class.
        /// </summary>
        [KRPCProperty]
        public SpaceObjectSizeClass SizeClass {
            get { return Discovery.objectSize.ToSpaceObjectSizeClass (); }
        }

        /// <summary>
        /// The comet's orbit type, e.g. <c>"short"</c>, or <c>null</c> for an asteroid.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public string CometType {
            get {
                var vessel = InternalVessel;
                if (!IsComet (vessel))
                    return null;
                if (vessel.Comet == null)
                    throw new InvalidOperationException ("The comet's type is not available");
                return vessel.Comet.typeName;
            }
        }

        /// <summary>
        /// Whether the tracking station is tracking the space object.
        /// </summary>
        /// <remarks>
        /// The members of <see cref="Services.Vessel"/>, such as its orbit, give the space object's
        /// state while it is untracked too.
        /// </remarks>
        [KRPCProperty]
        public bool Tracked {
            get { return Discovery.HaveKnowledgeAbout (DiscoveryLevels.StateVectors); }
        }

        /// <summary>
        /// The tracking station's signal strength, between 0 and 1.
        /// </summary>
        [KRPCProperty]
        public double SignalStrength {
            get { return Discovery.GetSignalStrength (Planetarium.GetUniversalTime ()); }
        }

        /// <summary>
        /// The time until an untracked space object is lost, in seconds, or <c>NaN</c> while it
        /// is tracked.
        /// </summary>
        [KRPCProperty]
        public double TimeToSignalLoss {
            get {
                var discovery = Discovery;
                if (discovery.HaveKnowledgeAbout (DiscoveryLevels.StateVectors))
                    return double.NaN;
                return discovery.fadeUT - Planetarium.GetUniversalTime ();
            }
        }

        /// <summary>
        /// Starts tracking the space object.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the tracking station cannot yet track space objects.
        /// </remarks>
        [KRPCMethod]
        public void StartTracking ()
        {
            var internalVessel = CheckIsSpaceObject ();
            var level = ScenarioUpgradeableFacilities.GetFacilityLevel (SpaceCenterFacility.TrackingStation);
            if (!GameVariables.Instance.UnlockedSpaceObjectDiscovery (level))
                throw new InvalidOperationException (
                    "The tracking station must be upgraded to track space objects");
            SpaceTracking.StartTrackingObject (internalVessel);
            RefreshTrackingStation (internalVessel, internalVessel);
        }

        /// <summary>
        /// Stops tracking the space object.
        /// </summary>
        /// <remarks>
        /// The space object is lost after <see cref="TimeToSignalLoss"/>. Does nothing if
        /// the space object is not tracked.
        /// </remarks>
        [KRPCMethod]
        public void StopTracking ()
        {
            var internalVessel = CheckIsSpaceObject ();
            // The game restarts the signal's fade, which would extend an untracked object's life
            if (!Tracked)
                return;
            SpaceTracking.StopTrackingObject (internalVessel);
            RefreshTrackingStation (internalVessel, null);
        }

        // The vessel's type can be changed after the space object was obtained
        global::Vessel CheckIsSpaceObject ()
        {
            var internalVessel = InternalVessel;
            if (!Is (internalVessel))
                throw new InvalidOperationException ("The vessel is not an asteroid or comet");
            return internalVessel;
        }

        static readonly Action<SpaceTracking> buildVesselsList =
            Accessor.Method<Action<SpaceTracking>> (typeof (SpaceTracking), "buildVesselsList");

        // The tracking station rebuilds its vessel list when a vessel is created or destroyed.
        // We rebuild it after a change in tracking, and select the vessel again, as the
        // station's own buttons do
        static void RefreshTrackingStation (global::Vessel vessel, global::Vessel select)
        {
            var station = SpaceTracking.Instance;
            if (station == null)
                return;
            buildVesselsList (station);
            if (station.SelectedVessel == vessel)
                station.SetVessel (select, true);
        }

        // The game's comet manager tells a comet from an asteroid by its part
        static bool IsComet (global::Vessel vessel)
        {
            return VesselUtilities.VesselHasPartName ("PotatoComet", vessel);
        }
    }
}
