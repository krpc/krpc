using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// An antenna, which links its vehicle to ground stations and other vehicles. Obtained from
    /// <see cref="Part.Antennas"/>.
    /// </summary>
    /// <remarks>
    /// The range of a link is the square root of the range powers at its two ends. A vehicle
    /// uses its antenna with the most range power.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class Antenna : Equatable<Antenna>, IGameObjectState
    {
        readonly global::KSA.Antenna module;

        internal Antenna (Part part, global::KSA.Antenna module)
        {
            Part = part;
            this.module = module;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Antenna other)
        {
            return !ReferenceEquals (other, null) && ReferenceEquals (module, other.module);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return Part.GameObjectState; }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return module.GetHashCode ();
        }

        /// <summary>
        /// The part the antenna is in.
        /// </summary>
        [KRPCProperty]
        public Part Part { get; }

        global::KSA.Antenna Module {
            get {
                _ = Part.InternalPart;
                return module;
            }
        }

        // The range of an antenna to a ground station, under the comms rules
        internal static double GroundRange (double rangePowerMeters)
        {
            var rules = Universe.Rules.Comms;
            return global::KSA.Antenna.ComputeRange (
                rules.VehiclePower (rangePowerMeters), rules.StationPower (GroundStationTemplate.PAD_RANGE_POWER_METERS));
        }

        /// <summary>
        /// The range power of the antenna, in meters.
        /// </summary>
        [KRPCProperty]
        public double RangePower {
            get { return Module.RangePowerMeters; }
        }

        /// <summary>
        /// The distance at which the antenna reaches a ground station, in meters.
        /// </summary>
        /// <remarks>
        /// The range follows the comms rules, such as <see cref="KSA.CommsRangeScale"/>, as the
        /// editor's part info shows it.
        /// </remarks>
        [KRPCProperty]
        public double RangeToGround {
            get { return GroundRange (Module.RangePowerMeters); }
        }

        /// <summary>
        /// The power the antenna draws while it relays the signal of other vehicles, in watts.
        /// </summary>
        [KRPCProperty]
        public float RelayPower {
            get { return Module.RelayConsumed.Value (); }
        }

        /// <summary>
        /// Whether the antenna relays the signal of other vehicles.
        /// </summary>
        [KRPCProperty]
        public bool Relaying {
            get { return Module.Relay.IsRelaying; }
        }
    }
}
