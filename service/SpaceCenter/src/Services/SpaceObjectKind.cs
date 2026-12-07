using System;
using KRPC.Service.Attributes;

namespace KRPC.SpaceCenter.Services
{
    /// <summary>
    /// The kind of a space object.
    /// See <see cref="SpaceObject.Kind"/>.
    /// </summary>
    [Serializable]
    [KRPCEnum (Service = "SpaceCenter")]
    public enum SpaceObjectKind
    {
        /// <summary>
        /// An asteroid.
        /// </summary>
        Asteroid,
        /// <summary>
        /// A comet.
        /// </summary>
        Comet
    }
}
