using System.Collections.Generic;
using System.Linq;
using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A structure of a service.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct StructInfo
    {
        internal StructInfo (StructSignature structure) : this ()
        {
            Name = structure.Name;
            Id = structure.Id;
            Fields = structure.Fields.Select (x => new StructFieldInfo (x)).ToList ();
            Documentation = structure.Documentation;
            Deprecated = structure.Deprecated;
            DeprecatedReason = structure.DeprecatedReason;
        }

        /// <summary>
        /// The name of the structure.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The id of the structure in its service.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// The fields, in the order they are declared and sent in.
        /// </summary>
        [KRPCProperty]
        public IList<StructFieldInfo> Fields { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the structure is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the structure is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }
    }
}
