using System;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// The former name of <see cref="KRPCRequiresModAttribute"/>.
    /// </summary>
    [Obsolete ("Use KRPCRequiresMod instead.")]
    public sealed class RequiresModAttribute : KRPCRequiresModAttribute
    {
        /// <summary>
        /// Require all of the integrations <paramref name="types"/>, each a subclass of
        /// <see cref="Mods.ModAPI"/>.
        /// </summary>
        public RequiresModAttribute (params Type[] types) : base (types)
        {
        }
    }
}
