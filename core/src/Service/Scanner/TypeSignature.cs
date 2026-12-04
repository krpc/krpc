using System;
using System.Collections.Specialized;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature information for a class, enumeration, structure or exception type.
    /// </summary>
    public abstract class TypeSignature
    {
        /// <summary>
        /// Name of the type, not including the service it is in.
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Name of the service the type is in.
        /// </summary>
        public string ServiceName { get; private set; }

        /// <summary>
        /// Name of the type including the service it is in, e.g. ServiceName.TypeName.
        /// </summary>
        public string FullyQualifiedName { get; private set; }

        /// <summary>
        /// Id of the type. Uniquely identifies the type within the service.
        /// </summary>
        public uint Id { get; private set; }

        /// <summary>
        /// Documentation for the type.
        /// </summary>
        public string Documentation { get; private set; }

        /// <summary>
        /// Whether the type is deprecated.
        /// </summary>
        public bool Deprecated { get; private set; }

        /// <summary>
        /// If the type is deprecated, the reason for its deprecation (may be empty).
        /// </summary>
        public string DeprecatedReason { get; private set; }

        /// <summary>
        /// The CLR type.
        /// </summary>
        public Type UnderlyingType { get; private set; }

        internal TypeSignature (string serviceName, Type type)
        {
            string deprecatedReason;
            Deprecated = AttributeUtils.GetDeprecated (type, out deprecatedReason);
            DeprecatedReason = deprecatedReason;
            Name = type.Name;
            ServiceName = serviceName;
            FullyQualifiedName = serviceName + "." + Name;
            Id = AttributeUtils.GetTypeId (type);
            UnderlyingType = type;
            Documentation = DocumentationUtils.ResolveCrefs (type.GetDocumentation ());
        }

        /// <summary>
        /// The id and documentation of the type in a service definition, which the values of
        /// every kind of type start with.
        /// </summary>
        internal OrderedDictionary SerializeStart ()
        {
            var result = new OrderedDictionary ();
            result ["id"] = Id;
            SerializeAfterId (result);
            result ["documentation"] = Documentation;
            return result;
        }

        /// <summary>
        /// Add the values a kind of type has between its id and its documentation.
        /// </summary>
        internal virtual void SerializeAfterId (OrderedDictionary result)
        {
        }
    }
}
