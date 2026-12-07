using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using KRPC.Scheduling;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Utils;

namespace KRPC
{
    public sealed partial class Core
    {
        // The calls to execute in this update: new requests, and calls the previous update left waiting or deferred
        List<RequestContinuation> rpcContinuations = new List<RequestContinuation> ();

        Stopwatch updateTimer = Stopwatch.StartNew ();

        /// <summary>
        /// The increase of a count, or zero when it went down, as when a server is removed or
        /// the statistics are cleared during an update.
        /// </summary>
        internal static ulong Increase (ulong start, ulong end)
        {
            return end >= start ? end - start : 0;
        }

        /// <summary>
        /// Update the server
        /// </summary>
        public void Update ()
        {
            long updateStart = Stopwatch.GetTimestamp ();
            ulong startRPCsExecuted = RPCsExecuted;
            ulong startStreamEvaluations = StreamEvaluations;
            ulong startBytesRead = BytesRead;
            ulong startBytesWritten = BytesWritten;

            // The events bracket the calls once per update. Streams run after OnAfterCalls, so
            // they read the state its handlers leave
            ConfigureBudget ();
            OnBeforeCalls?.Invoke (this, EventArgs.Empty);
            UpdateRPCs (frameBudget.Allowance (frameSpent));
            OnAfterCalls?.Invoke (this, EventArgs.Empty);
            UpdateStreams ();
            Updates++;
            UpdateTicks += Stopwatch.GetTimestamp () - updateStart;

            var timeElapsed = updateTimer.ElapsedSeconds ();
            updateTimer.Restart ();

            rpcRate.Update ((float)(Increase (startRPCsExecuted, RPCsExecuted) / timeElapsed));
            streamEvaluationRate.Update ((float)(Increase (startStreamEvaluations, StreamEvaluations) / timeElapsed));
            bytesReadRate.Update ((float)(Increase (startBytesRead, BytesRead) / timeElapsed));
            bytesWrittenRate.Update ((float)(Increase (startBytesWritten, BytesWritten) / timeElapsed));

            frameSpent += Stopwatch.GetTimestamp () - updateStart;
            if (heldTick)
                frameHeld = true;
            if (!hostEndsFrames)
                FrameEnded (0);
        }

        readonly FrameBudget frameBudget = new FrameBudget ();

        // When the current frame began, or zero before the first frame; the server's time in
        // it, in all and executing, waiting and updating streams; whether the budget stopped
        // the server in it; and whether a client held a tick
        long frameStart;
        long frameSpent;
        long frameExec;
        long frameWait;
        long frameStreams;
        bool frameBound;
        bool frameHeld;

        // Whether the host marks the end of each frame. Until it does, each update is a frame
        bool hostEndsFrames;

        /// <summary>
        /// Mark the end of a frame. Called by the host once a frame, on the game thread. A host
        /// that never calls it has each update taken as a frame.
        /// </summary>
        public void EndFrame ()
        {
            HostEndedFrame (0);
        }

        /// <summary>
        /// Mark the end of a frame, given its length in seconds as the game measured it.
        /// Called by the host once a frame, on the game thread.
        /// </summary>
        /// <remarks>
        /// For a host whose calls come at a point in the frame that moves, such as after the
        /// frame's fixed updates, whose work varies.
        /// </remarks>
        public void EndFrame (double period)
        {
            HostEndedFrame ((long)(period * Stopwatch.Frequency));
        }

        // The deferred actions run here, and not when an update ends the frame, as an update
        // runs in the game's physics step
        void HostEndedFrame (long period)
        {
            hostEndsFrames = true;
            FrameEnded (period);
            DeferredActions.RunAll ();
        }

        void FrameEnded (long period)
        {
            ClientConnections.EndFrame ();
            UpdatePrompts ();
            long now = Stopwatch.GetTimestamp ();
            if (period <= 0 && frameStart != 0)
                period = now - frameStart;
            if (frameStart != 0 && period > 0) {
                frameBudget.FrameEnded (period, frameSpent, frameBound, frameHeld);
                double frequency = Stopwatch.Frequency;
                frameRate.Update ((float)(frequency / period));
                timePerFrame.Update ((float)(frameSpent / frequency));
                execTimePerFrame.Update ((float)(frameExec / frequency));
                waitTimePerFrame.Update ((float)(frameWait / frequency));
                streamTimePerFrame.Update ((float)(frameStreams / frequency));
                budgetBoundShare.Update (frameBound ? 1f : 0f);
            }
            frameStart = now;
            frameSpent = 0;
            frameExec = 0;
            frameWait = 0;
            frameStreams = 0;
            frameBound = false;
            frameHeld = false;
        }

