using System;

namespace KRPC.Service
{
    sealed class RPCException : Exception
    {
        public RPCException (string message, ErrorCategory category = ErrorCategory.Internal)
        : base(message)
        {
            Category = category;
        }

        /// <summary>
        /// The kind of error.
        /// </summary>
        public ErrorCategory Category { get; private set; }
    }
}
