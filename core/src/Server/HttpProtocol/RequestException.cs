using System;
using System.Collections.Generic;

namespace KRPC.Server.HttpProtocol
{
    /// <summary>
    /// Thrown when an HTTP request cannot be carried out, with the status of the response.
    /// </summary>
    sealed class RequestException : Exception
    {
        public RequestException (int status, string message) : base (message)
        {
            Status = status;
            Headers = new List<KeyValuePair<string, string>> ();
        }

        public int Status { get; private set; }

        /// <summary>
        /// Header fields for the response, such as the methods a 405 response allows.
        /// </summary>
        public IList<KeyValuePair<string, string>> Headers { get; private set; }
    }
}
