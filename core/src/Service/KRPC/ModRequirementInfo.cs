using System.Collections.Generic;
using KRPC.Service.Attributes;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A requirement of a procedure, for one of the named mods to be installed.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct ModRequirementInfo
    {
        internal ModRequirementInfo (IList<string> mods) : this ()
        {
            Mods = mods;
        }

        /// <summary>
        /// The names of the mods, one of which must be installed.
        /// </summary>
        [KRPCProperty]
        public IList<string> Mods { get; set; }
    }
}
