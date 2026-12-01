using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature information for a structure type, including name, fields and documentation.
    /// </summary>
    public sealed class StructSignature : TypeSignature
    {
        /// <summary>
        /// Signatures of the fields of the structure, in the order they are declared, which is
        /// the order their values are serialized in.
        /// </summary>
        public IList<StructFieldSignature> Fields { get; private set; }

        /// <summary>
        /// Create a structure signature
        /// </summary>
        internal StructSignature (string serviceName, Type structType, IList<StructFieldSignature> fields) :
            base (serviceName, structType)
        {
            Fields = fields;
        }

        /// <summary>
        /// The values of the signature in a service definition.
        /// </summary>
        internal OrderedDictionary Serialize ()
        {
            var result = SerializeStart ();
            result ["fields"] = Fields.Select (x => x.Serialize ()).ToList ();
            ServiceSignature.SerializeDeprecation (result, Deprecated, DeprecatedReason);
            return result;
        }
    }
}
