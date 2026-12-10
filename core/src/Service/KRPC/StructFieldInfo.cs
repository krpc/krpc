using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A field of a structure.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct StructFieldInfo
    {
        internal StructFieldInfo (StructFieldSignature field) : this ()
        {
            Name = field.Name;
            Type = new TypeInfo (field.Spec);
            Documentation = field.Documentation;
            Deprecated = field.Deprecated;
            DeprecatedReason = field.DeprecatedReason;
        }

        /// <summary>
        /// The name of the field.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The type of the field.
        /// </summary>
        [KRPCProperty]
        public TypeInfo Type { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the field is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the field is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }
    }
}
