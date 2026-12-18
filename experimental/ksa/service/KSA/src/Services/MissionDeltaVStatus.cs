using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// How the delta-V of a mission step was found. See <see cref="MissionStep.DeltaVStatus"/>.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum MissionDeltaVStatus
    {
        /// <summary>
        /// Worked out from the orbits of the step.
        /// </summary>
        Worked,
        /// <summary>
        /// Set for the step. See <see cref="MissionStep.DeltaV"/>.
        /// </summary>
        Typed,
        /// <summary>
        /// The step needs no burn.
        /// </summary>
        NoBurn,
        /// <summary>
        /// The step slows in the atmosphere.
        /// </summary>
        Aerobraked,
        /// <summary>
        /// The vehicle has no engines to fly the step.
        /// </summary>
        NoEngines,
        /// <summary>
        /// The step goes to another star system.
        /// </summary>
        Interstellar,
        /// <summary>
        /// The body of the step is not in the current star system.
        /// </summary>
        UnknownBody,
        /// <summary>
        /// The vehicle has done the step.
        /// </summary>
        Done,
        /// <summary>
        /// The sum of the burns planned for the step.
        /// </summary>
        FromBurns,
        /// <summary>
        /// The vehicle is flying the step.
        /// </summary>
        UnderWay
    }
}
