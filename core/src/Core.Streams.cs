using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Utils;

namespace KRPC
{
    public sealed partial class Core
    {
        // The streams to remove, with their client, removed outside the loop over the streams
        Dictionary<ulong, ClientState> removeStreams = new Dictionary<ulong, ClientState> ();
        // The id of the next stream. Ids are shared by every client and never reused, so an id at or
        // above this one was never issued
        ulong nextStreamId = 0;

        Stopwatch streamTimer = new Stopwatch ();

        /// <summary>
        /// Remove the streams queued for removal, update every stream, and write each client
        /// a stream update holding the results that changed.
        /// </summary>
        void UpdateStreams ()
        {
            streamTimer.Restart ();
            uint evaluations = 0;

            RemoveQueuedStreams (true);

            try {
                foreach (var state in clientOrder) {
                    var client = state.Client;
                    var clientStreams = state.Streams.Values;
                    if (clientStreams.Count == 0)
                        continue;
                    CallContext.Set (client, Configuration.VerboseErrors);
                    bool changed = false;
                    foreach (var stream in clientStreams) {
                        // An exception fails only this stream
                        try {
                            stream.Update ();
                        } catch (System.Exception exn) {
                            stream.SetError (exn);
                        }
                        evaluations++;
                        changed |= stream.Changed;
                    }
                    if (changed) {
                        var streamUpdate = state.StreamUpdate;
                        streamUpdate.Results.Clear ();
                        foreach (var stream in clientStreams) {
                            if (stream.Changed) {
                                var result = stream.StreamResult;
                                streamUpdate.Results.Add (result);
                                if (result.Result.HasError) {
                                    removeStreams [stream.Id] = state;
                                    if (Logger.ShouldLog (Logger.Severity.Debug))
                                        LogStreamEnded (client, stream.Id, result.Result.Error);
                                }
                            }
                        }
                        client.Stream.Write (streamUpdate);
                        StreamUpdatesSent++;
                        foreach (var stream in clientStreams)
                            if (stream.Changed)
                                stream.Sent ();
                    }
                }
            } finally {
                CallContext.Clear ();
            }
            // Streams that ended with an error, logged as they ended
            RemoveQueuedStreams (false);

            streamTimer.Stop ();
            StreamTicks += streamTimer.ElapsedTicks;
            StreamEvaluations += evaluations;
            frameStreams += streamTimer.ElapsedTicks;
        }

        /// <summary>
        /// Remove the streams queued for removal, logging each one if <paramref name="log"/> is set.
        /// </summary>
        void RemoveQueuedStreams (bool log)
        {
            foreach (var entry in removeStreams) {
                if (RemoveStreamInternal (entry.Value, entry.Key) && log && Logger.ShouldLog (Logger.Severity.Debug))
                    Logger.WriteLine ("Removed stream " + entry.Key + " for client " + entry.Value.Client.Label (), Logger.Severity.Debug);
            }
            removeStreams.Clear ();
        }

        /// <summary>
        /// Log the end of a stream whose last update carries an error. An event that has
        /// finished is the normal end, so only its description is given.
        /// </summary>
        static void LogStreamEnded (IClient<IMessageStream> client, ulong id, Error error)
        {
            var finished = error.Service == "KRPC" && error.Exception == nameof (Service.KRPC.StreamRemovedException);
            var text = new StringBuilder ("Removed stream " + id + " for client " + client.Label () + ": ");
            if (finished) {
                text.Append (error.Description);
            } else {
                text.Append ("failed: ");
                text.Append (Describe (error));
                AppendStackTrace (text, error);
            }
            Logger.WriteLine (text.ToString (), Logger.Severity.Debug);
        }

        /// <summary>
        /// Add a stream to the server, with a new id.
        /// </summary>
        internal ulong AddStream (IClient caller, Service.Stream stream)
        {
            var state = ConnectedClient (caller);
            stream.Id = nextStreamId;
            nextStreamId++;

            var streamId = stream.Id;
            state.Streams [streamId] = stream;
            if (Logger.ShouldLog (Logger.Severity.Debug))
                Logger.WriteLine ("Added stream " + streamId + " for client " + state.Client.Label (), Logger.Severity.Debug);
            Streams++;
            return streamId;
        }

        /// <summary>
        /// Set the update rate for a stream.
        /// </summary>
        internal void SetStreamRate(IClient caller, ulong streamId, float rate)
        {
            var stream = GetStream (ConnectedClient (caller), streamId);
            if (stream == null)
                return;
            stream.Rate = rate;
            if (Logger.ShouldLog (Logger.Severity.Debug))
                Logger.WriteLine (
                    "Set the rate of stream " + streamId + " for client " + caller.Label () + " to " +
                    rate.ToString (CultureInfo.InvariantCulture) + " Hz", Logger.Severity.Debug);
        }

        /// <summary>
        /// Remove a stream from the server, for a given client.
        /// </summary>
        internal void RemoveStream (IClient caller, ulong streamId)
        {
            var state = ConnectedClient (caller);
            if (GetStream (state, streamId) != null)
                removeStreams [streamId] = state;
        }

        /// <summary>
        /// The client's stream with the given id, or null if the stream has ended.
        /// Throws an exception if the id has never been issued.
        /// </summary>
        Service.Stream GetStream (ClientState state, ulong streamId)
        {
            if (streamId >= nextStreamId)
                throw new ArgumentException ("No stream exists with id " + streamId, nameof (streamId));
            Service.Stream stream;
            state.Streams.TryGetValue (streamId, out stream);
            return stream;
        }

        /// <summary>
        /// Remove a client's stream. Returns false if the client has no stream with the id, as
        /// for a client that disconnected after the removal was queued.
        /// </summary>
        bool RemoveStreamInternal (ClientState state, ulong id)
        {
            Service.Stream stream;
            if (!state.Streams.TryGetValue (id, out stream))
                return false;
            state.Streams.Remove (id);
            stream.Removed ();
            state.Client.Stream.StreamRemoved (id);
            Streams--;
            return true;
        }
    }
}