        /// <summary>
        /// Apply the rate settings to the budget, which a change restarts from the maximum.
        /// </summary>
        void ConfigureBudget ()
        {
            var config = Configuration;
            frameBudget.Configure (config.AdaptiveRateControl, config.TargetFrameRate, config.MaxTimePerFrame);
        }

        /// <summary>
        /// The time the server may spend per frame, in seconds, to the microsecond. Adaptive
        /// rate control adjusts it, up to <see cref="Configuration.MaxTimePerFrame"/>.
        /// </summary>
        public float BudgetPerFrame {
            get {
                ConfigureBudget ();
                return frameBudget.Budget * 1000000 / Stopwatch.Frequency / 1e6f;
            }
        }

        /// <summary>
        /// Whether the budget per frame is at its floor, 1 ms or the max time per frame if lower.
        /// </summary>
        internal bool BudgetAtFloor {
            get {
                ConfigureBudget ();
                return frameBudget.AtFloor;
            }
        }

        Stopwatch rpcPollTimer = new Stopwatch ();
        Stopwatch rpcExecTimer = new Stopwatch ();
        List<RequestContinuation> rpcDeferredContinuations = new List<RequestContinuation> ();

        /// <summary>
        /// Receive and execute calls for up to <paramref name="allowance"/> stopwatch ticks,
        /// leaving the rest for the next update. With no request waiting, wait for a client's
        /// next call as <see cref="CallWait"/> decides. While a client holds the tick, its calls
        /// are waited for and executed until the hold ends, with no time limit.
        /// </summary>
        void UpdateRPCs (long allowance)
        {
            long budgetEnd = Stopwatch.GetTimestamp () + allowance;
            rpcPollTimer.Reset ();
            rpcExecTimer.Reset ();
            heldTick = false;
            long maxCallWaitTicks = StopwatchExtensions.MicrosecondsToTicks (Configuration.MaxCallWait);
            ulong rpcsExecuted = 0;

            // Calls left for later by an update that threw
            rpcContinuations.AddRange (rpcDeferredContinuations);
            rpcDeferredContinuations.Clear ();
            UpdateServers ();

            while (true) {
                WaitForRequests (budgetEnd, maxCallWaitTicks);
                if (rpcContinuations.Count == 0)
                    break;
                rpcsExecuted += ExecuteRequests (budgetEnd);

                if (TickHeld) {
                    heldTick = true;
                    continue;
                }

                // A hold ended in this update, so the game takes the tick before another hold
                if (heldTick)
                    break;

                if (Stopwatch.GetTimestamp () > budgetEnd)
                    break;
            }

            // Send the responses held back for clients with more requests queued, as a
            // request left for the next update holds back the responses before it
            for (int i = 0; i < Servers.Count; i++)
                Servers [i].InnerServer.Flush ();

            // The waiting and deferred calls run in the next update
            var tmp = rpcContinuations;
            rpcContinuations = rpcDeferredContinuations;
            rpcDeferredContinuations = tmp;

            if (Stopwatch.GetTimestamp () >= budgetEnd)
                frameBound = true;
            PollTicks += rpcPollTimer.ElapsedTicks;
            ExecTicks += rpcExecTimer.ElapsedTicks;

            RPCsExecuted += rpcsExecuted;
            DeferredCalls = (uint)rpcContinuations.Count;
            frameExec += rpcExecTimer.ElapsedTicks;
            frameWait += rpcPollTimer.ElapsedTicks;
        }

