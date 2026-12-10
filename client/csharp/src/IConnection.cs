using System;
using System.Collections.Generic;
using System.ComponentModel;
using Google.Protobuf;

namespace KRPC.Client
{
    /// <summary>
    /// A connection to the KRPC server
    /// </summary>
    public interface IConnection
    {
        /// <summary>
        /// Invoke a remote procedure call.
        /// For generated service code only, outside the client's compatibility guarantee.
        /// </summary>
        [EditorBrowsable (EditorBrowsableState.Never)]
        global::KRPC.Schema.KRPC.ProcedureResult Invoke (string service, string procedure, IList<ByteString> arguments = null);

        /// <summary>
        /// Invoke a remote procedure call that returns a value with the given type code.
        /// For generated service code only, outside the client's compatibility guarantee.
        /// </summary>
        /// <remarks>
        /// The type code is used to note the ids of the streams and events the procedure
        /// returns.
        /// </remarks>
        [EditorBrowsable (EditorBrowsableState.Never)]
        global::KRPC.Schema.KRPC.ProcedureResult Invoke (string service, string procedure, IList<ByteString> arguments, global::KRPC.Schema.KRPC.Type.Types.TypeCode returnCode);

        /// <summary>
        /// Add the function that creates the exception for a server exception, from its message.
        /// For generated service code only, outside the client's compatibility guarantee.
        /// </summary>
        [EditorBrowsable (EditorBrowsableState.Never)]
        void AddExceptionType (string service, string name, Func<string, Exception> create);
    }
}
