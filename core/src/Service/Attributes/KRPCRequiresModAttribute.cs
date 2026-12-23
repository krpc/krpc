using System;
using KRPC.Mods;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// The mod integrations a service, class or member needs, which must all be available. With
    /// several attributes, any one of them will do. A call fails while none is met. The nearest
    /// attributes apply: those of the member, then of the object's class and its base classes, then
    /// of the services. A static property of a service named <c>Available</c> is exempt.
    /// </summary>
    [AttributeUsage (AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Property,
                     AllowMultiple = true)]
    public sealed class KRPCRequiresModAttribute : Attribute
    {
        /// <summary>
        /// Require all of the integrations <paramref name="types"/>, each a subclass of
        /// <see cref="ModAPI"/>.
        /// </summary>
        public KRPCRequiresModAttribute (params Type[] types)
        {
            Types = types ?? new Type [0];
        }

        /// <summary>
        /// The integrations, each a subclass of <see cref="ModAPI"/>.
        /// </summary>
        public Type[] Types { get; private set; }
    }
}
