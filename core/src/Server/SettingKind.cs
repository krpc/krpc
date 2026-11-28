namespace KRPC.Server
{
    /// <summary>
    /// How a server setting is edited.
    /// </summary>
    public enum SettingKind
    {
        /// <summary>
        /// An IP address, chosen from the loopback address, any address, an address of a
        /// network interface, or entered by hand.
        /// </summary>
        Address,
        /// <summary>
        /// A whole number.
        /// </summary>
        Integer,
        /// <summary>
        /// A line of text.
        /// </summary>
        Text,
        /// <summary>
        /// One of a list of values.
        /// </summary>
        Choice
    }
}
