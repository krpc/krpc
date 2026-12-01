using System;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// Marks a procedure that a stream cannot call: one whose effects would repeat on each
    /// update, or that only a client's own call can make.
    /// </summary>
    [AttributeUsage (AttributeTargets.Method)]
    sealed class NotStreamableAttribute : Attribute
    {
    }
}
