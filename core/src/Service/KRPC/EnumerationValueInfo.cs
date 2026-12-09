using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A value of an enumeration.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct EnumerationValueInfo
    {
        internal EnumerationValueInfo (EnumerationValueSignature value) : this ()
        {
            Name = value.Name;
            Value = value.Value;
            Documentation = value.Documentation;
            Deprecated = value.Deprecated;
            DeprecatedReason = value.DeprecatedReason;
        }

        /// <summary>
        /// The name of the value.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The number of the value.
        /// </summary>
        [KRPCProperty]
        public int Value { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the value is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the value is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }
    }
}
