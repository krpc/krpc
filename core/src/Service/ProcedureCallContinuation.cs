using System;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;

namespace KRPC.Service
{
    /// <summary>
    /// A procedure call, which runs over several updates when the procedure is an operation.
    /// </summary>
    sealed class ProcedureCallContinuation : IDisposable
    {
        readonly ProcedureCall call;
        readonly System.Exception exception;
        // The operation the call is waiting on
        Operation operation;
        // The result the call writes, kept while it waits
        ProcedureResult result;

        public ProcedureCallContinuation (ProcedureCall procedureCall)
        {
            call = procedureCall;
            exception = procedureCall.DecodeException;
            try {
                Procedure = procedureCall.CachedSignature ?? Services.Instance.GetProcedureSignature (call);
            } catch (System.Exception e) {
                exception = e;
            }
        }

        /// <summary>
        /// Runs a call made by a client. Returns the result, or null while the call waits for
        /// its operation.
        /// </summary>
        public ProcedureResult Run ()
        {
            if (result == null)
                result = new ProcedureResult ();
            if (!RunInto (result))
                return null;
            var done = result;
            result = null;
            return done;
        }

        /// <summary>
        /// Runs the call, or the steps of its operation that are due, and writes its result into
        /// an existing ProcedureResult. Returns false while the operation runs, with the result
        /// unchanged.
        /// </summary>
        public bool RunInto (ProcedureResult result)
        {
            var services = Services.Instance;
            if (exception != null) {
                result.Reset ();
                result.Error = services.HandleException (exception);
                return true;
            }
            if (operation == null) {
                operation = services.ExecuteCallInto (Procedure, call, result);
                if (operation == null)
                    return true;
            }
            if (!services.RunOperationInto (Procedure, operation, result))
                return false;
            operation = null;
            return true;
        }

        /// <summary>
        /// Whether the call is waiting on its operation.
        /// </summary>
        public bool Running {
            get { return operation != null; }
        }

        /// <summary>
        /// Dispose the operation the call is waiting on, if any.
        /// </summary>
        public void Dispose ()
        {
            if (operation == null)
                return;
            operation.Dispose ();
            operation = null;
        }

        public ProcedureSignature Procedure {
            get; private set;
        }
    };
}
