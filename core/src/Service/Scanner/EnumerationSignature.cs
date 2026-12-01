using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature information for an enumeration type, including name, values and documentation.
    /// </summary>
    public sealed class EnumerationSignature : TypeSignature
    {
        /// <summary>
        /// Signatures of the values in the enumeration.
        /// </summary>
        public IList<EnumerationValueSignature> Values { get; private set; }

        /// <summary>
        /// Whether the enumeration is a flags enumeration, whose values can be combined.
        /// </summary>
        public bool Flags { get; private set; }

        /// <summary>
        /// Create an enumeration signature
        /// </summary>
        internal EnumerationSignature (string serviceName, Type enumType, IList<EnumerationValueSignature> values) :
            base (serviceName, enumType)
        {
            Flags = Enumerations.IsFlags (enumType);
            Values = values;
        }

        /// <summary>
        /// The values of the signature in a service definition.
        /// </summary>
        internal OrderedDictionary Serialize ()
        {
            var result = SerializeStart ();
            result ["values"] = Values.Select (x => x.Serialize ()).ToList ();
            if (Flags)
                result ["flags"] = true;
            ServiceSignature.SerializeDeprecation (result, Deprecated, DeprecatedReason);
            return result;
        }
    }
}
