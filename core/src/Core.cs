using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using KRPC.Scheduling;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Utils;

namespace KRPC
{
    /// <summary>
    /// The kRPC core, which executes the calls the servers receive and updates the streams.
    /// A singleton, obtained from <see cref="Instance"/>.
    /// </summary>
    public sealed class Core
    {
        /// <summary>
        /// The servers.
        /// </summary>
        public IReadOnlyList<Server.Server> Servers {
            get { return servers; }
        }

        readonly List<Server.Server> servers = new List<Server.Server> ();

        // A connected client: its wait policy, its streams by id, and its stream update
        // message, reused on every update
        sealed class ClientState
        {
            public readonly IClient<IMessageStream> Client;
            public readonly CallWait CallWait = new CallWait ();
            public readonly Dictionary<ulong, Service.Stream> Streams = new Dictionary<ulong, Service.Stream> ();
            public readonly StreamUpdate StreamUpdate = new StreamUpdate ();

            public ClientState (IClient<IMessageStream> client)
            {
                Client = client;
            }
        }

        Dictionary<Guid, ClientState> clients = new Dictionary<Guid, ClientState> ();
        // The connected clients, polled for requests in the order they connected
        List<ClientState> clientOrder = new List<ClientState> ();
        // The calls to execute in this update: new requests, and calls the previous update yielded or deferred
        List<RequestContinuation> rpcContinuations = new List<RequestContinuation> ();
        // The streams to remove, with their client, removed outside the loop over the streams
        Dictionary<ulong, ClientState> removeStreams = new Dictionary<ulong, ClientState> ();
        // The id of the next stream. Ids are shared by every client and never reused, so an id at or
        // above this one was never issued
        ulong nextStreamId = 0;

        // The client holding the game on the current tick, and the timestamp its hold runs
        // out at. One client at a time, as a hold means no other client's calls run
        IClient<IMessageStream> tickHoldClient;
        long tickHoldDeadline;

        // Whether the update is executing calls a client made. A stream or an event runs after
        // the calls, so a hold taken there would outlast the update
        bool executingRPCs;

        static Core instance;

        /// <summary>
        /// The server version string, set by the server plugin on startup.
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// Get the core instance
        /// </summary>
        public static Core Instance {
            get {
                if (instance == null)
                    instance = new Core ();
                return instance;
            }
        }

        Core ()
        {
            Service.Services.Init();
        }

        /// <summary>
        /// Event triggered when a server starts
        /// </summary>
        public event EventHandler<ServerStartedEventArgs> OnServerStarted;

        /// <summary>
        /// Event triggered when a server stops
        /// </summary>
        public event EventHandler<ServerStoppedEventArgs> OnServerStopped;

        /// <summary>
        /// Event triggered when a client is requesting a connection
        /// </summary>
        public event EventHandler<ClientRequestingConnectionEventArgs> OnClientRequestingConnection;

        /// <summary>
        /// Event triggered when a client has disconnected
        /// </summary>
        public event EventHandler<ClientDisconnectedEventArgs> OnClientDisconnected;

        /// <summary>
        /// Event triggered at the start of an update, before it executes any calls.
        /// </summary>
        public event EventHandler OnBeforeCalls;

        /// <summary>
        /// Event triggered once an update has executed the calls it received, before it
        /// produces stream updates.
        /// </summary>
        public event EventHandler OnAfterCalls;

        internal void ClientConnected (IClient<IMessageStream> client)
        {
            var state = new ClientState (client);
            clients [client.Guid] = state;
            clientOrder.Add (state);
        }

        internal void ClientDisconnected (IClient<IMessageStream> client)
        {
            ClientState state;
            if (clients.TryGetValue (client.Guid, out state)) {
                foreach (var id in state.Streams.Keys.ToArray ())
                    RemoveStreamInternal (state, id);
                clients.Remove (client.Guid);
                clientOrder.Remove (state);
            }
            if (HoldsTick (client))
                ReleaseTickHold ();
            OnClientDisconnected?.Invoke (this, new ClientDisconnectedEventArgs (client));
        }

        /// <summary>
        /// Get a list of all clients connected to the server.
        /// </summary>
        public IEnumerable<IClient> Clients {
            get { return clients.Values.Select (x => (IClient)x.Client); }
        }

        /// <summary>
        /// Event triggered when a client performs some activity
        /// </summary>
        public event EventHandler<ClientActivityEventArgs> OnClientActivity;

