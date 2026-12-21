using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// What the player can still do with a probe that loses its signal. See <see cref="KSA.SignalLossControl" />.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum SignalLossControl
    {
        /// <summary>
        /// Burns uploaded while the probe had a signal fly, and nothing else can be controlled.
        /// </summary>
        NoControl,
        /// <summary>
        /// Attitude control only.
        /// </summary>
        AttitudeOnly,
        /// <summary>
        /// Full control.
        /// </summary>
        Full
    }
}
