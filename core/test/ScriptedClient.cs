using System;
using System.Collections.Generic;
using KRPC.Server;
using KRPC.Service.Messages;

namespace KRPC.Test
{
    // A client whose requests are handed over one at a time, and only once the server has
    // polled for them often enough. Polling stands in for the time a real client spends
    // between calls, so the measurement is how many updates the calls are spread over
    sealed class ScriptedClient : IClient<IMessageStream>
    {
        sealed class ScriptedStream : IMessageStream
        {
            readonly Queue<Request> pending;
            readonly int pollsBeforeReady;
            readonly Action onPollsBeforeGone;
            readonly int pollsBeforeGone;
            int polls;

            public ScriptedStream (IEnumerable<Request> requests, int pollsBeforeReady,
                                   int pollsBeforeGone, Action onPollsBeforeGone)
            {
                pending = new Queue<Request> (requests);
                this.pollsBeforeReady = pollsBeforeReady;
                this.pollsBeforeGone = pollsBeforeGone;
                this.onPollsBeforeGone = onPollsBeforeGone;
            }

            public IList<Response> Written { get; } = new List<Response> ();

            public bool DataAvailable {
                get {
                    // Counted here, since the server polls for a request while it waits
                    // for one. Each poll signals an arrival, as if the request's bytes were
                    // still coming in, so that the server polls again rather than waiting.
                    polls++;
                    Arrivals.Set ();
                    if (pollsBeforeGone > 0 && polls > pollsBeforeGone)
                        onPollsBeforeGone ();
                    if (pending.Count == 0)
                        return false;
                    return polls > pollsBeforeReady;
                }
            }

            public Request Read ()
            {
                polls = 0;
                return pending.Dequeue ();
            }

            public int WriteFailures { get; set; }

            public void Write (Response value)
            {
                if (WriteFailures > 0) {
                    WriteFailures--;
                    throw new InvalidOperationException ("the write failed");
                }
                Written.Add (value);
            }

            public Action<StreamUpdate> StreamUpdateWritten { get; set; }

            public IList<ulong> RemovedStreams { get; } = new List<ulong> ();

            public void Write (StreamUpdate value)
            {
                if (StreamUpdateWritten != null)
                    StreamUpdateWritten (value);
            }

            public void StreamRemoved (ulong id)
            {
                RemovedStreams.Add (id);
            }

            public DisconnectReason? DisconnectedWith { get; private set; }

            public void Disconnect (DisconnectReason reason, string message)
            {
                DisconnectedWith = reason;
            }

            public void Close ()
            {
            }

        }

        readonly ScriptedStream stream;

        public ScriptedClient (int pollsBeforeReady, int pollsBeforeGone,
                               params string[] procedures)
            : this (pollsBeforeReady, pollsBeforeGone, OnePerRequest (procedures))
        {
        }

        ScriptedClient (int pollsBeforeReady, int pollsBeforeGone, IEnumerable<Request> requests)
        {
            stream = new ScriptedStream (requests, pollsBeforeReady, pollsBeforeGone,
                                         () => Connected = false);
            Guid = Guid.NewGuid ();
            Connected = true;
        }

        /// <summary>
        /// A client whose script is grouped into requests, each inner array being the calls of
        /// one request. Calls sent together are executed together, in one continuation.
        /// </summary>
        public static ScriptedClient Batched (int pollsBeforeReady, int pollsBeforeGone,
                                              params string[][] requests)
        {
            var scripted = new List<Request> ();
            foreach (var procedures in requests) {
                var request = new Request ();
                foreach (var procedure in procedures)
                    request.Calls.Add (new ProcedureCall ("KRPC", procedure));
                scripted.Add (request);
            }
            return new ScriptedClient (pollsBeforeReady, pollsBeforeGone, scripted);
        }

        static IEnumerable<Request> OnePerRequest (IEnumerable<string> procedures)
        {
            var requests = new List<Request> ();
            foreach (var procedure in procedures) {
                var request = new Request ();
                request.Calls.Add (new ProcedureCall ("KRPC", procedure));
                requests.Add (request);
            }
            return requests;
        }

        public IList<Response> Written { get { return stream.Written; } }

        /// <summary>
        /// The number of responses whose write throws, from the next one on.
        /// </summary>
        public int WriteFailures {
            get { return stream.WriteFailures; }
            set { stream.WriteFailures = value; }
        }

        /// <summary>
        /// The reason the server ended the session with, or null if it has not.
        /// </summary>
        public DisconnectReason? DisconnectedWith { get { return stream.DisconnectedWith; } }

        /// <summary>
        /// Called with each stream update written to the client.
        /// </summary>
        public Action<StreamUpdate> StreamUpdateWritten {
            get { return stream.StreamUpdateWritten; }
            set { stream.StreamUpdateWritten = value; }
        }

        /// <summary>
        /// The ids of the streams removed for the client, in order.
        /// </summary>
        public IList<ulong> RemovedStreams { get { return stream.RemovedStreams; } }

        public string Name { get { return "ScriptedClient"; } }

        public Guid Guid { get; private set; }

        public string Address { get { return "scripted"; } }

        public bool Connected { get; set; }

        public IMessageStream Stream { get { return stream; } }

        public void Close ()
        {
            Connected = false;
        }

        // Core compares clients, so identity comes from the identifier
        public bool Equals (IClient<IMessageStream> other)
        {
            return other != null && Guid == other.Guid;
        }

        public override bool Equals (object obj)
        {
            return Equals (obj as IClient<IMessageStream>);
        }

        public override int GetHashCode ()
        {
            return Guid.GetHashCode ();
        }
    }
}