        /// <summary>
        /// Poll for requests until one arrives, waiting for bytes to arrive between polls. Waits
        /// for the client holding the tick, or for a client's next call as <see cref="CallWait"/>
        /// decides, up to <paramref name="budgetEnd"/>.
        /// </summary>
        void WaitForRequests (long budgetEnd, long maxCallWait)
        {
            rpcPollTimer.Start ();
            var woken = false;
            while (true) {
                // Cleared before the poll, so that bytes arriving during it end the wait
                Arrivals.Reset ();
                PollRequests ();
                // A wake that brought no request may be a new connection, a handshake or a
                // disconnect, which the servers handle in their update
                if (rpcContinuations.Count == 0 && woken) {
                    UpdateServers ();
                    PollRequests ();
                }
                if (rpcContinuations.Count > 0)
                    break;
                // Wait for the client holding the tick. Its disconnect also sets the signal
                if (TickHeld) {
                    heldTick = true;
                    woken = Arrivals.WaitUntil (tickHoldDeadline);
                    continue;
                }
                var waitDeadline = CallWaitDeadline (budgetEnd, maxCallWait);
                if (waitDeadline == 0)
                    break;
                woken = Arrivals.WaitUntil (waitDeadline);
            }
            rpcPollTimer.Stop ();
        }

        /// <summary>
        /// Execute the polled requests, deferring those past <paramref name="budgetEnd"/> to the
        /// next update unless the tick is held. Returns the number executed.
        /// </summary>
        ulong ExecuteRequests (long budgetEnd)
        {
            ulong executed = 0;
            rpcExecTimer.Start ();
            executingRPCs = true;
            int i = 0;
            try {
                for (; i < rpcContinuations.Count; i++) {
                    var continuation = rpcContinuations [i];

                    // The client disconnected after its request was read
                    if (!continuation.Client.Connected) {
                        continuation.Dispose ();
                        continue;
                    }

                    if (!TickHeld && Stopwatch.GetTimestamp () > budgetEnd) {
                        rpcDeferredContinuations.Add (continuation);
                        continue;
                    }

                    if (ExecuteContinuation (continuation)) {
                        ClientState state;
                        if (clients.TryGetValue (continuation.Client.Guid, out state))
                            state.CallWait.ResponseSent (Stopwatch.GetTimestamp ());
                    } else {
                        ReleaseTickToWait (continuation.Client);
                        rpcDeferredContinuations.Add (continuation);
                    }
                    executed++;
                }
            } catch {
                // After a throw, the request that threw is dropped and those after it run in
                // the next update
                if (i < rpcContinuations.Count)
                    rpcContinuations [i].Dispose ();
                throw;
            } finally {
                for (int j = i + 1; j < rpcContinuations.Count; j++)
                    rpcDeferredContinuations.Add (rpcContinuations [j]);
                rpcContinuations.Clear ();
                executingRPCs = false;
                rpcExecTimer.Stop ();
            }
            return executed;
        }

        /// <summary>
        /// Accept new connections, and move the others through their handshakes, approval and
        /// disconnects.
        /// </summary>
        void UpdateServers ()
        {
            for (int i = 0; i < Servers.Count; i++)
                Servers [i].InnerServer.Update ();
        }

        /// <summary>
        /// The earliest timestamp, before the end of the update's budget, to wait until for a
        /// client's next call, or zero to wait for none.
        /// </summary>
        long CallWaitDeadline (long budgetEnd, long maxCallWait)
        {
            long now = Stopwatch.GetTimestamp ();
            if (now >= budgetEnd)
                return 0;
            long earliest = 0;
            for (int i = 0; i < clientOrder.Count; i++) {
                bool budgetLimited;
                var deadline = clientOrder [i].CallWait.Deadline (now, budgetEnd - now, maxCallWait, out budgetLimited);
                if (budgetLimited)
                    frameBound = true;
                if (deadline != 0 && (earliest == 0 || deadline < earliest))
                    earliest = deadline;
            }
            if (earliest > budgetEnd)
                frameBound = true;
            return earliest == 0 ? 0 : Math.Min (earliest, budgetEnd);
        }

        HashSet<IClient<IMessageStream>> pollRequestsCurrentClients = new HashSet<IClient<IMessageStream>> ();

