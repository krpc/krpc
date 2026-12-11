using System;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// A kRPC procedure, method or property that a stream cannot call.
    /// </summary>
    [AttributeUsage (AttributeTargets.Method | AttributeTargets.Property)]
    public sealed class KRPCNotStreamableAttribute : Attribute
    {
    }
}
