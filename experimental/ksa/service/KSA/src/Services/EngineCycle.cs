using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// How an engine feeds propellant to its combustion chamber. See <see cref="Engine.Cycle" />.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum EngineCycle
    {
        /// <summary>
        /// The game does not model the feed, as for a solid rocket motor.
        /// </summary>
        NotModeled,
        /// <summary>
        /// Tank pressure drives the propellant.
        /// </summary>
        PressureFed,
        /// <summary>
        /// Pumps driven by a turbine, which a gas generator drives.
        /// </summary>
        GasGenerator
    }
}
