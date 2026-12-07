using System;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// The setter of a kRPC property that takes several ticks. Applied to a method declared
    /// next to the property, which takes the property's value and returns an
    /// <see cref="Operation" />. The property has no setter of its own.
    /// </summary>
    [AttributeUsage (AttributeTargets.Method)]
    public sealed class KRPCPropertySetterAttribute : Attribute
    {
        /// <summary>
        /// The setter of the property with the given name.
        /// </summary>
        public KRPCPropertySetterAttribute (string property)
        {
            Property = property;
        }

        /// <summary>
        /// The name of the property.
        /// </summary>
        public string Property { get; private set; }
    }
}
