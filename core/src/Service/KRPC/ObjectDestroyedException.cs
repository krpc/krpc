using KRPC.Service.Attributes;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// The game object that a service object refers to no longer exists,
    /// so the object cannot be used. For example, the part it represents
    /// was destroyed, or the vessel it belongs to was recovered.
    /// </summary>
    /// <remarks>
    /// See <see cref="ObjectNotLoadedException"/> for a game object that exists but is not
    /// loaded.
    /// </remarks>
    [KRPCException (Service = "KRPC", Category = ErrorCategory.NotFound)]
    public sealed class ObjectDestroyedException : System.Exception
    {
        /// <summary>
        /// Construct the exception.
        /// </summary>
        public ObjectDestroyedException ()
        {
        }

        /// <summary>
        /// Construct the exception.
        /// </summary>
        public ObjectDestroyedException (string message) :
            base (message)
        {
        }

        /// <summary>
        /// Construct the exception.
        /// </summary>
        public ObjectDestroyedException (string message, System.Exception innerException) :
            base (message, innerException)
        {
        }
    }
}