        /// <summary>
        /// Add a server to the core.
        /// </summary>
        public void Add (Server.Server server)
        {
            servers.Add (server);
            Configure (server);
            Logger.WriteLine ("Added server '" + server.Name + "'");
        }

        /// <summary>
        /// Remove a server from the core.
        /// </summary>
        public void Remove (Guid id)
        {
            for (var i = 0; i < Servers.Count; i++) {
                var server = Servers [i];
                if (server.Id == id) {
                    if (server.Running)
                        server.Stop ();
                    servers.RemoveAt (i);
                    Logger.WriteLine ("Removed server '" + server.Name + "'");
                    return;
                }
            }
            throw new KeyNotFoundException (id.ToString ());
        }

        /// <summary>
        /// Replace a server object. The object is matched using the id of the replacement.
        /// </summary>
        public void Replace (Server.Server newServer)
        {
            for (var i = 0; i < Servers.Count; i++) {
                var server = Servers [i];
                if (server.Id == newServer.Id) {
                    if (server.Running)
                        server.Stop ();
                    servers [i] = newServer;
                    Configure (newServer);
                    Logger.WriteLine ("Updated server '" + server.Name + "' to '" + newServer.Name + "'");
                    return;
                }
            }
            throw new KeyNotFoundException (newServer.Id.ToString ());
        }

        /// <summary>
        /// The settings a server runs with, its own and those every server shares, for a log
        /// line.
        /// </summary>
        internal static string SettingsText (Server.Server server)
        {
            var text = new StringBuilder ();
            text.Append ("protocol = ").Append (server.Protocol);
            text.Append (", address = ").Append (server.Address);
            var settings = server.InnerServer as ISettingsText;
            if (settings != null)
                settings.AppendSettings (text);
            Configuration.Instance.AppendSettings (text);
            return text.ToString ();
        }

        void Configure (Server.Server server)
        {
            var inner = server.InnerServer;
            inner.OnStarted += (s, e) => {
                Logger.WriteLine ("Server '" + server.Name + "' started on " + server.Address);
                Logger.WriteLine ("Server '" + server.Name + "' settings: " + SettingsText (server));
                AnyRunning = true;
                OnServerStarted?.Invoke (this, new ServerStartedEventArgs (server));
            };
            inner.OnStopped += (s, e) => {
                Logger.WriteLine ("Server '" + server.Name + "' stopped");
                AnyRunning = Servers.Any (x => x.Running);
                // The object store and the expression constants are shared by every
                // server, so they are only emptied once they have all stopped
                if (!AnyRunning) {
                    ObjectStore.Clear ();
                    Service.KRPC.Expression.ClearConstants ();
                }
                OnServerStopped?.Invoke (this, new ServerStoppedEventArgs (server));
            };
            inner.OnClientRequestingConnection += (s, e) => RequestingConnection (e.Client, e.Request);
            inner.OnClientConnected += (s, e) => ClientConnected (e.Client);
            inner.OnClientDisconnected += (s, e) => ClientDisconnected (e.Client);
        }

        /// <summary>
        /// Allow a client to connect if the configuration accepts connections automatically,
        /// otherwise raise <see cref="OnClientRequestingConnection"/>.
        /// </summary>
        void RequestingConnection (IClient client, ClientConnectionRequest request)
        {
            if (Configuration.Instance.AutoAcceptConnections) {
                if (Logger.ShouldLog (Logger.Severity.Debug))
                    Logger.WriteLine ("Auto-accepting the connection from client " + client.Label () + " ('" + client.Name + "')", Logger.Severity.Debug);
                request.Allow ();
                return;
            }
            OnClientRequestingConnection?.Invoke (this, new ClientRequestingConnectionEventArgs (client, request));
        }

        /// <summary>
        /// Start a server, logging a failure. Returns the exception the server failed with, or
        /// null if it started.
        /// </summary>
        public ServerException Start (Server.Server server)
        {
            try {
                server.Start ();
                return null;
            } catch (ServerException exn) {
                Logger.WriteLine (StartFailureText (server, exn), Logger.Severity.Error);
                return exn;
            }
        }

        static string StartFailureText (Server.Server server, ServerException exn)
        {
            return "Failed to start server '" + server.Name + "': " + exn.Message;
        }

