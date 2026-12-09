using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// An exception of a service.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct ExceptionInfo
    {
        internal ExceptionInfo (ExceptionSignature exception) : this ()
        {
            Name = exception.Name;
            Id = exception.Id;
            MappedType = exception.MappedType;
            Documentation = exception.Documentation;
            Deprecated = exception.Deprecated;
            DeprecatedReason = exception.DeprecatedReason;
        }

        /// <summary>
        /// The name of the exception.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The id of the exception in its service.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// The name of the .NET exception the server sends as this one, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string MappedType { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the exception is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the exception is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }
    }
}
