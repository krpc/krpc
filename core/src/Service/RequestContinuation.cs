using System.Collections.Generic;
using KRPC.Server;
using KRPC.Service.Messages;

namespace KRPC.Service
{
    /// <summary>
    /// A continuation that runs a client request.
    /// </summary>
    sealed class RequestContinuation : System.IDisposable
    {
        public IClient<IMessageStream> Client { get; private set; }

        /// <summary>
        /// The id of the request, copied onto its response.
        /// </summary>
        public ulong Id { get; private set; }

        readonly ProcedureCallContinuation call;
        readonly ProcedureCallContinuation[] calls;
        readonly ProcedureResult[] results;

        public RequestContinuation (IClient<IMessageStream> client, Request request)
        {
            Client = client;
            Id = request.Id;
            int size = request.Calls.Count;
            if (size == 1) {
                // Special case for requests with a single call, to avoid allocating arrays
                call = new ProcedureCallContinuation (request.Calls [0]);
            } else {
                calls = new ProcedureCallContinuation[size];
                results = new ProcedureResult[size];
                for (int i = 0; i < size; i++)
                    calls [i] = new ProcedureCallContinuation (request.Calls [i]);
            }
        }

        public IList<ProcedureCallContinuation> Calls {
            get { return call != null ? new [] { call } : calls; }
        }

        /// <summary>
        /// Execute the procedure calls contained in the request. Returns null while any of the
        /// calls waits, and running the request again runs those calls on.
        /// Once all of the calls complete, with either a return value or an error, returns a
        /// response containing all of the return values and errors.
        /// </summary>
        public Response Run ()
        {
            if (call != null) {
                // Special case when the request contains a single call, as the logic is much simpler
                var result = call.Run ();
                if (result == null)
                    return null;
                var response = new Response { Id = Id };
                response.Results.Add (result);
                return response;
            }
            bool waiting = false;
            for (int i = 0; i < calls.Length; i++) {
                if (results [i] == null) {
                    results [i] = calls [i].Run ();
                    if (results [i] == null)
                        waiting = true;
                }
            }
            if (waiting)
                return null;
            var batchResponse = new Response { Id = Id };
            for (int i = 0; i < results.Length; i++)
                batchResponse.Results.Add (results [i]);
            return batchResponse;
        }

        /// <summary>
        /// Dispose the operations the request's calls are waiting on.
        /// </summary>
        public void Dispose ()
        {
            if (call != null) {
                call.Dispose ();
                return;
            }
            for (int i = 0; i < calls.Length; i++)
                calls [i].Dispose ();
        }
    }
}
