using System;
using KRPC.SpaceCenter.Services;

namespace KRPC.SpaceCenter.ExtensionMethods
{
    /// <summary>
    /// Conversions between the game's size classes and <see cref="SpaceObjectSizeClass"/>,
    /// which lists the same classes in the same order.
    /// </summary>
    public static class UntrackedObjectClassExtensions
    {
        /// <summary>
        /// Convert a game size class.
        /// </summary>
        public static SpaceObjectSizeClass ToSpaceObjectSizeClass (this UntrackedObjectClass sizeClass)
        {
            var result = (SpaceObjectSizeClass)(int)sizeClass;
            if (!Enum.IsDefined (typeof (SpaceObjectSizeClass), result))
                throw new ArgumentOutOfRangeException (nameof (sizeClass));
            return result;
        }

        /// <summary>
        /// Convert to a game size class.
        /// </summary>
        public static UntrackedObjectClass FromSpaceObjectSizeClass (this SpaceObjectSizeClass sizeClass)
        {
            var result = (UntrackedObjectClass)(int)sizeClass;
            if (!Enum.IsDefined (typeof (UntrackedObjectClass), result))
                throw new ArgumentOutOfRangeException (nameof (sizeClass));
            return result;
        }
    }
}
