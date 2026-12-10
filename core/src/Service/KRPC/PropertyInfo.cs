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
            if (getter != null) {
                Type = new TypeInfo (getter.ReturnSpec);
                Documentation = getter.Documentation;
                Getter = new AccessorInfo (getter);
            }
            if (setter != null) {
                // The value is the last parameter, after the instance of a class property
                if (getter == null) {
                    Type = new TypeInfo (setter.Parameters [setter.Parameters.Count - 1].Spec);
                    Documentation = setter.Documentation;
                }
                Setter = new AccessorInfo (setter);
            }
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
