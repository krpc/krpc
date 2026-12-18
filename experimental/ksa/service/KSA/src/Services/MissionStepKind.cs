using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The kind of a step of a mission. See <see cref="MissionStep.Kind"/>.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum MissionStepKind
    {
        /// <summary>
        /// Launch into low orbit.
        /// </summary>
        Launch,
        /// <summary>
        /// Transfer to another body.
        /// </summary>
        Transfer,
        /// <summary>
        /// Capture into orbit on arrival.
        /// </summary>
        Capture,
        /// <summary>
        /// Land on the body.
        /// </summary>
        Land,
        /// <summary>
        /// Stay at the body.
        /// </summary>
        Stay,
        /// <summary>
        /// Fly past the body.
        /// </summary>
        Flyby,
        /// <summary>
        /// A mission with a length set by the player. See <see cref="Mission.Custom"/>.
        /// </summary>
        Custom
    }
}
