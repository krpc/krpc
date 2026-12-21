using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// What a resource transfer moves. See <see cref="ResourceTransfer.Kind" />.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum TransferKind
    {
        /// <summary>
        /// Propellant between tanks.
        /// </summary>
        Tanks,
        /// <summary>
        /// Charge between batteries.
        /// </summary>
        Batteries
    }
}
