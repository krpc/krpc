using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// Whether a vehicle has a signal to a ground station, or why not. See <see cref="Comms.SignalStatus" />.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum SignalStatus
    {
        /// <summary>
        /// The game does not track signals, as <see cref="KSA.SignalRequired" /> is false.
        /// </summary>
        NotTracked,
        /// <summary>
        /// The vehicle has no antenna.
        /// </summary>
        NoAntenna,
        /// <summary>
        /// The vehicle has no signal, for a reason the game has not worked out.
        /// </summary>
        Lost,
        /// <summary>
        /// Every ground station and relay is out of range.
        /// </summary>
        OutOfRange,
        /// <summary>
        /// A body blocks the signal. See <see cref="Comms.Occluder" />.
        /// </summary>
        Occluded,
        /// <summary>
        /// The relay the signal would pass through has no power.
        /// </summary>
        RelayUnpowered,
        /// <summary>
        /// The vehicle has a signal.
        /// </summary>
        Connected
    }
}
