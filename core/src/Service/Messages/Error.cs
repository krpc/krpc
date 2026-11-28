namespace KRPC.Service.Messages
{
    #pragma warning disable 1591
    public class Error : IMessage
    {
        public string Service { get; private set; }

        public string Exception { get; private set; }

        public uint ServiceId { get; private set; }

        public uint ExceptionId { get; private set; }

        public string Description { get; private set; }

        public string StackTrace { get; private set; }

        /// <summary>
        /// The kind of error, for the status code a transport gives it.
        /// </summary>
        public ErrorCategory Category { get; private set; }

        public Error (string description, string stackTrace, ErrorCategory category = ErrorCategory.Internal)
        {
            Service = string.Empty;
            Exception = string.Empty;
            Description = description;
            StackTrace = stackTrace;
            Category = category;
        }

        public Error (string service, string exception, uint serviceId, uint exceptionId, string description, string stackTrace, ErrorCategory category = ErrorCategory.Internal)
        {
            Service = service;
            Exception = exception;
            ServiceId = serviceId;
            ExceptionId = exceptionId;
            Description = description;
            StackTrace = stackTrace;
            Category = category;
        }
    }
}
