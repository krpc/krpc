using System;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;

namespace KRPC.Service
{
    /// <summary>
    /// A continuation that runs a procedure call.
    /// </summary>
    sealed class ProcedureCallContinuation /*: Continuation<ProcedureResult>*/
    {
        readonly ProcedureCall call;
        readonly System.Exception exception;
        readonly Func<object> continuation;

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

        ProcedureCallContinuation (ProcedureSignature invokedProcedure, Func<object> currentContinuation)
        {
            Procedure = invokedProcedure;
            continuation = currentContinuation;
        }

        public ProcedureResult Run ()
        {
            var result = new ProcedureResult ();
            RunInto (result);
            return result;
        }

        /// <summary>
        /// Runs the call and writes its result into an existing ProcedureResult.
        /// Throws YieldException if the call yields (result is unchanged).
        /// </summary>
        public void RunInto (ProcedureResult result)
        {
            var services = Services.Instance;
            if (exception != null) {
                result.Reset ();
                result.Error = services.HandleException (exception);
                return;
            }
            try {
                if (continuation == null)
                    services.ExecuteCallInto (Procedure, call, result);
                else
                    services.ExecuteCallInto (Procedure, continuation, result);
            } catch (YieldException e) {
                throw new YieldException<ProcedureCallContinuation> (new ProcedureCallContinuation (Procedure, () => e.CallUntyped ()));
            }
        }

        public ProcedureSignature Procedure {
            get; private set;
        }
    };
}
