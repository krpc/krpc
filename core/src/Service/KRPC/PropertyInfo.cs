using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A property of a service or a class.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct PropertyInfo
    {
        internal PropertyInfo (string name, ProcedureSignature getter, ProcedureSignature setter) : this ()
        {
            Name = name;
            var accessor = getter ?? setter;
            Type = new TypeInfo (accessor.ValueSpec);
            Documentation = accessor.Documentation;
            if (getter != null)
                Getter = new AccessorInfo (getter);
            if (setter != null)
                Setter = new AccessorInfo (setter);
        }

        /// <summary>
        /// The name of the property.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The type of the property.
        /// </summary>
        [KRPCProperty]
        public TypeInfo Type { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// The getter, or <c>null</c> for a property that cannot be read.
        /// </summary>
        [KRPCProperty]
        public AccessorInfo? Getter { get; set; }

        /// <summary>
        /// The setter, or <c>null</c> for a property that cannot be set.
        /// </summary>
        [KRPCProperty]
        public AccessorInfo? Setter { get; set; }
    }
}
