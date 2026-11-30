namespace KRPC.Service.Attributes
{
    /// <summary>
    /// The attribute of a kRPC class, enumeration, structure or exception type.
    /// </summary>
    interface ITypeAttribute
    {
        /// <summary>
        /// Name of the service in which the type is declared, or null for the service the
        /// type is nested in.
        /// </summary>
        string Service { get; }

        /// <summary>
        /// The id of the type, or 0 for a hash of its name.
        /// </summary>
        uint Id { get; }
    }
}
