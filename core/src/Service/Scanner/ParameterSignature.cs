using System;
using System.Collections.Specialized;
using System.Globalization;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature information for a parameter.
    /// </summary>
    public sealed class ParameterSignature
    {
        /// <summary>
        /// Name of the parameter.
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// True if this parameter is optional and has a default argument.
        /// </summary>
        public bool HasDefaultValue { get; private set; }

        /// <summary>
        /// Default argument, if <see cref="HasDefaultValue"/> is true.
        /// </summary>
        public object DefaultValue { get; private set; }

        /// <summary>
        /// The type of the parameter, with the nullability of every position inside it.
        /// </summary>
        public TypeSpec Spec { get; private set; }

        /// <summary>
        /// Create a parameter signature for a reflected parameter.
        /// </summary>
        internal ParameterSignature (string fullProcedureName, ProcedureParameter parameter)
        {
            Name = parameter.Name;
            ValidationUtils.ValidateName (Name, "a parameter of " + fullProcedureName);

            if (!TypeUtils.IsAValidType (parameter.Type))
                throw new ServiceException (parameter.Type + " is not a valid Procedure parameter type, in " + fullProcedureName);
            if (TypeUtils.HoldsAStream (parameter.Type))
                throw new ServiceException ("Parameter " + Name + " of " + fullProcedureName + " holds a stream or an event, which a parameter cannot");

            HasDefaultValue = parameter.HasDefaultValue;
            if (HasDefaultValue)
                DefaultValue = parameter.DefaultValue;
            var location = "parameter " + Name + " of " + fullProcedureName;
            Spec = TypeSpec.Create (
                parameter.Type, parameter.Nullable, parameter.NullablePaths, location);
            if (HasDefaultValue)
                CheckEnumerationValues (DefaultValue, Spec, location);
        }

        // A default value holds only values of its enumerations, as a client has no value of an
        // enumeration for any other number
        static void CheckEnumerationValues (object value, TypeSpec spec, string location)
        {
            spec.VisitValues (value, location, (item, itemSpec, itemLocation) => {
                if (item == null || itemSpec.Kind != TypeKind.Enum ||
                    Enumerations.IsValid (itemSpec.Type, Convert.ToInt32 (item, CultureInfo.InvariantCulture)))
                    return;
                throw new ServiceException (
                    "The default value of " + itemLocation + " holds " +
                    Convert.ToInt64 (item, CultureInfo.InvariantCulture).ToString (CultureInfo.InvariantCulture) +
                    ", which is not a value of the enumeration " + itemSpec.Type.Name);
            });
        }

        /// <summary>
        /// The values of the signature in a service definition.
        /// </summary>
        internal OrderedDictionary Serialize ()
        {
            var result = new OrderedDictionary ();
            result ["name"] = Name;
            result ["type"] = TypeUtils.SerializeType (Spec);
            if (HasDefaultValue) {
                if (DefaultValue == null)
                    result ["default_value"] = null;
                else
                    result ["default_value"] = Server.ProtocolBuffers.Encoder.Encode (DefaultValue, Spec).ToByteArray ();
            }
            return result;
        }
    }
}
