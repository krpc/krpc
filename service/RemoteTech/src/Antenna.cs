using System;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter;
using KRPC.SpaceCenter.Services.Parts;
using API = KRPC.SpaceCenter.ExternalAPI.RemoteTech;

namespace KRPC.RemoteTech
{
    /// <summary>
    /// The part module of a RemoteTech antenna.
    /// </summary>
    public sealed class AntennaModules : ModuleNames
    {
        /// <summary>
        /// Create the list of names.
        /// </summary>
        public AntennaModules () : base (Antenna.ModuleName)
        {
        }
    }

    /// <summary>
    /// A RemoteTech antenna. Obtained by calling <see cref="Comms.Antennas"/> or <see cref="RemoteTech.Antenna"/>.
    /// </summary>
    [KRPCClass (Service = "RemoteTech")]
    public class Antenna : NamedModule<AntennaModules>
    {
        // The module that makes a part an antenna. The mod's API takes the part, so the
        // members pass the module's part
        internal const string ModuleName = "ModuleRTAntenna";

        internal static bool Is (SpaceCenter.Services.Parts.Part innerPart)
        {
            return innerPart.InternalPart.Modules.Contains (ModuleName);
        }

        internal Antenna (SpaceCenter.Services.Parts.Part innerPart)
            : this (innerPart, Reference (innerPart))
        {
        }

        internal Antenna (SpaceCenter.Services.Parts.Part innerPart, ModuleRef reference)
            : base (innerPart, reference)
        {
        }

        static ModuleRef Reference (SpaceCenter.Services.Parts.Part innerPart)
        {
            if (!Is (innerPart))
                throw new ArgumentException ("Part is not a RemoteTech antenna");
            return ModuleRef.ForModule (innerPart.InternalPart.Modules [ModuleName]);
        }

        // The part the antenna is on, checked to still carry the module
        global::Part InternalPart {
            get { return InternalModule.part; }
        }

        /// <summary>
        /// Whether the antenna has a connection.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool HasConnection {
            get { return API.AntennaHasConnection (InternalPart); }
        }

        /// <summary>
        /// The object that the antenna is targetting.
        /// This property can be used to set the target to <see cref="Target.None"/> or <see cref="Target.ActiveVessel"/>.
        /// To set the target to a celestial body, ground station or vessel see <see cref="TargetBody"/>,
        /// <see cref="TargetGroundStation"/> and <see cref="TargetVessel"/>.
        /// </summary>
        [KRPCProperty]
        public Target Target {
            get {
                var target = API.GetAntennaTarget (InternalPart);
                if (target == API.GetNoTargetGuid ())
                    return Target.None;
                if (target == API.GetActiveVesselGuid ())
                    return Target.ActiveVessel;
                if (RemoteTech.GroundStationIds.ContainsKey (target))
                    return Target.GroundStation;
                if (FlightGlobals.Vessels.Any (x => x.id == target))
                    return Target.Vessel;
                return Target.CelestialBody;
            }
            set {
                if (value == Target.ActiveVessel)
                    API.SetAntennaTarget (InternalPart, API.GetActiveVesselGuid ());
                else if (value == Target.None)
                    API.SetAntennaTarget (InternalPart, API.GetNoTargetGuid ());
                else
                    throw new ArgumentException ("Failed to set target");
            }
        }

        /// <summary>
        /// The celestial body the antenna is targetting.
        /// </summary>
        [KRPCProperty]
        public SpaceCenter.Services.CelestialBody TargetBody {
            get {
                if (Target != Target.CelestialBody)
                    throw new InvalidOperationException ("Antenna is not targetting a celestial body.");
                return new SpaceCenter.Services.CelestialBody (RemoteTech.CelestialBodyIds [API.GetAntennaTarget (InternalPart)]);
            }
            set {
                API.SetAntennaTarget (InternalPart, API.GetCelestialBodyGuid (value.InternalBody));
            }
        }

        /// <summary>
        /// The ground station the antenna is targetting.
        /// </summary>
        [KRPCProperty]
        public string TargetGroundStation {
            get {
                if (Target != Target.GroundStation)
                    throw new InvalidOperationException ("Antenna is not targetting a ground station.");
                return RemoteTech.GroundStationIds [API.GetAntennaTarget (InternalPart)];
            }
            set {
                if (RemoteTech.GroundStationIds.Values.All (x => x != value))
                    throw new ArgumentException ("Ground station does not exist.");
                API.SetAntennaTarget (InternalPart, API.GetGroundStationGuid (value));
            }
        }

        /// <summary>
        /// The vessel the antenna is targetting.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public SpaceCenter.Services.Vessel TargetVessel {
            get {
                if (Target != Target.Vessel)
                    throw new InvalidOperationException ("Antenna is not targetting a vessel.");
                return new SpaceCenter.Services.Vessel (API.GetAntennaTarget (InternalPart));
            }
            set {
                API.SetAntennaTarget (InternalPart, value.InternalVessel.id);
            }
        }
    }
}
