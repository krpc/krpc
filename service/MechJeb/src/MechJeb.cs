using System;
using KRPC.MechJeb.Maneuver;
using KRPC.Mods;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.MechJeb
{
    /// <summary>
    /// This service provides functionality to interact with MechJeb 2.
    /// </summary>
    /// <remarks>
    /// The objects act on the MechJeb of the active vessel, and stay valid after the active
    /// vessel changes.
    /// </remarks>
    [KRPCService (Id = ServiceInfo.Id, GameScene = GameScene.Flight)]
    [KRPCRequiresMod (typeof (Bindings))]
    public static class MechJeb
    {
        static Func<global::Vessel, object> getMasterMechJeb;
        static Func<object, string, object> getComputerModule;

        static readonly AircraftApproach aircraftApproach = new AircraftApproach ();
        static readonly AircraftAutopilot aircraftAutopilot = new AircraftAutopilot ();
        static readonly AscentGuidance ascentGuidance = new AscentGuidance ();
        static readonly AttitudeAdjustment attitudeAdjustment = new AttitudeAdjustment ();
        static readonly DockingAutopilot dockingAutopilot = new DockingAutopilot ();
        static readonly LandingGuidance landingGuidance = new LandingGuidance ();
        static readonly RendezvousAutopilot rendezvousAutopilot = new RendezvousAutopilot ();
        static readonly RoverAutopilot roverAutopilot = new RoverAutopilot ();
        static readonly ManeuverPlanner maneuverPlanner = new ManeuverPlanner ();
        static readonly SmartASS smartASS = new SmartASS ();
        static readonly SmartRCS smartRCS = new SmartRCS ();
        static readonly Translatron translatron = new Translatron ();
        static readonly TargetController targetController = new TargetController ();
        static readonly Utilities utilities = new Utilities ();

        internal static void Load ()
        {
            var core = Bindings.Type ("MuMech.MechJebCore");
            var extensions = Bindings.Type ("MuMech.VesselExtensions");
            getMasterMechJeb = extensions.Method<Func<global::Vessel, object>> ("GetMasterMechJeb");
            getComputerModule = core.Method<Func<object, string, object>> ("GetComputerModule");
            ModuleWrapper.Load ();
            AutopilotModule.Load ();
            VesselState.Load (core);
            AircraftApproach.Load ();
            AircraftAutopilot.Load ();
            AscentGuidance.Load ();
            AscentSettings.Load ();
            AttitudeAdjustment.Load ();
            Autostaging.Load ();
            ClassicPath.Load ();
            DeployableController.Load ();
            DockingAutopilot.Load ();
            LandingGuidance.Load ();
            ManeuverPlanner.Load ();
            NodeExecutor.Load ();
            PVGSettings.Load ();
            RendezvousAutopilot.Load ();
            RoverAutopilot.Load ();
            SmartASS.Load ();
            SmartRCS.Load ();
            StageSimulation.Load ();
            TargetController.Load ();
            ThrustLimiter.Load ();
            Translatron.Load ();
            Maneuver.Operation.Load ();
            TimeSelector.Load ();
        }

        /// <summary>
        /// The MechJeb core of the active vessel, or null if it has none.
        /// </summary>
        static object MasterMechJeb {
            get {
                var vessel = FlightGlobals.ActiveVessel;
                return vessel != null ? getMasterMechJeb (vessel) : null;
            }
        }

        /// <summary>
        /// The MechJeb core of the active vessel. Throws an exception if it has none.
        /// </summary>
        internal static object Core {
            get {
                var core = MasterMechJeb;
                if (core == null)
                    throw new InvalidOperationException ("The active vessel has no MechJeb");
                return core;
            }
        }

        /// <summary>
        /// The computer module of the given type name, of the active vessel's MechJeb.
        /// </summary>
        internal static object Module (string name)
        {
            var module = getComputerModule (Core, name);
            if (module == null)
                throw MemberMissing (name);
            return module;
        }

        /// <summary>
        /// The exception for a module or operation of the given type name that the installed
        /// MechJeb lacks.
        /// </summary>
        internal static ModMemberMissingException MemberMissing (string name)
        {
            return new ModMemberMissingException (ServiceInfo.Mods.MechJeb.Name, name);
        }

        /// <summary>
        /// Whether MechJeb is installed.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.All)]
        public static bool Available {
            get { return ModAPI.Get<Bindings> ().IsAvailable; }
        }

        /// <summary>
        /// Whether the active vessel has MechJeb.
        /// </summary>
        [KRPCProperty]
        public static bool Ready {
            get { return MasterMechJeb != null; }
        }

        /// <summary>
        /// The Aircraft Approach and Autoland window.
        /// </summary>
        [KRPCProperty]
        public static AircraftApproach AircraftApproach {
            get { return aircraftApproach; }
        }

        /// <summary>
        /// The Aircraft Autopilot window.
        /// </summary>
        [KRPCProperty]
        public static AircraftAutopilot AircraftAutopilot {
            get { return aircraftAutopilot; }
        }

        /// <summary>
        /// The Ascent Guidance window.
        /// </summary>
        [KRPCProperty]
        public static AscentGuidance AscentGuidance {
            get { return ascentGuidance; }
        }

        /// <summary>
        /// The Attitude Adjustment window.
        /// </summary>
        [KRPCProperty]
        public static AttitudeAdjustment AttitudeAdjustment {
            get { return attitudeAdjustment; }
        }

        /// <summary>
        /// The Docking Autopilot window.
        /// </summary>
        [KRPCProperty]
        public static DockingAutopilot DockingAutopilot {
            get { return dockingAutopilot; }
        }

        /// <summary>
        /// The Landing Guidance window.
        /// </summary>
        [KRPCProperty]
        public static LandingGuidance LandingGuidance {
            get { return landingGuidance; }
        }

        /// <summary>
        /// The Maneuver Planner window.
        /// </summary>
        [KRPCProperty]
        public static ManeuverPlanner ManeuverPlanner {
            get { return maneuverPlanner; }
        }

        /// <summary>
        /// The Rendezvous Autopilot window.
        /// </summary>
        [KRPCProperty]
        public static RendezvousAutopilot RendezvousAutopilot {
            get { return rendezvousAutopilot; }
        }

        /// <summary>
        /// The Rover Autopilot window.
        /// </summary>
        [KRPCProperty]
        public static RoverAutopilot RoverAutopilot {
            get { return roverAutopilot; }
        }

        /// <summary>
        /// The Smart A.S.S. window.
        /// </summary>
        [KRPCProperty]
        public static SmartASS SmartASS {
            get { return smartASS; }
        }

        /// <summary>
        /// The Smart RCS window.
        /// </summary>
        [KRPCProperty]
        public static SmartRCS SmartRCS {
            get { return smartRCS; }
        }

        /// <summary>
        /// The delta-v, burn time, thrust and mass of the vessel's stages.
        /// </summary>
        /// <remarks>
        /// Waits for a simulation that starts after the call, so the result includes any change
        /// made before it, such as staging. MechJeb starts a simulation at most every 0.1 seconds.
        /// </remarks>
        [KRPCProperty]
        public static Operation<StageStats> StageStats {
            get { return StageSimulation.Read (); }
        }

        /// <summary>
        /// The target controller, which holds MechJeb's target.
        /// </summary>
        [KRPCProperty]
        public static TargetController TargetController {
            get { return targetController; }
        }

        /// <summary>
        /// The Translatron window.
        /// </summary>
        [KRPCProperty]
        public static Translatron Translatron {
            get { return translatron; }
        }

        /// <summary>
        /// The Utilities window.
        /// </summary>
        [KRPCProperty]
        public static Utilities Utilities {
            get { return utilities; }
        }
    }
}
