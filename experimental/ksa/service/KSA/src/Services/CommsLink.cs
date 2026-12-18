using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// A link in the path of a vehicle's signal to its ground station. Obtained from
    /// <see cref="Comms.Path"/>.
    /// </summary>
    /// <remarks>
    /// The link is the one in the path when it was read. Read the path again for the current
    /// links.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class CommsLink : Equatable<CommsLink>, IGameObjectState
    {
        readonly Vehicle vehicle;
        readonly int index;

        internal CommsLink (Vehicle vehicle, int index, CommsHop hop)
        {
            this.vehicle = vehicle;
            this.index = index;
            Distance = hop.Distance;
            Range = hop.Range;
            Vehicle = hop.ToVehicle == null ? null : new Vehicle (hop.ToVehicle);
            GroundStation = hop.ToStation?.Key;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (CommsLink other)
        {
            return !ReferenceEquals (other, null) && vehicle.Equals (other.vehicle) && index == other.index &&
                Distance.Equals (other.Distance) && Range.Equals (other.Range);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return vehicle.GameObjectState; }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (vehicle).And (index).And (Distance).And (Range);
        }

        /// <summary>
        /// The length of the link, in meters.
        /// </summary>
        [KRPCProperty]
        public double Distance { get; }

        /// <summary>
        /// The longest the link can be, in meters.
        /// </summary>
        [KRPCProperty]
        public double Range { get; }

        /// <summary>
        /// The vehicle at the far end of the link, or <c>null</c> if it ends at a ground station.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Vehicle Vehicle { get; }

        /// <summary>
        /// The name of the ground station at the far end of the link, or <c>null</c> if it ends
        /// at a vehicle.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public string GroundStation { get; }
    }
}
