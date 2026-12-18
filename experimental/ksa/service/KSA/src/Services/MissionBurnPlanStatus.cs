using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The outcome of planning the burns of a mission. See <see cref="Mission.PlanBurns"/>.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum MissionBurnPlanStatus
    {
        /// <summary>
        /// Burns are planned for every step.
        /// </summary>
        Complete,
        /// <summary>
        /// Planning stopped at a landing, which the planner leaves to the pilot.
        /// </summary>
        StoppedAtLand,
        /// <summary>
        /// The path lands short of the destination.
        /// </summary>
        LandingMissesDestination,
        /// <summary>
        /// Planning stopped at an aerobrake, which changes the orbit in a way the planner cannot predict.
        /// </summary>
        StoppedAtAerobrake,
        /// <summary>
        /// A step cannot be planned.
        /// </summary>
        StepNotPlannable,
        /// <summary>
        /// No transfer to the next body was found.
        /// </summary>
        NoUsableTransfer,
        /// <summary>
        /// A correction burn could not be planned.
        /// </summary>
        CorrectionFailed,
        /// <summary>
        /// The path misses the target body.
        /// </summary>
        MissesTarget,
        /// <summary>
        /// No path leads on from a step.
        /// </summary>
        NoPathOnward,
        /// <summary>
        /// The planning was canceled.
        /// </summary>
        Canceled,
        /// <summary>
        /// The planner failed.
        /// </summary>
        Failed,
        /// <summary>
        /// The step under way misses its target.
        /// </summary>
        UnderWayMisses
    }
}
