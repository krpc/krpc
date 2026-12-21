using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.KSA.Utils;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The mission planned for a vehicle in the game's mission planner. Obtained from
    /// <see cref="Vehicle.Mission"/>.
    /// </summary>
    /// <remarks>
    /// The game times the legs of the mission from the plan, and checks the supplies of each
    /// habitat zone against them. See <see cref="HabitatZone.MissionSupplies"/>.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class Mission : Equatable<Mission>, IGameObjectState
    {
        readonly Vehicle vehicle;

        internal Mission (Vehicle vehicle)
        {
            this.vehicle = vehicle;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Mission other)
        {
            return !ReferenceEquals (other, null) && vehicle.Equals (other.vehicle);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get {
                var state = vehicle.GameObjectState;
                if (state != GameObjectState.Live)
                    return state;
                return vehicle.InternalVehicle.Parts.VehicleMission == null ? GameObjectState.Destroyed : GameObjectState.Live;
            }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return vehicle.GetHashCode ();
        }

        internal VehicleMissionPlan Plan {
            get {
                return vehicle.InternalVehicle.Parts.VehicleMission ??
                    throw new Service.KRPC.ObjectDestroyedException ("The vehicle no longer has a mission");
            }
        }

        IParentBody Home {
            get {
                return VehicleMissionSteps.FindHome (Plan) ??
                    throw new InvalidOperationException ("No star system is loaded");
            }
        }

        // The time of each step, as planned
        internal VehicleMissionStepTime[] StepTimes {
            get {
                var plan = Plan;
                var home = Home;
                plan.EnsureSteps (home);
                var times = new VehicleMissionStepTime [plan.Steps.Count];
                VehicleMissionTiming.Compute (plan, home, VehicleMissionSteps.FindInSystem, times);
                return times;
            }
        }

        internal static void CheckNotNegative (double value, string quantity)
        {
            if (!(value >= 0) || double.IsInfinity (value))
                throw new ArgumentOutOfRangeException (nameof (value), "The " + quantity + " is not a positive number");
        }

        static void CheckEnum<T> (T value) where T : struct, Enum
        {
            if (!Enum.IsDefined (value))
                throw new ArgumentOutOfRangeException (nameof (value));
        }

        // Rewrite the steps from the quick plan, as the game's mission picker does
        void WriteQuickPlan (Action<VehicleMissionPlan> change)
        {
            var plan = Plan;
            plan.Custom = false;
            change (plan);
            VehicleMissionSteps.WriteQuickPlan (plan);
        }

        // The legs as planned
        internal VehicleMissionLegs PlannedLegs {
            get { return VehicleMissionPicker.ComputeLegs (Plan); }
        }

        // The legs left, as the life support window's "as planned" timing counts them
        internal VehicleMissionLegs RemainingLegs {
            get {
                var plan = Plan;
                return VehicleMissionProgress.AsPlanned (
                    PlannedLegs, Universe.GetElapsedTime (), plan.FindStartTime (vehicle.InternalVehicle.LaunchGameTime), plan);
            }
        }

        /// <summary>
        /// Where the mission goes.
        /// </summary>
        /// <remarks>
        /// The destination, <see cref="Arrival"/> and <see cref="Trip"/> are the inputs of the
        /// game's quick plan, which writes the mission's steps. Setting one of them rewrites the
        /// steps, and clears <see cref="Custom"/> and <see cref="Edited"/>. A plan whose steps
        /// were edited can differ from them.
        /// </remarks>
        [KRPCProperty]
        public MissionDestination Destination {
            get { return (MissionDestination)Plan.Destination; }
            set {
                CheckEnum (value);
                WriteQuickPlan (plan => plan.Destination = (VehicleMissionDestination)value);
            }
        }

        /// <summary>
        /// The body the mission goes to, or <c>null</c> if it has no destination. For a low
        /// orbit, this is the body the mission starts from.
        /// </summary>
        /// <remarks>
        /// Setting a body sets <see cref="Destination"/> to the body, and rewrites the steps.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public Body Body {
            get {
                var plan = Plan;
                var system = Universe.CurrentSystem;
                switch (plan.Destination) {
                case VehicleMissionDestination.LowOrbit:
                    var home = VehicleMissionSteps.FindHome (plan) ?? system?.HomeBody;
                    if (home == null)
                        return null;
                    var start = VehicleMissionSteps.FindStartBody (plan, home, VehicleMissionSteps.FindInSystem);
                    return start == null ? null : new Body (start);
                case VehicleMissionDestination.Body:
                    if (system != null && system.All.TryGet (plan.BodyId, out Astronomical body) && body is IParentBody parent)
                        return new Body (parent);
                    return null;
                default:
                    return null;
                }
            }
            set {
                if (value == null)
                    throw new ArgumentNullException (nameof (value));
                WriteQuickPlan (plan => {
                    plan.Destination = VehicleMissionDestination.Body;
                    plan.BodyId = value.InternalBody.Id;
                });
            }
        }

        /// <summary>
        /// What the mission does at its destination.
        /// </summary>
        [KRPCProperty]
        public MissionArrival Arrival {
            get { return (MissionArrival)Plan.Arrival; }
            set {
                CheckEnum (value);
                WriteQuickPlan (plan => plan.Arrival = (VehicleMissionArrival)value);
            }
        }

        /// <summary>
        /// Whether the mission comes back.
        /// </summary>
        [KRPCProperty]
        public MissionTrip Trip {
            get { return (MissionTrip)Plan.Trip; }
            set {
                CheckEnum (value);
                WriteQuickPlan (plan => plan.Trip = (VehicleMissionTrip)value);
            }
        }

        /// <summary>
        /// Whether the mission has a length set by the player, in place of legs timed from
        /// its destination. See <see cref="CustomLength"/>.
        /// </summary>
        /// <remarks>
        /// Setting it rewrites the steps. A mission made custom keeps its planned length.
        /// </remarks>
        [KRPCProperty]
        public bool Custom {
            get { return Plan.Custom; }
            set {
                var legs = PlannedLegs;
                WriteQuickPlan (plan => {
                    if (value && legs.Status == VehicleMissionLegsStatus.Planned)
                        plan.CustomLength = legs.Total;
                    else if (value && plan.CustomLength <= UniverseTime.Zero)
                        plan.CustomLength = new UniverseTime (VehicleMissionPlan.DEFAULT_STAY_SECONDS);
                    plan.Custom = value;
                });
            }
        }

        /// <summary>
        /// The length of a mission with <see cref="Custom"/> set, in seconds.
        /// </summary>
        [KRPCProperty]
        public float CustomLength {
            get { return (float)Plan.CustomLength.Seconds (); }
            set {
                CheckNotNegative (value, "length");
                Plan.CustomLength = new UniverseTime (value);
            }
        }

        /// <summary>
        /// The time planned at each destination, in seconds.
        /// </summary>
        /// <remarks>
        /// The game rounds a stay before a return up to the next transfer window home. See
        /// <see cref="StayTime"/>. A stay step can set its own length.
        /// </remarks>
        [KRPCProperty]
        public float Stay {
            get { return (float)Plan.Stay.Seconds (); }
            set {
                CheckNotNegative (value, "length");
                Plan.Stay = new UniverseTime (value);
            }
        }

        /// <summary>
        /// Whether the game can time the legs of the mission. A mission with no destination,
        /// or a flyby with no way back, cannot be timed.
        /// </summary>
        /// <remarks>
        /// The leg times are zero when this is false.
        /// </remarks>
        [KRPCProperty]
        public bool Feasible {
            get { return PlannedLegs.Status == VehicleMissionLegsStatus.Planned; }
        }

        /// <summary>
        /// The planned time of the way out, in seconds.
        /// </summary>
        [KRPCProperty]
        public float OutTime {
            get { return (float)PlannedLegs.Out.Seconds (); }
        }

        /// <summary>
        /// The planned time at the destination, in seconds.
        /// </summary>
        [KRPCProperty]
        public float StayTime {
            get { return (float)PlannedLegs.Stay.Seconds (); }
        }

        /// <summary>
        /// The planned time of the way back, in seconds. Zero for a one way trip.
        /// </summary>
        [KRPCProperty]
        public float BackTime {
            get { return (float)PlannedLegs.Back.Seconds (); }
        }

        /// <summary>
        /// The time from arriving at the destination until the next transfer window home, in
        /// seconds. Zero when there is no wait.
        /// </summary>
        [KRPCProperty]
        public float ReturnWait {
            get { return (float)PlannedLegs.ReturnWait.Seconds (); }
        }

        /// <summary>
        /// The planned length of the mission, in seconds.
        /// </summary>
        [KRPCProperty]
        public float TotalTime {
            get { return (float)PlannedLegs.Total.Seconds (); }
        }

        /// <summary>
        /// The time left in the mission, in seconds.
        /// </summary>
        /// <remarks>
        /// Each leg is timed as planned, counted from the start of the plan, until the vehicle
        /// arrives, leaves or returns home. The real times are used from then on. A plan starts
        /// at the vehicle's launch, or where the player last planned it from in flight.
        /// </remarks>
        [KRPCProperty]
        public float TimeLeft {
            get { return (float)RemainingLegs.Total.Seconds (); }
        }

        /// <summary>
        /// The universal time the vehicle arrived at the destination body, in seconds. Not a
        /// number until it has.
        /// </summary>
        /// <remarks>
        /// The game records the arrival for a mission to another body: on entering its sphere
        /// of influence for a flyby, on capture into orbit for an orbit, and on touchdown for a
        /// landing.
        /// </remarks>
        [KRPCProperty]
        public double ArrivalUT {
            get { return Plan.ArrivedAt?.Seconds () ?? double.NaN; }
        }

        /// <summary>
        /// The universal time the vehicle left the destination body, in seconds. Not a number
        /// until it has.
        /// </summary>
        [KRPCProperty]
        public double DepartureUT {
            get { return Plan.LeftAt?.Seconds () ?? double.NaN; }
        }

        /// <summary>
        /// The universal time the vehicle landed or splashed down at the end of its trip home,
        /// in seconds. Not a number until it has.
        /// </summary>
        /// <remarks>
        /// The game records the return for a return trip to another body. The trip home ends at
        /// the body the mission returns to, by default the body it launched from.
        /// </remarks>
        [KRPCProperty]
        public double ReturnUT {
            get { return Plan.ReturnedAt?.Seconds () ?? double.NaN; }
        }

        /// <summary>
        /// The steps of the mission.
        /// </summary>
        [KRPCProperty]
        public IList<MissionStep> Steps {
            get {
                var plan = Plan;
                plan.EnsureSteps (Home);
                return Enumerable.Range (0, plan.Steps.Count).Select (index => new MissionStep (this, index)).ToList ();
            }
        }

        /// <summary>
        /// The first step the vehicle has not done, or <c>null</c> if it has done them all.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public MissionStep CurrentStep {
            get {
                var plan = Plan;
                plan.EnsureSteps (Home);
                var index = VehicleMissionProgress.FindCurrentStep (plan);
                return index < 0 ? null : new MissionStep (this, index);
            }
        }

        /// <summary>
        /// Whether the steps were edited since the quick plan wrote them.
        /// </summary>
        [KRPCProperty]
        public bool Edited {
            get { return Plan.Edited; }
        }

        /// <summary>
        /// Whether the game corrects the planned burns of the mission as the vehicle flies.
        /// </summary>
        [KRPCProperty]
        public bool CorrectAutomatically {
            get { return Plan.CorrectAutomatically; }
            set { Plan.CorrectAutomatically = value; }
        }

        /// <summary>
        /// The body the mission returns to, by default the body it launched from.
        /// </summary>
        /// <remarks>
        /// Setting it rewrites the trip home. Throws an exception if the body is not in the
        /// current star system.
        /// </remarks>
        [KRPCProperty]
        public Body ReturnTo {
            get { return new Body (VehicleMissionSteps.FindReturn (Plan, Home, VehicleMissionSteps.FindInSystem)); }
            set {
                if (value == null)
                    throw new ArgumentNullException (nameof (value));
                var plan = Plan;
                var home = Home;
                var id = value.InternalBody.Id;
                var change = VehicleMissionSteps.SetReturnTo (plan, home, id, VehicleMissionSteps.FindInSystem);
                if (change == VehicleMissionReturnChange.UnknownBody)
                    throw new ArgumentException ("The body is not in the current star system");
                // The game leaves the plan as it is when the trip home starts at the body, which
                // keeps a return elsewhere set before
                if (change == VehicleMissionReturnChange.AlreadyThere) {
                    plan.ReturnTo = id == home.Id ? string.Empty : id;
                    if (!plan.Edited)
                        VehicleMissionSteps.WriteQuickPlan (plan, home);
                }
            }
        }

        /// <summary>
        /// The universal time the plan starts, in seconds. This is the vehicle's launch, or the
        /// time of <see cref="PlanFromHere"/>.
        /// </summary>
        [KRPCProperty]
        public double StartUT {
            get { return Plan.FindStartTime (vehicle.InternalVehicle.LaunchGameTime).Seconds (); }
        }

        /// <summary>
        /// Whether the plan starts from where the vehicle was at <see cref="StartUT"/>, rather
        /// than from its launch.
        /// </summary>
        [KRPCProperty]
        public bool PlannedFromHere {
            get { return Plan.Start != null; }
        }

        /// <summary>
        /// Start the plan from where the vehicle is now, and rewrite its steps from the quick
        /// plan.
        /// </summary>
        /// <remarks>
        /// Clears <see cref="ArrivalUT"/>, <see cref="DepartureUT"/> and <see cref="ReturnUT"/>.
        /// Throws an exception if the vehicle is leaving its body, or is in a suborbital flight.
        /// </remarks>
        [KRPCMethod]
        public void PlanFromHere ()
        {
            var fix = VehicleMissionStarts.ReadFix (vehicle.InternalVehicle, Universe.GetElapsedTime ());
            var snapshot = VehicleMissionStarts.Classify (in fix);
            if (snapshot.Status == VehicleMissionSnapshotStatus.Leaving)
                throw new InvalidOperationException ("The vehicle is leaving its body");
            if (snapshot.Status == VehicleMissionSnapshotStatus.NotInOrbit)
                throw new InvalidOperationException ("The vehicle is not in orbit");
            VehicleMissionStarts.PlanFromHere (Plan, VehicleMissionStarts.ToStart (in fix, snapshot.Situation), Home);
        }

        /// <summary>
        /// Start the plan from the vehicle's launch, and rewrite its steps from the quick plan.
        /// </summary>
        [KRPCMethod]
        public void PlanFromLaunch ()
        {
            VehicleMissionStarts.PlanFromLaunch (Plan, Home);
        }

        int IndexOf (MissionStep after)
        {
            if (after == null)
                return -1;
            if (!after.Equals (new MissionStep (this, after.Index)) || after.GameObjectState != GameObjectState.Live)
                throw new ArgumentException ("The step is not a step of the mission");
            return after.Index;
        }

        /// <summary>
        /// Add a visit to a body: a transfer to it and the steps of the arrival.
        /// </summary>
        /// <returns>The last step of the visit.</returns>
        /// <param name="body">The body.</param>
        /// <param name="arrival">What the visit does at the body.</param>
        /// <param name="after">The step to add the visit after, or <c>null</c> for before the
        /// trip home.</param>
        [KRPCMethod]
        public MissionStep AddDestination (Body body, MissionArrival arrival, MissionStep after = null)
        {
            if (body == null)
                throw new ArgumentNullException (nameof (body));
            CheckEnum (arrival);
            var index = VehicleMissionSteps.InsertDestination (
                Plan, Home, body.InternalBody.Id, (VehicleMissionArrival)arrival, IndexOf (after));
            return new MissionStep (this, index);
        }

        /// <summary>
        /// Add a step at the body the plan is at.
        /// </summary>
        /// <returns>The new step.</returns>
        /// <param name="kind">The kind of step.</param>
        /// <param name="after">The step to add it after, or <c>null</c> for the end of the
        /// plan.</param>
        /// <remarks>
        /// Throws an exception if the plan cannot take the kind of step at that place, such as
        /// a landing during a flyby. Use <see cref="AddDestination"/> for a transfer to a body.
        /// </remarks>
        [KRPCMethod]
        public MissionStep AddStep (MissionStepKind kind, MissionStep after = null)
        {
            CheckEnum (kind);
            var plan = Plan;
            var home = Home;
            plan.EnsureSteps (home);
            var gameKind = (VehicleMissionStepKind)kind;
            var index = IndexOf (after);
            var at = VehicleMissionSteps.FindInsertAt (plan.Steps, index, gameKind);
            var situation = VehicleMissionSteps.FindPlaceAt (plan, home, at).Situation;
            if (gameKind == VehicleMissionStepKind.Transfer || !VehicleMissionSteps.KindsAt (situation).Contains (gameKind))
                throw new InvalidOperationException ("The plan cannot take a " + kind + " step there");
            return new MissionStep (this, VehicleMissionSteps.InsertStep (plan, home, index, gameKind));
        }

        internal MissionDeltaV DeltaVResult {
            get { return MissionDeltaV.Compute (vehicle.InternalVehicle, Plan, Home); }
        }

        /// <summary>
        /// The delta-V the mission needs, with the margin, in <unit>m/s</unit>.
        /// </summary>
        /// <remarks>
        /// Each step is worked out as the game's mission planner does, with the thrust and
        /// exhaust speed of the stages in air for launches and landings. Steps done, and steps
        /// with planned burns, count as the planner counts them in flight.
        /// </remarks>
        [KRPCProperty]
        public float DeltaV {
            get { return (float)DeltaVResult.Result.Needed; }
        }

        /// <summary>
        /// The delta-V the vehicle's stages carry for the mission, in <unit>m/s</unit>.
        /// </summary>
        [KRPCProperty]
        public float DeltaVCarried {
            get { return (float)DeltaVResult.Result.Carried; }
        }

        /// <summary>
        /// The delta-V the mission needs beyond what the stages carry, in <unit>m/s</unit>.
        /// Zero when the stages carry enough.
        /// </summary>
        [KRPCProperty]
        public float DeltaVShort {
            get { return (float)DeltaVResult.Result.Short; }
        }

        /// <summary>
        /// The margin added to the delta-V of each step, as a fraction, e.g. 0.1 for ten
        /// percent. The game's settings set it.
        /// </summary>
        [KRPCProperty]
        public float DeltaVMargin {
            get { return (float)(MissionDeltaV.MarginScale - 1); }
        }

        /// <summary>
        /// The delta-V each stage delivers on the mission, in <unit>m/s</unit>, keyed by the
        /// stage's sequence number.
        /// </summary>
        /// <remarks>
        /// A stage that fires in air delivers less than in vacuum. See
        /// <see cref="StageVacuumDeltaV"/> and <see cref="Part.Sequence"/>.
        /// </remarks>
        [KRPCProperty]
        public IDictionary<int, float> StageDeltaV {
            get {
                var deltaV = DeltaVResult;
                var delivered = deltaV.Result.Delivered;
                var stages = deltaV.Stages;
                var result = new Dictionary<int, float> ();
                for (int i = 0; i < stages.Length && i < delivered.Length; i++)
                    result [stages [i].Number] = (float)delivered [i];
                return result;
            }
        }

        /// <summary>
        /// The delta-V of each stage in vacuum, in <unit>m/s</unit>, keyed by the stage's
        /// sequence number.
        /// </summary>
        [KRPCProperty]
        public IDictionary<int, float> StageVacuumDeltaV {
            get { return DeltaVResult.Stages.ToDictionary (stage => stage.Number, stage => (float)stage.DeltaV); }
        }

        /// <summary>
        /// Plan the burns of the steps ahead, as the game's mission planner does. Completes
        /// once the planner has finished, and returns how far it got.
        /// </summary>
        /// <remarks>
        /// The planner stops at the next landing or aerobrake. The burns it plans are held as a
        /// preview, until <see cref="CreateBurns"/> adds them to the vehicle. The game holds one
        /// preview for every vehicle, so planning discards the preview of another vehicle, and
        /// the mission planner window shares it. Throws an exception if the vehicle is on the
        /// ground, has not done its launch step, or has no steps ahead.
        /// </remarks>
        [KRPCMethod]
        public Operation<MissionBurnPlanStatus> PlanBurns ()
        {
            var internalVehicle = vehicle.InternalVehicle;
            var plan = Plan;
            var home = Home;
            plan.EnsureSteps (home);
            switch (VehicleMissionFlight.FindGate (internalVehicle, plan)) {
            case VehicleMissionBurnsGate.NoSteps:
                throw new InvalidOperationException ("The mission has no steps");
            case VehicleMissionBurnsGate.Finished:
                throw new InvalidOperationException ("The vehicle has done every step");
            case VehicleMissionBurnsGate.OnGround:
                throw new InvalidOperationException ("The vehicle is on the ground");
            case VehicleMissionBurnsGate.LaunchFirst:
                throw new InvalidOperationException ("The vehicle has not done its launch step");
            }
            switch (VehicleMissionFlight.StartPlanning (internalVehicle, plan, home, null)) {
            case VehicleMissionPlanningStart.NothingToPlan:
                throw new InvalidOperationException ("The mission has no burns to plan");
            case VehicleMissionPlanningStart.UnknownBody:
                throw new InvalidOperationException ("A body of the mission is not in the current star system");
            }
            var planning = VehicleMissionFlight.Planning;
            return Operation.Of<MissionBurnPlanStatus> (
                Waits.Returning (WaitForPlanning (planning), () => (MissionBurnPlanStatus)planning.Result.Status));
        }

        // The planner runs on the thread pool, and sets its result when done or cancelled
        static IEnumerable<Step> WaitForPlanning (VehicleMissionBurnPlanning planning)
        {
            while (planning.Result == null)
                yield return Step.Next;
        }

        VehicleMissionBurnPlanning Planning {
            get {
                var planning = VehicleMissionFlight.Planning;
                return planning != null && planning.Vehicle == vehicle.InternalVehicle ? planning : null;
            }
        }

        /// <summary>
        /// The number of burns in the preview of <see cref="PlanBurns"/>.
        /// </summary>
        /// <remarks>
        /// Zero while the burns are being planned, and when the vehicle has no preview.
        /// </remarks>
        [KRPCProperty]
        public int PlannedBurnCount {
            get { return Planning?.Result?.Burns.Count ?? 0; }
        }

        /// <summary>
        /// Add the burns of the preview of <see cref="PlanBurns"/> to the vehicle, in place of
        /// the burns created for the mission before. Completes once the vehicle has them.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the vehicle has no preview with burns, or if the vehicle's
        /// path has changed or a burn time has passed since the burns were planned. See
        /// <see cref="Burn.MissionStep"/>.
        /// </remarks>
        [KRPCMethod]
        public Operation CreateBurns ()
        {
            var planning = Planning ?? throw new InvalidOperationException ("The vehicle has no burns planned");
            var result = planning.Result ?? throw new InvalidOperationException ("The burns are still being planned");
            if (result.Burns.Count == 0)
                throw new InvalidOperationException ("The planner found no burns");
            switch (VehicleMissionFlight.CheckPreview (planning)) {
            case VehicleMissionPreviewState.PathChanged:
                throw new InvalidOperationException ("The vehicle's path has changed since the burns were planned");
            case VehicleMissionPreviewState.BurnPassed:
                throw new InvalidOperationException ("A planned burn has passed");
            }
            VehicleMissionFlight.CreateBurns ();
            var internalVehicle = vehicle.InternalVehicle;
            var count = result.Burns.Count;
            // The old burns can match the new count until the queued edits apply, at the
            // start of the next frame
            return Operation.Of (new [] { Step.Next }.Concat (
                Waits.Until (() => VehicleMissionFlight.CountPlannerBurns (internalVehicle) == count)));
        }

        /// <summary>
        /// Discard the preview of <see cref="PlanBurns"/>, and stop the planner if it is running.
        /// </summary>
        [KRPCMethod]
        public void DiscardBurns ()
        {
            if (Planning != null)
                VehicleMissionFlight.Discard ();
        }

        /// <summary>
        /// Remove the vehicle's burns created for the mission, and stop the game correcting
        /// them. Completes once the vehicle no longer has them.
        /// </summary>
        [KRPCMethod]
        public Operation RemoveBurns ()
        {
            var internalVehicle = vehicle.InternalVehicle;
            VehicleMissionFlight.DeletePlannerBurns (internalVehicle);
            return Operation.Of (Waits.Until (() => VehicleMissionFlight.CountPlannerBurns (internalVehicle) == 0));
        }
    }
}
