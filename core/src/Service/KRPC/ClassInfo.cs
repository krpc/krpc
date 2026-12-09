using System.Collections.Generic;
using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A class of a service.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct ClassInfo
    {
        internal ClassInfo (ClassSignature cls, IEnumerable<ProcedureSignature> members) : this ()
        {
            Name = cls.Name;
            Id = cls.Id;
            if (cls.BaseType != null)
                Base = new TypeInfo (TypeSpec.Create (cls.BaseType));
            IList<ProcedureInfo> methods, staticMethods;
            IList<PropertyInfo> properties;
            ServiceInfo.GroupMembers (members, out methods, out staticMethods, out properties);
            Methods = methods;
            StaticMethods = staticMethods;
            Properties = properties;
            Documentation = cls.Documentation;
            Deprecated = cls.Deprecated;
            DeprecatedReason = cls.DeprecatedReason;
        }

        /// <summary>
        /// The name of the class.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The id of the class in its service.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// The base class, or <c>null</c> for a class with no base.
        /// </summary>
        [KRPCProperty]
        public TypeInfo? Base { get; set; }

        /// <summary>
        /// The methods, inherited ones included.
        /// </summary>
        [KRPCProperty]
        public IList<ProcedureInfo> Methods { get; set; }

        /// <summary>
        /// The static methods.
        /// </summary>
        [KRPCProperty]
        public IList<ProcedureInfo> StaticMethods { get; set; }

        /// <summary>
        /// The properties, inherited ones included.
        /// </summary>
        [KRPCProperty]
        public IList<PropertyInfo> Properties { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the class is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the class is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }
    }
}
