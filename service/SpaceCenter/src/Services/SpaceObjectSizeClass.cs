using System;
using KRPC.Service.Attributes;

namespace KRPC.SpaceCenter.Services
{
    /// <summary>
    /// The size class of an asteroid or comet, from A for the smallest to I for the largest.
    /// See <see cref="SpaceObject.SizeClass"/>.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "SpaceCenter")]
    public enum SpaceObjectSizeClass
    {
        /// <summary>
        /// Class A, the smallest.
        /// </summary>
        A,
        /// <summary>
        /// Class B.
        /// </summary>
        B,
        /// <summary>
        /// Class C.
        /// </summary>
        C,
        /// <summary>
        /// Class D.
        /// </summary>
        D,
        /// <summary>
        /// Class E.
        /// </summary>
        E,
        /// <summary>
        /// Class F.
        /// </summary>
        F,
        /// <summary>
        /// Class G.
        /// </summary>
        G,
        /// <summary>
        /// Class H.
        /// </summary>
        H,
        /// <summary>
        /// Class I, the largest.
        /// </summary>
        I
    }
}
