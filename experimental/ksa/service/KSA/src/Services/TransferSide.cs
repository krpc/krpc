using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The side of a resource transfer a tank or battery is on.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum TransferSide
    {
        /// <summary>
        /// The transfer draws from it.
        /// </summary>
        From,
        /// <summary>
        /// The transfer fills it.
        /// </summary>
        To
    }
}