        /// <summary>
        /// Start every server that is not running.
        /// </summary>
        /// <remarks>
        /// A server that fails to start leaves the others to start. Throws a
        /// <see cref="ServerException"/> naming each failed server, once every server has been tried.
        /// </remarks>
        internal void StartAll ()
        {
            var failures = new List<string> ();
            ServerException first = null;
            foreach (var server in Servers) {
                if (server.Running)
                    continue;
                var exn = Start (server);
                if (exn == null)
                    continue;
                failures.Add (StartFailureText (server, exn));
                first = first ?? exn;
            }
            if (first != null)
                throw new ServerException (string.Join ("; ", failures.ToArray ()), first);
        }

        /// <summary>
        /// Stop all servers.
        /// </summary>
        public void StopAll ()
        {
            foreach (var server in Servers) {
                if (server.Running)
                    server.Stop ();
            }
        }

        /// <summary>
        /// Whether any server is running.
        /// </summary>
        public bool AnyRunning { get; private set; }

        ExponentialMovingAverage bytesReadRate = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage bytesWrittenRate = new ExponentialMovingAverage (0.25);

        /// <summary>
        /// Get the total number of bytes read from the network.
        /// </summary>
        public ulong BytesRead {
            get {
                ulong read = 0;
                for (int i = 0; i < Servers.Count; i++)
                    read += Servers [i].BytesRead;
                return read;
            }
        }

        /// <summary>
        /// Get the total number of bytes written to the network.
        /// </summary>
        public ulong BytesWritten {
            get {
                ulong written = 0;
                for (int i = 0; i < Servers.Count; i++)
                    written += Servers [i].BytesWritten;
                return written;
            }
        }

        /// <summary>
        /// Bytes read from the network per second.
        /// </summary>
        public float BytesReadRate {
            get { return bytesReadRate.Value; }
        }

        /// <summary>
        /// Bytes written to the network per second.
        /// </summary>
        public float BytesWrittenRate {
            get { return bytesWrittenRate.Value; }
        }

        ExponentialMovingAverage rpcRate = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage streamEvaluationRate = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage frameRate = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage timePerFrame = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage execTimePerFrame = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage waitTimePerFrame = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage streamTimePerFrame = new ExponentialMovingAverage (0.25);
        ExponentialMovingAverage budgetBoundShare = new ExponentialMovingAverage (0.25);

        /// <summary>
        /// Total number of RPCs executed.
        /// </summary>
        public ulong RPCsExecuted { get; private set; }

        /// <summary>
        /// Number of RPCs processed per second.
        /// </summary>
        public float RPCRate {
            get { return rpcRate.Value; }
        }

        /// <summary>
        /// Frames per second.
        /// </summary>
        public float FrameRate {
            get { return frameRate.Value; }
        }

        /// <summary>
        /// The server's time per frame, in seconds: executing calls, waiting for them and
        /// updating streams.
        /// </summary>
        public float TimePerFrame {
            get { return timePerFrame.Value; }
        }

        /// <summary>
        /// Time spent executing calls per frame, in seconds.
        /// </summary>
        public float ExecTimePerFrame {
            get { return execTimePerFrame.Value; }
        }

        /// <summary>
        /// Time spent waiting for calls per frame, in seconds.
        /// </summary>
        public float WaitTimePerFrame {
            get { return waitTimePerFrame.Value; }
        }

        /// <summary>
        /// Time spent updating streams per frame, in seconds.
        /// </summary>
        public float StreamTimePerFrame {
            get { return streamTimePerFrame.Value; }
        }

        /// <summary>
        /// The share of recent frames in which the budget stopped the server, from 0 to 1.
        /// </summary>
        internal float BudgetBoundShare {
            get { return budgetBoundShare.Value; }
        }

        /// <summary>
        /// The median of the clients' recent turnarounds, the time from a response being sent
        /// to the client's next request arriving, in seconds. Zero with none measured.
        /// </summary>
        public float MedianTurnaround {
            get {
                turnarounds.Clear ();
                for (int i = 0; i < clientOrder.Count; i++)
                    clientOrder [i].CallWait.CopyTurnarounds (turnarounds);
                if (turnarounds.Count == 0)
                    return 0;
                turnarounds.Sort ();
                return (float)turnarounds [turnarounds.Count / 2] / Stopwatch.Frequency;
            }
        }

        readonly List<long> turnarounds = new List<long> ();

        // The share of frames the budget stops the server in, past which the budget is the limit
        const float budgetBoundLimit = 0.5f;
        // The share of the target frame rate below which the game is slow
        const float slowFrameRateShare = 0.95f;