        /// <summary>
        /// Poll connected clients for new requests.
        /// Adds a continuation to the queue for any client with a new request,
        /// if a continuation is not already being processed for the client.
        /// </summary>
        void PollRequests ()
        {
            if (clientOrder.Count == 0)
                return;
            pollRequestsCurrentClients.Clear ();
            for (int i = 0; i < rpcContinuations.Count; i++)
                pollRequestsCurrentClients.Add (rpcContinuations [i].Client);
            for (int i = 0; i < rpcDeferredContinuations.Count; i++)
                pollRequestsCurrentClients.Add (rpcDeferredContinuations [i].Client);
            for (int i = 0; i < clientOrder.Count; i++) {
                var state = clientOrder [i];
                var client = state.Client;
                var stream = client.Stream;
                Request request;
                RequestContinuation continuation;
                try {
                    if (pollRequestsCurrentClients.Contains (client) || !stream.DataAvailable)
                        continue;
                    request = stream.Read ();
                    continuation = new RequestContinuation (client, request);
                } catch (System.Exception e) {
                    // No request exists to tie a response to, so the connection ends. The
                    // connection logs the end of the session
                    if (Logger.ShouldLog (Logger.Severity.Debug))
                        Logger.WriteLine ("Failed to read a request from client " + client.Label () + ": " + e, Logger.Severity.Debug);
                    client.Stream.Disconnect (DisconnectReason.MalformedMessage, "Failed to read a request: " + e.Message);
                    continue;
                }
                state.CallWait.RequestArrived (request.Arrived != 0 ? request.Arrived : Stopwatch.GetTimestamp ());
                rpcContinuations.Add (continuation);
                state.LastActivity = Stopwatch.GetTimestamp ();
            }
        }

        /// <summary>
        /// Execute the continuation and send a response to the client. Returns false, sending
        /// nothing, while a call in it waits.
        /// </summary>
        bool ExecuteContinuation (RequestContinuation continuation)
        {
            var client = continuation.Client;

            Response response;
            try {
                CallContext.Set (client, Configuration.VerboseErrors);
                response = continuation.Run ();
                if (response == null)
                    return false;
            } catch (System.Exception e) {
                continuation.Dispose ();
                response = new Response { Id = continuation.Id, Error = Service.Services.Instance.HandleException (e) };
            } finally {
                CallContext.Clear ();
            }

            client.Stream.Write (response);
            if (Logger.ShouldLog (Logger.Severity.Debug))
                LogCalls (continuation, response);
            return true;
        }

        /// <summary>
        /// Dispose the operations a client's requests are waiting on, which runs their cleanup
        /// as soon as the client disconnects. The update drops the requests.
        /// </summary>
        void DisposeRequests (IClient client)
        {
            DisposeRequests (rpcContinuations, client);
            DisposeRequests (rpcDeferredContinuations, client);
        }

        static void DisposeRequests (List<RequestContinuation> continuations, IClient client)
        {
            foreach (var continuation in continuations) {
                if (continuation.Client.Guid == client.Guid)
                    continuation.Dispose ();
            }
        }

        /// <summary>
        /// Log the calls in a request and the error of each one that failed, as one line.
        /// The stack traces of the errors follow it.
        /// </summary>
        static void LogCalls (RequestContinuation continuation, Response response)
        {
            var text = new StringBuilder ("Client ");
            text.Append (continuation.Client.Label ());
            if (response.HasError) {
                text.Append (" sent a request that failed: ");
                text.Append (Describe (response.Error));
                AppendStackTrace (text, response.Error);
            } else {
                text.Append (" called ");
                var calls = continuation.Calls;
                for (int i = 0; i < calls.Count; i++) {
                    if (i > 0)
                        text.Append (", ");
                    var procedure = calls [i].Procedure;
                    text.Append (procedure != null ? procedure.FullyQualifiedName : "an unknown procedure");
                    var result = i < response.Results.Count ? response.Results [i] : null;
                    if (result != null && result.HasError) {
                        text.Append (" (failed: ");
                        text.Append (Describe (result.Error));
                        text.Append (')');
                    }
                }
                foreach (var result in response.Results)
                    if (result.HasError)
                        AppendStackTrace (text, result.Error);
            }
            Logger.WriteLine (text.ToString (), Logger.Severity.Debug);
        }

        /// <summary>
        /// An error's name and description, for a log line.
        /// </summary>
        static string Describe (Error error)
        {
            return string.IsNullOrEmpty (error.Exception) ? error.Description : error.Exception + ": " + error.Description;
        }

        /// <summary>
        /// Append an error's stack trace on the lines after a log line, if it has one.
        /// </summary>
        static void AppendStackTrace (StringBuilder text, Error error)
        {
            if (!string.IsNullOrEmpty (error.StackTrace)) {
                text.Append (Environment.NewLine);
                text.Append (error.StackTrace.TrimEnd ());
            }
        }
    }
}
