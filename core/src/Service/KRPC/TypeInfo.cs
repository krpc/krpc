using System.Collections.Generic;
using System.Linq;
using KRPC.Service.Attributes;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A type in a service definition.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct TypeInfo
    {
        internal TypeInfo (TypeSpec spec) : this ()
        {
            var type = new Type (spec);
            Kind = type.Code;
            Service = type.Service;
            Name = type.Name;
            uint serviceId, id;
            global::KRPC.Service.Services.Instance.GetTypeIds (spec.Kind, Service, Name, out serviceId, out id);
            ServiceId = serviceId;
            Id = id;
            Nullable = spec.Nullable;
            Types = spec.Types.Select (x => new TypeInfo (x)).ToList ();
        }

        /// <summary>
        /// The kind of the type.
        /// </summary>
        [KRPCProperty]
        public TypeCode Kind { get; set; }

        /// <summary>
        /// The service of a class, enumeration or structure, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string Service { get; set; }

        /// <summary>
        /// The name of a class, enumeration or structure, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The id of the service of a class, enumeration or structure, or 0.
        /// </summary>
        [KRPCProperty]
        public uint ServiceId { get; set; }

        /// <summary>
        /// The id of a class, enumeration or structure in its service, or 0.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// Whether a value of the type may be null.
        /// </summary>
        [KRPCProperty]
        public bool Nullable { get; set; }

        /// <summary>
        /// The value types of a tuple, list, set or dictionary.
        /// </summary>
        /// <remarks>
        /// The key and value types of a dictionary, and empty for any other type.
        /// </remarks>
        [KRPCProperty]
        public IList<TypeInfo> Types { get; set; }
    }
}