        /// <summary>
        /// What holds the call rate down.
        /// </summary>
        public CallRateLimit CallRateLimit {
            get {
                var config = Configuration.Instance;
                if (RPCRate < 1)
                    return CallRateLimit.None;
                if (config.AdaptiveRateControl && BudgetAtFloor &&
                    FrameRate < config.TargetFrameRate * slowFrameRateShare)
                    return CallRateLimit.SlowGame;
                if (BudgetBoundShare > budgetBoundLimit)
                    return CallRateLimit.Budget;
                if (MedianTurnaround * 1e6f > config.MaxCallWait)
                    return CallRateLimit.MaxCallWait;
                return CallRateLimit.Client;
            }
        }

        /// <summary>
        /// Number of calls left for the next update, because the update ran out of time or
        /// the call yielded.
        /// </summary>
        public uint DeferredCalls { get; private set; }

        /// <summary>
        /// Number of open streams, events included.
        /// </summary>
        public uint Streams { get; private set; }

        /// <summary>
        /// Total number of stream evaluations, one per stream per update.
        /// </summary>
        public ulong StreamEvaluations { get; private set; }

        /// <summary>
        /// Total number of stream update messages sent to clients.
        /// </summary>
        public ulong StreamUpdatesSent { get; private set; }

        /// <summary>
        /// Number of stream evaluations per second.
        /// </summary>
        public float StreamEvaluationRate {
            get { return streamEvaluationRate.Value; }
        }

        /// <summary>
        /// Clear the server statistics: the totals, the averages and each server's bytes read
        /// and written.
        /// </summary>
        public void ClearStats ()
        {
            RPCsExecuted = 0;
            StreamEvaluations = 0;
            StreamUpdatesSent = 0;
            foreach (var average in new [] {
                bytesReadRate, bytesWrittenRate, rpcRate, streamEvaluationRate, frameRate,
                timePerFrame, execTimePerFrame, waitTimePerFrame, streamTimePerFrame,
                budgetBoundShare })
                average.Reset ();
            for (int i = 0; i < Servers.Count; i++)
                Servers [i].ClearStats ();
        }

        Stopwatch updateTimer = Stopwatch.StartNew ();

        // Running totals for the benchmarks: the number of updates, and the stopwatch ticks
        // spent in them, in polling for calls, in executing calls and in updating streams
        internal ulong Updates;
        internal long UpdateTicks;
        internal long PollTicks;
        internal long ExecTicks;
        internal long StreamTicks;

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

            rpcRate.Update ((float)((RPCsExecuted - startRPCsExecuted) / timeElapsed));
            streamEvaluationRate.Update ((float)((StreamEvaluations - startStreamEvaluations) / timeElapsed));
            bytesReadRate.Update ((float)((BytesRead - startBytesRead) / timeElapsed));
            bytesWrittenRate.Update ((float)((BytesWritten - startBytesWritten) / timeElapsed));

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
            hostEndsFrames = true;
            FrameEnded (0);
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
            hostEndsFrames = true;
            FrameEnded ((long)(period * Stopwatch.Frequency));
        }

