using System;

namespace KRPC.Client.Attributes
{
    /// <summary>
    /// Attribute attached to a property whose setter invokes a remote procedure call.
    /// </summary>
    [AttributeUsage (AttributeTargets.Property)]
    public sealed class RPCSetterAttribute : Attribute
    {
        /// <summary>
        /// The remote service the setter calls.
        /// </summary>
        public string Service { get; set; }

        /// <summary>
        /// The remote procedure the setter calls.
        /// </summary>
        public string Procedure { get; set; }

        /// <summary>
        /// The generated class holding the type specs of the service's procedures, read for
        /// the value of a setter call built from an expression.
        /// </summary>
        public Type Types { get; set; }

        /// <summary>
        /// Construct a RPC setter attribute.
        /// </summary>
        public RPCSetterAttribute (string service, string procedure)
        {
            Service = service;
            Procedure = procedure;
        }

        /// <summary>
        /// Construct a RPC setter attribute naming the class that holds the service's type specs.
        /// </summary>
        public RPCSetterAttribute (string service, string procedure, Type types)
        {
            Service = service;
            Procedure = procedure;
            Types = types;
        }
    }
}
