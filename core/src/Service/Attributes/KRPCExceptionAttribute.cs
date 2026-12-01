using System;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// A kRPC exception.
    /// </summary>
    [AttributeUsage (AttributeTargets.Class)]
    public sealed class KRPCExceptionAttribute : Attribute, ITypeAttribute
    {
        /// <summary>
        /// Name of the service in which the class is declared.
        /// </summary>
        public string Service { get; set; }

        /// <summary>
        /// The id of the exception, which defaults to a hash of its name.
        /// </summary>
        public uint Id { get; set; }

        /// <summary>
        /// Exception type to map onto this exception type.
        /// </summary>
        /// <remarks>
        /// For example, can be used to map built-in C# exception types onto
        /// custom kRPC exception types.
        /// </remarks>
        public Type MappedException { get; set; }

        /// <summary>
        /// The kind of error, for the status code a transport gives it.
        /// </summary>
        public ErrorCategory Category { get; set; }
    }
}