        void FrameEnded (long period)
        {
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
            var config = Configuration.Instance;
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

        // Whether a client held the tick during the update. A tick is held at most once, and
        // the budget ignores a held frame
        bool heldTick;

        Stopwatch rpcPollTimer = new Stopwatch ();
        Stopwatch rpcExecTimer = new Stopwatch ();
        List<RequestContinuation> rpcYieldedContinuations = new List<RequestContinuation> ();

        /// <summary>
        /// Receive and execute calls for up to <paramref name="allowance"/> stopwatch ticks,
        /// leaving the rest for the next update. With no request waiting, wait for a client's
        /// next call as <see cref="CallWait"/> decides. While a client holds the tick, its calls
        /// are waited for and executed until the hold ends, with no time limit.
        /// </summary>
        void UpdateRPCs (long allowance)
        {
            long rpcStart = Stopwatch.GetTimestamp ();
            long budgetEnd = rpcStart + allowance;
            rpcPollTimer.Reset ();
            rpcExecTimer.Reset ();
            heldTick = false;
            long maxCallWaitTicks = StopwatchExtensions.MicrosecondsToTicks (Configuration.Instance.MaxCallWait);
            ulong rpcsExecuted = 0;

            rpcYieldedContinuations.Clear ();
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

            // Clears the flag left set by an earlier update that threw while executing calls
            executingRPCs = false;

            // Send the responses held back for clients with more requests queued, as a
            // request left for the next update holds back the responses before it
            for (int i = 0; i < Servers.Count; i++)
                Servers [i].InnerServer.Flush ();

            // The yielded and deferred calls run in the next update
            var tmp = rpcContinuations;
            rpcContinuations = rpcYieldedContinuations;
            rpcYieldedContinuations = tmp;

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
            for (int i = 0; i < rpcContinuations.Count; i++) {
                var continuation = rpcContinuations [i];

                // The client disconnected after its request was read
                if (!continuation.Client.Connected)
                    continue;

                if (!TickHeld && Stopwatch.GetTimestamp () > budgetEnd) {
                    rpcYieldedContinuations.Add (continuation);
                    continue;
                }

                try {
                    ExecuteContinuation (continuation);
                    ClientState state;
                    if (clients.TryGetValue (continuation.Client.Guid, out state))
                        state.CallWait.ResponseSent (Stopwatch.GetTimestamp ());
                } catch (YieldException<RequestContinuation> e) {
                    rpcYieldedContinuations.Add (e.Value);
                    ReleaseTickToYield (e.Value.Client);
                }
                executed++;
            }
            executingRPCs = false;
            rpcContinuations.Clear ();
            rpcExecTimer.Stop ();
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

            foreach (var state in clientOrder) {
                var client = state.Client;
                var clientStreams = state.Streams.Values;
                if (clientStreams.Count == 0)
                    continue;
                CallContext.Set (client);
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
            CallContext.Clear ();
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
        /// Hold the game on the current tick for a client, so that the calls it makes next are
        /// executed in this tick rather than in later ones. Yields to the next tick if this one
        /// has already been held and let go.
        /// </summary>
        internal void HoldTick (IClient caller)
        {
            if (!executingRPCs)
                throw new InvalidOperationException (
                    "The tick can only be held by a client making a call, " +
                    "not by a stream or an event");
            var client = ConnectedClient (caller).Client;
            // Renewing a hold would let a client hold the game for as long as it liked
            if (TickHeld)
                throw new InvalidOperationException (
                    tickHoldClient.Guid == caller.Guid
                    ? "This client is already holding the tick"
                    : "Another client is holding the tick");
            // One hold per tick. Holding a tick that has already been held and released would
            // defer it a second time, so the call waits for the next tick
            if (heldTick)
                throw new YieldException<Action> (() => HoldTick (caller));
            tickHoldClient = client;
            tickHoldDeadline = Stopwatch.GetTimestamp () +
                StopwatchExtensions.MicrosecondsToTicks (Configuration.Instance.TickHoldTimeout);
            if (Logger.ShouldLog (Logger.Severity.Debug))
                Logger.WriteLine ("Client " + client.Label () + " is holding the tick", Logger.Severity.Debug);
        }

        /// <summary>
        /// Let the game move on from the current tick. Does nothing if the client is not
        /// holding it, as when its hold has already ended.
        /// </summary>
        internal void ReleaseTick (IClient caller)
        {
            if (!HoldsTick (caller))
                return;
            if (Logger.ShouldLog (Logger.Severity.Debug))
                Logger.WriteLine ("Client " + tickHoldClient.Label () + " released the tick", Logger.Severity.Debug);
            ReleaseTickHold ();
        }

        /// <summary>
        /// Let the game move on from the current tick and hold the next one. The hold yields,
        /// and its continuation runs at the start of the next update, before any polling.
        /// </summary>
        internal void NextTick (IClient caller)
        {
            ReleaseTick (caller);
            HoldTick (caller);
        }

        /// <summary>
        /// Whether a client is holding the game on this tick. Ends a hold that has run out of
        /// time or whose client has disconnected.
        /// </summary>
        bool TickHeld {
            get {
                if (tickHoldClient == null)
                    return false;
                if (Stopwatch.GetTimestamp () >= tickHoldDeadline) {
                    Logger.WriteLine (
                        "Client " + tickHoldClient.Label () + " held the tick for longer than the " +
                        "timeout allows, so the game has moved on without it",
                        Logger.Severity.Warning);
                    ReleaseTickHold ();
                    return false;
                }
                // Clients are only reconciled between updates, so an update holding a tick
                // checks for itself that the client is still connected
                if (!clients.ContainsKey (tickHoldClient.Guid) || !tickHoldClient.Connected) {
                    Logger.WriteLine (
                        "Client " + tickHoldClient.Label () + " disconnected while holding the tick",
                        Logger.Severity.Warning);
                    ReleaseTickHold ();
                    return false;
                }
                return true;
            }
        }

        /// <summary>
        /// End a client's hold on the tick because a call it made yielded. Only a later update
        /// runs the call, and the hold stops a later update.
        /// </summary>
        void ReleaseTickToYield (IClient<IMessageStream> client)
        {
            if (!HoldsTick (client))
                return;
            Logger.WriteLine (
                "Client " + client.Label () + " called a procedure that takes more than one " +
                "update to finish while holding the tick, so the hold has ended",
                Logger.Severity.Warning);
            ReleaseTickHold ();
        }

        bool HoldsTick (IClient client)
        {
            return tickHoldClient != null && tickHoldClient.Guid == client.Guid;
        }

        void ReleaseTickHold ()
        {
            tickHoldClient = null;
            tickHoldDeadline = 0;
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
            ClientState state;
            var stream = GetStream (caller, streamId, out state);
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
            ClientState state;
            if (GetStream (caller, streamId, out state) != null)
                removeStreams [streamId] = state;
        }

        /// <summary>
        /// The client's stream with the given id, or null if the stream has ended.
        /// Throws an exception if the id has never been issued.
        /// </summary>
        Service.Stream GetStream (IClient caller, ulong streamId, out ClientState state)
        {
            state = ConnectedClient (caller);
            if (streamId >= nextStreamId)
                throw new ArgumentException ("No stream exists with id " + streamId, nameof (streamId));
            Service.Stream stream;
            state.Streams.TryGetValue (streamId, out stream);
            return stream;
        }

        /// <summary>
        /// The connected client with the caller's identifier. Throws an exception if there is none.
        /// </summary>
        ClientState ConnectedClient (IClient caller)
        {
            ClientState state;
            if (!clients.TryGetValue (caller.Guid, out state))
                throw new InvalidOperationException ("No client is connected with this identifier");
            return state;
        }

        /// <summary>
        /// Remove a client's stream. Returns false if the client has no stream with the id, as
        /// for a client that disconnected after the removal was queued.
        /// </summary>
        bool RemoveStreamInternal (ClientState state, ulong id)
        {
            if (!state.Streams.Remove (id))
                return false;
            state.Client.Stream.StreamRemoved (id);
            Streams--;
            return true;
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
            for (int i = 0; i < rpcYieldedContinuations.Count; i++)
                pollRequestsCurrentClients.Add (rpcYieldedContinuations [i].Client);
            for (int i = 0; i < clientOrder.Count; i++) {
                var state = clientOrder [i];
                var client = state.Client;
                var stream = client.Stream;
                try {
                    if (!pollRequestsCurrentClients.Contains (client) && stream.DataAvailable) {
                        Request request = stream.Read ();
                        state.CallWait.RequestArrived (request.Arrived != 0 ? request.Arrived : Stopwatch.GetTimestamp ());
                        OnClientActivity?.Invoke (this, new ClientActivityEventArgs (client));
                        rpcContinuations.Add (new RequestContinuation (client, request));
                    }
                } catch (System.Exception e) {
                    // No request exists to tie a response to, so the connection ends. The
                    // connection logs the end of the session
                    if (Logger.ShouldLog (Logger.Severity.Debug))
                        Logger.WriteLine ("Failed to read a request from client " + client.Label () + ": " + e, Logger.Severity.Debug);
                    client.Stream.Disconnect (DisconnectReason.MalformedMessage, "Failed to read a request: " + e.Message);
                }
            }
        }

        /// <summary>
        /// Execute the continuation and send a response to the client,
        /// or throw a YieldException if the continuation is not complete.
        /// </summary>
        static void ExecuteContinuation (RequestContinuation continuation)
        {
            var client = continuation.Client;

            Response response;
            try {
                CallContext.Set (client);
                response = continuation.Run ();
            } catch (YieldException) {
                throw;
            } catch (System.Exception e) {
                response = new Response { Id = continuation.Id, Error = Service.Services.Instance.HandleException (e) };
            } finally {
                CallContext.Clear ();
            }

            client.Stream.Write (response);
            if (Logger.ShouldLog (Logger.Severity.Debug))
                LogCalls (continuation, response);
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
