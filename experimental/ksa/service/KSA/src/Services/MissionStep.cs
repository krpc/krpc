using System;
using KRPC.KSA.Utils;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// A step of a mission, such as a transfer, a capture or a stay. Obtained from
    /// <see cref="Mission.Steps"/>.
    /// </summary>
    /// <remarks>
    /// A step is identified by its place in the plan. Adding or removing a step before it
    /// moves it to another step.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class MissionStep : Equatable<MissionStep>, IGameObjectState
    {
        readonly Mission mission;

        internal MissionStep (Mission mission, int index)
        {
            this.mission = mission;
            Index = index;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (MissionStep other)
        {
            return !ReferenceEquals (other, null) && mission.Equals (other.mission) && Index == other.Index;
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get {
                var state = mission.GameObjectState;
                if (state != GameObjectState.Live)
                    return state;
                return Index < mission.Plan.Steps.Count ? GameObjectState.Live : GameObjectState.Destroyed;
            }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (mission).And (Index);
        }

        /// <summary>
        /// The place of the step in the plan, counting from zero.
        /// </summary>
        [KRPCProperty]
        public int Index { get; }

        VehicleMissionStep Step {
            get {
                var steps = mission.Plan.Steps;
                return Index < steps.Count ? steps [Index] :
                    throw new Service.KRPC.ObjectDestroyedException ("The mission no longer has the step");
            }
        }

        IParentBody InternalBody {
            get { return VehicleMissionSteps.FindInSystem (Step.Body); }
        }

        /// <summary>
        /// The kind of step.
        /// </summary>
        [KRPCProperty]
        public MissionStepKind Kind {
            get { return (MissionStepKind)Step.Kind; }
        }

        /// <summary>
        /// The body of the step, or <c>null</c> if the body is not in the current star system.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Body Body {
            get {
                var body = InternalBody;
                return body == null ? null : new Body (body);
            }
        }

        /// <summary>
        /// The length of a stay step, in seconds. Throws an exception if the step is not a stay.
        /// </summary>
        /// <remarks>
        /// A stay is <see cref="Mission.Stay"/> long until a length is set. See
        /// <see cref="ResetStayLength"/>.
        /// </remarks>
        [KRPCProperty]
        public float StayLength {
            get {
                var step = StayStep;
                return (float)(step.Length ?? mission.Plan.Stay).Seconds ();
            }
            set {
                Mission.CheckNotNegative (value, "length");
                Edit (StayStep, step => step.Length = new UniverseTime (value));
            }
        }

        // A change to the step, which marks the plan edited
        void Edit (VehicleMissionStep step, Action<VehicleMissionStep> change)
        {
            change (step);
            mission.Plan.Edited = true;
        }

        VehicleMissionStep StayStep {
            get {
                var step = Step;
                return step.Kind == VehicleMissionStepKind.Stay ? step :
                    throw new InvalidOperationException ("The step is not a stay");
            }
        }

        /// <summary>
        /// Set the length of a stay step back to <see cref="Mission.Stay"/>.
        /// </summary>
        [KRPCMethod]
        public void ResetStayLength ()
        {
            Edit (StayStep, step => step.Length = null);
        }

        /// <summary>
        /// The altitude the step arrives at, in meters above the body's mean radius. For an
        /// aerobrake, the altitude the vehicle dips to.
        /// </summary>
        /// <remarks>
        /// Until set, the game picks a low orbit, or for an aerobrake a depth into the
        /// atmosphere. See <see cref="ResetArrivalAltitude"/>.
        /// </remarks>
        [KRPCProperty]
        public double ArrivalAltitude {
            get {
                var step = Step;
                if (step.Altitude.HasValue)
                    return step.Altitude.Value;
                var body = InternalBody;
                return body == null ? double.NaN :
                    VehicleMissionSteps.ArrivalAltitude (step.Kind, step.Aerobrake && VehicleMissionSteps.HasAir (body), body);
            }
            set {
                Mission.CheckNotNegative (value, "altitude");
                Edit (Step, step => step.Altitude = value);
            }
        }

        /// <summary>
        /// Set the arrival altitude of the step back to the game's choice.
        /// </summary>
        [KRPCMethod]
        public void ResetArrivalAltitude ()
        {
            Edit (Step, step => step.Altitude = null);
        }

        /// <summary>
        /// Whether the step slows the vehicle in the body's atmosphere.
        /// </summary>
        /// <remarks>
        /// Setting it throws an exception if the body has no atmosphere, or the step is a
        /// flyby.
        /// </remarks>
        [KRPCProperty]
        public bool Aerobrake {
            get { return Step.Aerobrake; }
            set {
                var step = Step;
                var body = InternalBody;
                if (value && (step.Kind == VehicleMissionStepKind.Flyby || body == null || !VehicleMissionSteps.HasAir (body)))
                    throw new InvalidOperationException ("The step cannot aerobrake");
                Edit (step, s => s.Aerobrake = value);
            }
        }

        VehicleMissionStepTime StepTime {
            get {
                _ = Step;
                return mission.StepTimes [Index];
            }
        }

        /// <summary>
        /// The planned time of the step, in seconds.
        /// </summary>
        [KRPCProperty]
        public float Time {
            get { return (float)StepTime.Seconds; }
        }

        /// <summary>
        /// The time the step waits for a transfer window home, in seconds.
        /// </summary>
        [KRPCProperty]
        public float Wait {
            get { return (float)StepTime.Wait; }
        }

        /// <summary>
        /// The leg of the mission the step is in.
        /// </summary>
        [KRPCProperty]
        public MissionLeg Leg {
            get { return (MissionLeg)StepTime.Leg; }
        }

        /// <summary>
        /// Whether the vehicle has done the step.
        /// </summary>
        [KRPCProperty]
        public bool Done {
            get { return Step.DoneAt.HasValue; }
        }

        /// <summary>
        /// The universal time the vehicle did the step, in seconds. Not a number until it has.
        /// </summary>
        [KRPCProperty]
        public double DoneUT {
            get { return Step.DoneAt?.Seconds () ?? double.NaN; }
        }

        /// <summary>
        /// Remove the step from the plan. Removing a transfer removes the steps of its visit.
        /// </summary>
        [KRPCMethod]
        public void Remove ()
        {
            _ = Step;
            VehicleMissionSteps.RemoveStep (mission.Plan, Index);
        }

        VehicleMissionStepNeed Need {
            get {
                _ = Step;
                var steps = mission.DeltaVResult.Result.Steps;
                return Index < steps.Count ? steps [Index] :
                    new VehicleMissionStepNeed (VehicleMissionDeltaVStatus.UnknownBody, double.NaN, double.NaN, double.NaN, double.NaN);
            }
        }

        /// <summary>
        /// The delta-V the step needs, in <unit>m/s</unit>. Not a number if a body of the
        /// plan, up to this step, is not in the current star system.
        /// </summary>
        /// <remarks>
        /// Setting it fixes the step's delta-V in place of the game's figure. See
        /// <see cref="ResetDeltaV"/>. Throws an exception if the value is negative.
        /// </remarks>
        [KRPCProperty]
        public float DeltaV {
            get { return (float)Need.DeltaV; }
            set {
                Mission.CheckNotNegative (value, "delta-V");
                Edit (Step, step => step.DeltaV = value);
            }
        }

        /// <summary>
        /// Set the delta-V of the step back to the game's figure.
        /// </summary>
        [KRPCMethod]
        public void ResetDeltaV ()
        {
            Edit (Step, step => step.DeltaV = null);
        }

        /// <summary>
        /// How the delta-V of the step was found.
        /// </summary>
        [KRPCProperty]
        public MissionDeltaVStatus DeltaVStatus {
            get { return (MissionDeltaVStatus)Need.Status; }
        }

        /// <summary>
        /// The delta-V of the step with the margin, in <unit>m/s</unit>. See
        /// <see cref="Mission.DeltaVMargin"/>.
        /// </summary>
        [KRPCProperty]
        public float DeltaVWithMargin {
            get { return (float)Need.WithMargin; }
        }

        /// <summary>
        /// The delta-V of the step beyond what the stages have left, in <unit>m/s</unit>.
        /// </summary>
        [KRPCProperty]
        public float DeltaVShort {
            get { return (float)Need.Short; }
        }

        /// <summary>
        /// The thrust to weight ratio of the stage that flies a launch or a powered landing.
        /// Zero if the vehicle has no engines for it, and not a number for other steps.
        /// </summary>
        [KRPCProperty]
        public float TWR {
            get { return (float)Need.Twr; }
        }
    }
}
