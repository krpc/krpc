namespace KRPC.Service.Scanner
{
    /// <summary>
    /// An error found by the scanner, with the service and class it is in.
    /// </summary>
    sealed class ScanError
    {
        public ScanError (string service, string className, string message)
        {
            Service = service;
            ClassName = className;
            Message = message;
        }

        /// <summary>
        /// The service the error is in, or null if it is in none.
        /// </summary>
        public string Service { get; private set; }

        /// <summary>
        /// The class of the service the error is in, or null.
        /// </summary>
        public string ClassName { get; private set; }

        public string Message { get; private set; }

        /// <summary>
        /// The error within its service, such as "class Bar: msg".
        /// </summary>
        public string InService {
            get { return ClassName == null ? Message : "class " + ClassName + ": " + Message; }
        }

        /// <summary>
        /// The error as logged, such as "In service Foo, class Bar: msg".
        /// </summary>
        public override string ToString ()
        {
            if (Service == null)
                return Message;
            return "In service " + Service + (ClassName == null ? string.Empty : ", class " + ClassName) + ": " + Message;
        }
    }
}
