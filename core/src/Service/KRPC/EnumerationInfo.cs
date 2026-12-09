using System.Collections.Generic;
using System.Linq;
using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// An enumeration of a service.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct EnumerationInfo
    {
        internal EnumerationInfo (EnumerationSignature enumeration) : this ()
        {
            Name = enumeration.Name;
            Id = enumeration.Id;
            Values = enumeration.Values.Select (x => new EnumerationValueInfo (x)).ToList ();
            Flags = enumeration.Flags;
            Documentation = enumeration.Documentation;
            Deprecated = enumeration.Deprecated;
            DeprecatedReason = enumeration.DeprecatedReason;
        }

        /// <summary>
        /// The name of the enumeration.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The id of the enumeration in its service.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// The values, in the order they are declared.
        /// </summary>
        [KRPCProperty]
        public IList<EnumerationValueInfo> Values { get; set; }

        /// <summary>
        /// Whether the values are flags, which combine.
        /// </summary>
        [KRPCProperty]
        public bool Flags { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the enumeration is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the enumeration is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }
    }
}
