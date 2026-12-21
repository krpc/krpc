using System;
using System.Runtime.CompilerServices;
using Brutal.Numerics;
using KRPC.KSA.Utils;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// A planned burn, the game's equivalent of a maneuver node. Obtained from
    /// <see cref="Vehicle.Burns"/> or <see cref="Vehicle.AddBurn"/>.
    /// </summary>
    /// <remarks>
    /// The change in velocity is given along the vehicle's orbit at the time of the burn:
    /// prograde, along the orbit normal, and radially outward. An object for a burn throws an
    /// exception once the burn is removed. The flight computer removes a burn it completes
    /// when another burn follows it, and keeps the last one. The game removes a burn that
    /// stops part way, such as when the engines run out of propellant.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class Burn : Equatable<Burn>, IGameObjectState
    {
        readonly global::KSA.Vehicle vehicle;
        readonly global::KSA.Burn burn;

        internal Burn (global::KSA.Vehicle vehicle, global::KSA.Burn burn)
        {
            this.vehicle = vehicle;
            this.burn = burn;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Burn other)
        {
            return !ReferenceEquals (other, null) && ReferenceEquals (burn, other.burn);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return Vehicles.StateOf (vehicle).LeastAlive (InPlan ? GameObjectState.Live : GameObjectState.Destroyed); }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            // The game's burn hashes its time and change in velocity, which change when the
            // burn is edited
            return RuntimeHelpers.GetHashCode (burn);
        }

        FlightComputer Computer {
            get { return new Vehicle (vehicle).InternalVehicle.FlightComputer; }
        }

        // The burn, which throws if it is no longer in the vehicle's burn plan
        global::KSA.Burn InternalBurn {
            get {
                if (!InPlan)
                    throw new Service.KRPC.ObjectDestroyedException ("The burn has been removed");
                return burn;
            }
        }

        // The predicted trajectory after the burn, which the game replaces as it predicts again
        internal FlightPlan FlightPlan {
            get { return InternalBurn.FlightPlan; }
        }

        // A removed burn never returns to the plan
        bool InPlan {
            get {
                if (!Vehicles.Exists (vehicle))
                    return false;
                var plan = vehicle.FlightComputer.BurnPlan;
                for (var i = 0; i < plan.BurnCount; i++) {
                    if (plan.TryGetBurn (i, out var planned) && ReferenceEquals (planned, burn))
                        return true;
                }
                return false;
            }
        }

        // The flight computer's timing, for the burn it executes next once its solver step
        // has timed it
        BurnTarget Target {
            get {
                var computer = Computer;
                var next = computer.BurnPlan.FindFirstExecutableBurn ();
                if (!ReferenceEquals (next, InternalBurn) || computer.Burn == null)
                    return null;
                return computer.Burn.IgnitionTime >= UniverseTime.EndOfTime ? null : computer.Burn;
            }
        }

        internal bool IsTimed {
            get { return Target != null; }
        }

        /// <summary>
        /// The universal time of the burn, in seconds. The burn is centered on this time.
        /// </summary>
        /// <remarks>
        /// Setting it moves the burn along the vehicle's trajectory, as the game's burn
        /// editor does. The change in velocity keeps its prograde, normal and radial parts.
        /// Throws an exception if the time is in the past, or beyond the vehicle's predicted
        /// trajectory.
        /// </remarks>
        [KRPCProperty]
        public double UT {
            get { return InternalBurn.Time.Seconds (); }
            set {
                if (!double.IsFinite (value))
                    throw new ArgumentException ("The time is not a finite number");
                var b = InternalBurn;
                if (!(value > Universe.GetElapsedSeconds ()))
                    throw new ArgumentException ("The time of the burn is not in the future");
                var time = new UniverseTime (value);
                if (new Vehicle (vehicle).InternalVehicle.FlightPlan.TryFindPatch (time) == null)
                    throw new ArgumentException ("The time of the burn is beyond the predicted trajectory");
                b.Time = time;
                Computer.BurnUpdated (b);
            }
        }

        /// <summary>
        /// The time until <see cref="UT"/>, in seconds. Negative once that time has passed.
        /// </summary>
        [KRPCProperty]
        public float TimeTo {
            get { return (float)((InternalBurn.Time - Universe.GetElapsedTime ()).Seconds ()); }
        }

        /// <summary>
        /// The change in velocity in the prograde direction, in meters per second.
        /// </summary>
        [KRPCProperty]
        public float Prograde {
            get { return (float)InternalBurn.DeltaVVlf.X; }
            set { SetDeltaV (0, value); }
        }

        /// <summary>
        /// The change in velocity along the orbit normal, in meters per second.
        /// </summary>
        [KRPCProperty]
        public float Normal {
            get { return (float)InternalBurn.DeltaVVlf.Y; }
            set { SetDeltaV (1, value); }
        }

        /// <summary>
        /// The change in velocity radially outward, in meters per second.
        /// </summary>
        [KRPCProperty]
        public float Radial {
            get { return (float)InternalBurn.DeltaVVlf.Z; }
            set { SetDeltaV (2, value); }
        }

        /// <summary>
        /// The magnitude of the change in velocity, in meters per second.
        /// </summary>
        [KRPCProperty]
        public float DeltaV {
            get { return (float)InternalBurn.DeltaVVlf.Length (); }
        }

        /// <summary>
        /// The change in velocity still to burn, in meters per second. Less than
        /// <see cref="DeltaV"/> once the vehicle has started the burn.
        /// </summary>
        /// <remarks>
        /// The flight computer tracks the progress of the next burn only. For later burns this
        /// is <see cref="DeltaV"/>.
        /// </remarks>
        [KRPCProperty]
        public float RemainingDeltaV {
            get {
                var target = Target;
                return target == null ? DeltaV : target.DeltaVToGoCci.Length ();
            }
        }

        /// <summary>
        /// Whether the burn was planned or last changed while the vehicle had a signal. The
        /// game flies an uploaded burn without signal.
        /// </summary>
        /// <remarks>
        /// A burn a client adds or changes keeps this setting.
        /// </remarks>
        [KRPCProperty]
        public bool Uploaded {
            get { return InternalBurn.Uploaded; }
        }

        /// <summary>
        /// The mission step the burn flies, or <c>null</c> if the mission planner did not
        /// create it or the plan no longer has the step. See <see cref="Mission.CreateBurns"/>.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public MissionStep MissionStep {
            get {
                var step = InternalBurn.VehicleMissionStep;
                var plan = vehicle.Parts.VehicleMission;
                if (!step.HasValue || plan == null || step.Value >= plan.Steps.Count)
                    return null;
                return new MissionStep (new Mission (new Vehicle (vehicle)), step.Value);
            }
        }

        /// <summary>
        /// The universal time at which to start the burn, in seconds. Not a number for a burn
        /// other than the next one, and until the flight computer has timed it.
        /// </summary>
        [KRPCProperty]
        public double IgnitionTime {
            get {
                var target = Target;
                return target == null ? double.NaN : target.IgnitionTime.Seconds ();
            }
        }

        /// <summary>
        /// The time the remaining burn takes with the active engines, in seconds. Not a number
        /// for a burn other than the next one, and until the flight computer has timed it.
        /// </summary>
        [KRPCProperty]
        public float BurnTime {
            get {
                var target = Target;
                return (float)(target == null ? double.NaN : target.BurnDuration);
            }
        }

        /// <summary>
        /// The orbit after the burn.
        /// </summary>
        /// <remarks>
        /// The game predicts it in the solver step after the burn changes, so it reflects a
        /// change to the burn one update later.
        /// </remarks>
        [KRPCProperty]
        public Orbit Orbit {
            get { return new Orbit (this); }
        }

        // The game's cache for its burn editor dose gauge
        static readonly OrbitDoseAverageCache orbitDoseAverages = new OrbitDoseAverageCache ();

        /// <summary>
        /// The radiation dose rate averaged over the orbit after the burn, in sieverts per
        /// second. Not a number if the body has no magnetosphere, or the orbit dips below the
        /// surface.
        /// </summary>
        [KRPCProperty]
        public float OrbitAverageDoseRate {
            get {
                // As the game's burn editor computes it
                var orbit = InternalBurn.GetPostBurnPatch ()?.Orbit;
                if (orbit == null)
                    return (float)double.NaN;
                var dose = Radiation.ComputeOrbitDoseRates (orbit, orbit.Parent.GetPositionEcl (), orbitDoseAverages);
                if (dose.Status != OrbitDoseStatus.Averaged)
                    return (float)double.NaN;
                return (float)dose.Rates.Total.Value ();
            }
        }

        /// <summary>
        /// The reference frame with its origin at the position of the burn, and axes along
        /// the orbit at the time of the burn. The x axis points prograde, the y axis along the
        /// orbit normal and the z axis radially outward, perpendicular to the x axis. The
        /// frame does not move or rotate relative to the body being orbited.
        /// </summary>
        [KRPCProperty]
        public ReferenceFrame ReferenceFrame {
            get { return new ReferenceFrame (this); }
        }

        /// <summary>
        /// The position of the burn, in meters, relative to where the body being orbited is
        /// now.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the position.</param>
        [KRPCMethod]
        public Tuple<double, double, double> Position (ReferenceFrame referenceFrame)
        {
            return Vectors.ToTuple (referenceFrame.PositionFromEcl (PositionEcl));
        }

        /// <summary>
        /// The direction of the change in velocity at the time of the burn, as a unit vector.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the direction.</param>
        [KRPCMethod]
        public Tuple<double, double, double> Direction (ReferenceFrame referenceFrame)
        {
            var directionVlf = InternalBurn.DeltaVVlf.NormalizeOrZero ();
            return Vectors.ToTuple (referenceFrame.DirectionFromEcl (directionVlf.Transform (Vlf2Ecl)));
        }

        /// <summary>
        /// The change in velocity of the burn, in meters per second.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the vector.</param>
        /// <remarks>
        /// The vector has the direction of <see cref="Direction"/> and the length of
        /// <see cref="DeltaV"/>.
        /// </remarks>
        [KRPCMethod]
        public Tuple<double, double, double> BurnVector (ReferenceFrame referenceFrame)
        {
            return Vectors.ToTuple (referenceFrame.DirectionFromEcl (InternalBurn.DeltaVVlf.Transform (Vlf2Ecl)));
        }

        /// <summary>
        /// The change in velocity still to burn, in meters per second.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the vector.</param>
        /// <remarks>
        /// The vector has the length of <see cref="RemainingDeltaV"/>. The flight computer
        /// tracks the progress of the next burn only. For later burns this is
        /// <see cref="BurnVector"/>.
        /// </remarks>
        [KRPCMethod]
        public Tuple<double, double, double> RemainingBurnVector (ReferenceFrame referenceFrame)
        {
            var target = Target;
            if (target == null)
                return BurnVector (referenceFrame);
            var toGoCci = double3.Unpack (target.DeltaVToGoCci);
            var toGoEcl = toGoCci.Transform (new Vehicle (vehicle).InternalVehicle.Orbit.Parent.GetCci2Cce ());
            return Vectors.ToTuple (referenceFrame.DirectionFromEcl (toGoEcl));
        }

        internal IParentBody Body {
            get { return InternalBurn.Patch.Orbit.Parent; }
        }

        internal double3 PositionEcl {
            get {
                var b = InternalBurn;
                var orbit = b.Patch.Orbit;
                var positionCci = orbit.GetStateVectorsAt (b.Time).PositionCci;
                return orbit.Parent.GetPositionEcl () + positionCci.Transform (orbit.Parent.GetCci2Cce ());
            }
        }

        // The prograde, normal and radial axes of the orbit at the time of the burn
        internal doubleQuat Vlf2Ecl {
            get {
                var b = InternalBurn;
                var orbit = b.Patch.Orbit;
                var state = orbit.GetStateVectorsAt (b.Time);
                var vlf2Cci = VehicleReferenceFrameEx.GetVlf2Cci (state.PositionCci, state.VelocityCci)
                    ?? throw new InvalidOperationException ("The burn has no orbital direction");
                return doubleQuat.Concatenate (vlf2Cci, orbit.Parent.GetCci2Cce ());
            }
        }

        /// <summary>
        /// Remove the burn from the vehicle's burn plan.
        /// </summary>
        [KRPCMethod]
        public void Remove ()
        {
            Computer.RemoveBurn (InternalBurn);
        }

        void SetDeltaV (int axis, double value)
        {
            if (!double.IsFinite (value))
                throw new ArgumentException ("The change in velocity is not a finite number");
            var b = InternalBurn;
            var deltaV = b.DeltaVVlf;
            if (axis == 0)
                deltaV.X = value;
            else if (axis == 1)
                deltaV.Y = value;
            else
                deltaV.Z = value;
            b.DeltaVVlf = deltaV;
            Computer.BurnUpdated (b);
        }
    }
}
