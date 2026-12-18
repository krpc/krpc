using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// A place listed in the game's destination registry, such as a body, a biome or a launch
    /// site. Obtained from <see cref="Vehicle.Destinations"/>, <see cref="Vehicle.Firsts"/> or
    /// <see cref="Kitten.Firsts"/>.
    /// </summary>
    /// <remarks>
    /// The game records each visit to a destination by a vehicle, and the first visit by each
    /// kitten.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class Destination : Equatable<Destination>, IGameObjectState
    {
        internal Destination (string id)
        {
            Id = id;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Destination other)
        {
            return !ReferenceEquals (other, null) && Id == other.Id;
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return DestinationRegistry.Find (Id) == null ? GameObjectState.Destroyed : GameObjectState.Live; }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Id.GetHashCode (StringComparison.Ordinal);
        }

        global::KSA.Destination InternalDestination {
            get {
                return DestinationRegistry.Find (Id) ??
                    throw new Service.KRPC.ObjectDestroyedException ("The destination is no longer listed");
            }
        }

        DestinationVisitData Visit {
            get {
                _ = InternalDestination;
                return Universe.CurrentSystem?.Arrivals.Visits.Visits (Id);
            }
        }

        // The destinations whose first visit a vehicle made, latest first
        internal static IList<Destination> FirstsOf (string vehicleId)
        {
            var system = Universe.CurrentSystem;
            if (system == null)
                return new List<Destination> ();
            var visits = new List<DestinationVisitData> ();
            DestinationHistory.VehicleFirsts (system.Arrivals.Visits, vehicleId, visits);
            return visits.Select (visit => new Destination (visit.Destination)).ToList ();
        }

        /// <summary>
        /// The identifier of the destination, such as <c>Earth.Biome.Ocean</c>.
        /// </summary>
        [KRPCProperty]
        public string Id { get; }

        /// <summary>
        /// The name of the destination.
        /// </summary>
        [KRPCProperty]
        public string Name {
            get { return InternalDestination.DisplayName; }
        }

        /// <summary>
        /// The body the destination is on or around, or <c>null</c> if the body is not in the
        /// current star system.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Body Body {
            get {
                var body = VehicleMissionSteps.FindInSystem (InternalDestination.Body.Id);
                return body == null ? null : new Body (body);
            }
        }

        /// <summary>
        /// The kind of place the destination is.
        /// </summary>
        [KRPCProperty]
        public DestinationShape Shape {
            get { return (DestinationShape)InternalDestination.Shape; }
        }

        /// <summary>
        /// The destination this one is in, such as the body of a biome, or <c>null</c> for a
        /// body.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Destination Parent {
            get {
                var parent = InternalDestination.Parent;
                return parent == null ? null : new Destination (parent.Id);
            }
        }

        /// <summary>
        /// The number of visits to the destination by any vehicle.
        /// </summary>
        [KRPCProperty]
        public int VisitCount {
            get { return Visit?.Count ?? 0; }
        }

        /// <summary>
        /// The universal time of the first visit to the destination, in seconds. Not a number
        /// if no vehicle has visited it.
        /// </summary>
        [KRPCProperty]
        public double FirstVisitUT {
            get { return Visit?.First.Time ?? double.NaN; }
        }

        /// <summary>
        /// The universal time of the latest visit to the destination, in seconds. Not a number
        /// if no vehicle has visited it.
        /// </summary>
        [KRPCProperty]
        public double LastVisitUT {
            get { return Visit?.LastTime ?? double.NaN; }
        }

        /// <summary>
        /// The name of the vehicle that made the first visit, or <c>null</c> if no vehicle has
        /// visited the destination. See <see cref="Vehicle.Name"/>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public string FirstVehicle {
            get { return Visit?.First.Vehicle; }
        }

        /// <summary>
        /// The names of the kittens aboard the vehicle on the first visit.
        /// </summary>
        [KRPCProperty]
        public IList<string> FirstCrew {
            get { return Visit?.First.Crew.ToList () ?? new List<string> (); }
        }
    }
}
