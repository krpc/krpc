namespace KRPC.Service
{
    /// <summary>
    /// The kind of an error, which each transport maps to its own status codes.
    /// </summary>
    public enum ErrorCategory
    {
        /// <summary>
        /// Any error not in another category.
        /// </summary>
        Internal,
        /// <summary>
        /// An argument the procedure rejects.
        /// </summary>
        InvalidArgument,
        /// <summary>
        /// A call the current game state does not allow.
        /// </summary>
        FailedPrecondition,
        /// <summary>
        /// A service, procedure or object that does not exist.
        /// </summary>
        NotFound
    }
}
