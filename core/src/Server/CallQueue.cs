using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Messages;
using ObjectDestroyedException = KRPC.Service.KRPC.ObjectDestroyedException;

namespace KRPC.Server
{
    /// <summary>
    /// The calls of a client of a transport that takes each call on its own, queued for the
    /// server core, which reads them as the client's message stream. The core reads the calls
    /// on the game thread, one at a time, and each response completes the call with its
    /// request's id.
    /// </summary>
    public abstract class CallQueue : IMessageStream
    {
        readonly ConcurrentQueue<Call> incoming = new ConcurrentQueue<Call> ();
        readonly Dictionary<ulong, Call> inFlight = new Dictionary<ulong, Call> ();
        ulong nextId = 1;
        Call next;
        Request nextRequest;
        volatile bool ended;

        /// <summary>
        /// Queue a call, and wake the server's update. Called from any thread. A call queued
        /// after <see cref="End"/> is aborted.
        /// </summary>
        public void Enqueue (Call call)
        {
            incoming.Enqueue (call);
            // The queue may have ended before the call reached it
            if (ended)
                AbortQueued ();
            else
                Arrivals.Set ();
        }

        /// <summary>
        /// Abort the queued and in-flight calls, and any queued later. Called on the game thread.
        /// </summary>
        public void End ()
        {
            ended = true;
            foreach (var call in inFlight.Values)
                call.Abort ();
            inFlight.Clear ();
            if (next != null) {
                next.Abort ();
                next = null;
                nextRequest = null;
            }
            AbortQueued ();
        }

        void AbortQueued ()
        {
            Call call;
            while (incoming.TryDequeue (out call))
                call.Abort ();
        }

        /// <summary>
        /// Called when the server core looks for a call and none is queued, so a call that
        /// arrives during an update runs in that update.
        /// </summary>
        protected virtual void Poll ()
        {
        }

        /// <summary>
        /// Whether a call is ready to read. Decodes the next call, and fails any that do not
        /// decode.
        /// </summary>
        public bool DataAvailable {
            get {
                if (ended)
                    return false;
                if (next == null && incoming.IsEmpty)
                    Poll ();
                Call call;
                while (next == null && incoming.TryDequeue (out call)) {
                    try {
                        nextRequest = call.Decode ();
                        next = call;
                    } catch (ObjectDestroyedException e) {
                        // A transport can look up a call's objects as it decodes the call
                        call.Complete (new Response { Error = Service.Services.Instance.HandleException (e) });
                    } catch (System.Exception e) {
                        call.Complete (new Response {
                            Error = new Error ("Failed to decode the request: " + e.Message, string.Empty, ErrorCategory.InvalidArgument)
                        });
                    }
                }
                return next != null;
            }
        }

        /// <summary>
        /// Read the next call's request.
        /// </summary>
        public Request Read ()
        {
            if (!DataAvailable)
                throw new InvalidOperationException ("No request to read");
            var request = nextRequest;
            request.Id = nextId++;
            request.Arrived = next.Arrived;
            inFlight [request.Id] = next;
            next = null;
            nextRequest = null;
            return request;
        }

        /// <summary>
        /// Complete the call in flight with the response's id.
        /// </summary>
        public void Write (Response value)
        {
            Call call;
            if (inFlight.TryGetValue (value.Id, out call)) {
                inFlight.Remove (value.Id);
                call.Complete (value);
            }
        }

        /// <summary>
        /// Send a stream update. A call cannot add a stream, so there is none to send.
        /// </summary>
        public void Write (StreamUpdate value)
        {
        }

        /// <summary>
        /// Remove a stream of the client.
        /// </summary>
        public void StreamRemoved (ulong id)
        {
        }

        /// <summary>
        /// End the client's session, as the server core does for an error.
        /// </summary>
        public abstract void Disconnect (DisconnectReason reason, string message);

        /// <summary>
        /// Close the client's session.
        /// </summary>
        public abstract void Close ();
    }
}
