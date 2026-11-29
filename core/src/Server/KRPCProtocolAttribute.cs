using System;

namespace KRPC.Server
{
    /// <summary>
    /// A protocol a mod adds, a subclass of <see cref="ProtocolDescriptor"/> with a
    /// public parameterless constructor. Each game registers it before it loads its settings.
    /// </summary>
    [AttributeUsage (AttributeTargets.Class)]
    public sealed class KRPCProtocolAttribute : Attribute
    {
    }
}
