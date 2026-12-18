using System;
using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The kind of place a destination is. See <see cref="Destination.Shape"/>.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "KSA")]
    public enum DestinationShape
    {
        /// <summary>
        /// A whole body.
        /// </summary>
        Body,
        /// <summary>
        /// A circle on the surface of a body, such as a launch site.
        /// </summary>
        Circle,
        /// <summary>
        /// An area on the surface of a body with a drawn outline.
        /// </summary>
        Outline,
        /// <summary>
        /// A biome of a body.
        /// </summary>
        Biome,
        /// <summary>
        /// A range of altitudes around a body.
        /// </summary>
        Orbit
    }
}
