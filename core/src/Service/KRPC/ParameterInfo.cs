using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A parameter of a procedure.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct ParameterInfo
    {
        internal ParameterInfo (ParameterSignature parameter) : this ()
        {
            Name = parameter.Name;
            Type = new TypeInfo (parameter.Spec);
            HasDefaultValue = parameter.HasDefaultValue;
            DefaultValue = new byte [0];
            if (parameter.HasDefaultValue) {
                if (parameter.DefaultValue == null)
                    DefaultValueIsNull = true;
                else
                    DefaultValue = Server.ProtocolBuffers.Encoder.Encode (
                        parameter.DefaultValue, parameter.Spec).ToByteArray ();
            }
        }

        /// <summary>
        /// The name of the parameter.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The type of the parameter.
        /// </summary>
        [KRPCProperty]
        public TypeInfo Type { get; set; }

        /// <summary>
        /// Whether the parameter has a default value.
        /// </summary>
        [KRPCProperty]
        public bool HasDefaultValue { get; set; }

        /// <summary>
        /// The default value, encoded as an argument of the parameter's type.
        /// </summary>
        /// <remarks>
        /// Empty for a parameter with no default value, or a default value of null.
        /// </remarks>
        [KRPCProperty]
        public byte[] DefaultValue { get; set; }

        /// <summary>
        /// Whether the default value is null.
        /// </summary>
        [KRPCProperty]
        public bool DefaultValueIsNull { get; set; }
    }
}
