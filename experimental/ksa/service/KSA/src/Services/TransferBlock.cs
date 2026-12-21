using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// Why a resource transfer is not moving. See <see cref="ResourceTransfer.Block" />.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum TransferBlock
    {
        /// <summary>
        /// Nothing blocks the transfer.
        /// </summary>
        None,
        /// <summary>
        /// No tank or battery is on the from side.
        /// </summary>
        NoFrom,
        /// <summary>
        /// No tank or battery is on the to side.
        /// </summary>
        NoTo,
        /// <summary>
        /// The from side holds nothing the to side can take.
        /// </summary>
        NothingMatches,
        /// <summary>
        /// The from side is empty.
        /// </summary>
        FromEmpty,
        /// <summary>
        /// The to side is full.
        /// </summary>
        ToFull,
        /// <summary>
        /// The pumps have no power.
        /// </summary>
        NoPower,
        /// <summary>
        /// Propellant use is off for the tanks on the from side.
        /// </summary>
        FromUseDisabled,
        /// <summary>
        /// The transfer moved its amount limit.
        /// </summary>
        AmountReached,
        /// <summary>
        /// The batteries are not on the same electrical circuit.
        /// </summary>
        NotWired
    }
}
