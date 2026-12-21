using System;
using System.Collections.Generic;
using KRPC.KSA.Utils;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// A vehicle's signal to a ground station, through the game's comms network. Obtained from
    /// <see cref="Vehicle.Comms"/>.
    /// </summary>
    /// <remarks>
    /// The game finds the signal of each vehicle once per simulation step, while
    /// <see cref="KSA.SignalRequired"/> is true. A client controls a vehicle whatever its signal, until it disconnects.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class Comms : Equatable<Comms>, IGameObjectState
    {
        // The most links the game keeps in a path home
        const int MaxHops = 64;

        readonly global::KSA.Vehicle vehicle;

        internal Comms (global::KSA.Vehicle vehicle)
        {
            this.vehicle = vehicle;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Comms other)
        {
            return !ReferenceEquals (other, null) && ReferenceEquals (vehicle, other.vehicle);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return Vehicles.StateOf (vehicle); }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return vehicle.GetHashCode ();
        }

        global::KSA.Vehicle InternalVehicle {
            get { return new Vehicle (vehicle).InternalVehicle; }
        }

        CommsSignal Signal {
            get { return CommsNetwork.Explain (InternalVehicle); }
        }

        /// <summary>
        /// Whether the vehicle has a signal to a ground station. True while
        /// <see cref="KSA.SignalRequired"/> is false.
        /// </summary>
        [KRPCProperty]
        public bool CanCommunicate {
            get {
                var status = Signal.Status;
                return status == global::KSA.SignalStatus.Connected || status == global::KSA.SignalStatus.NotTracked;
            }
        }

        /// <summary>
        /// Whether the vehicle has a signal, or why not.
        /// </summary>
        [KRPCProperty]
        public SignalStatus SignalStatus {
            get { return (SignalStatus)Signal.Status; }
        }

        /// <summary>
        /// The name of the ground station the signal reaches, or <c>null</c> if it has none.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public string GroundStation {
            get {
                var signal = Signal;
                return signal.Status == global::KSA.SignalStatus.Connected ? signal.Station?.Key : null;
            }
        }

        /// <summary>
        /// The vehicle the signal passes through first, or <c>null</c> if it goes straight to a
        /// ground station.
        /// </summary>
        /// <remarks>
        /// For a vehicle without signal, this is the relay its signal came closest to reaching.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public Vehicle Relay {
            get {
                var via = Signal.Via;
                return via == null ? null : new Vehicle (via);
            }
        }

        /// <summary>
        /// The body that blocks the signal, or <c>null</c> if none does.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Body Occluder {
            get {
                var occluder = Signal.Occluder;
                return occluder == null ? null : new Body (occluder);
            }
        }

        /// <summary>
        /// The number of links from the vehicle to the ground station. Zero without a signal.
        /// </summary>
        [KRPCProperty]
        public int Hops {
            get {
                var signal = Signal;
                return signal.Status == global::KSA.SignalStatus.Connected ? signal.Hops : 0;
            }
        }

        /// <summary>
        /// The distance at which the vehicle's best antenna reaches a ground station, in meters.
        /// Zero if the vehicle has no antenna.
        /// </summary>
        /// <remarks>
        /// The range follows the comms rules, such as <see cref="KSA.CommsRangeScale"/>.
        /// </remarks>
        [KRPCProperty]
        public double RangeToGround {
            get {
                var best = 0.0;
                foreach (var antenna in InternalVehicle.Parts.Modules.Get<global::KSA.Antenna> ())
                    best = Math.Max (best, antenna.RangePowerMeters);
                return best == 0 ? 0 : Antenna.GroundRange (best);
            }
        }

        /// <summary>
        /// The number of vehicles whose signal passes through this vehicle.
        /// </summary>
        [KRPCProperty]
        public int RelayingFor {
            get { return CommsNetwork.RelayingFor (InternalVehicle); }
        }

        /// <summary>
        /// The links from the vehicle to its ground station, in order. Empty without a signal.
        /// </summary>
        [KRPCProperty]
        public IList<CommsLink> Path {
            get {
                var v = InternalVehicle;
                if (CommsNetwork.Explain (v).Status != global::KSA.SignalStatus.Connected)
                    return new List<CommsLink> ();
                var hops = new CommsHop [MaxHops];
                var count = Math.Min (CommsNetwork.PathHome (v, hops.AsSpan ()), MaxHops);
                var origin = new Vehicle (v);
                var links = new List<CommsLink> (count);
                for (var i = 0; i < count; i++)
                    links.Add (new CommsLink (origin, i, hops [i]));
                return links;
            }
        }
    }
}
