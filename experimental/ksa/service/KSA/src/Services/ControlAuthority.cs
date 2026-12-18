using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// How much of a vehicle the player controls. See <see cref="Vehicle.ControlAuthority" />.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum ControlAuthority
    {
        /// <summary>
        /// No control.
        /// </summary>
        None,
        /// <summary>
        /// Burns planned while the vehicle had a signal fly, and nothing else can be controlled.
        /// </summary>
        UploadedBurnsOnly,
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
