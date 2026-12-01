using System;
using System.Collections.Specialized;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature information for an exception, including its name and documentation.
    /// </summary>
    public sealed class ExceptionSignature : TypeSignature
    {
        /// <summary>
        /// The full name of the CLR exception type mapped onto the exception, or empty.
        /// </summary>
        public string MappedType { get; private set; }

        /// <summary>
        /// Create an exception signature
        /// </summary>
        internal ExceptionSignature (string serviceName, Type exnType) :
            base (serviceName, exnType)
        {
            var mappedType = Reflection.GetAttribute<KRPCExceptionAttribute> (exnType).MappedException;
            MappedType = mappedType != null ? mappedType.FullName : string.Empty;
        }

        /// <summary>
        /// The values of the signature in a service definition.
        /// </summary>
        internal OrderedDictionary Serialize ()
        {
            var result = SerializeStart ();
            ServiceSignature.SerializeDeprecation (result, Deprecated, DeprecatedReason);
            if (MappedType.Length > 0)
                result ["mapped_type"] = MappedType;
            return result;
        }
    }
}
