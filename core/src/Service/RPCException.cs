using System;

namespace KRPC.Service
{
    sealed class RPCException : Exception
    {
        public RPCException ()
        {
        }

        public RPCException (string message, ErrorCategory category = ErrorCategory.Internal)
        : base(message)
        {
            Category = category;
        }

        public RPCException (Exception innerException)
        : base(string.Empty, innerException)
        {
        }

        public RPCException (string message, Exception innerException)
        : base(message, innerException)
        {
        }

        /// <summary>
        /// The kind of error, for an exception with no inner exception.
        /// </summary>
        public ErrorCategory Category { get; private set; }
    }
}
