using System.Collections.Generic;
using System.Diagnostics;
using KRPC.Scheduling;
using KRPC.Utils;

namespace KRPC
{
    public sealed partial class Core
    {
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

        // Running totals for the benchmarks: the number of updates, and the stopwatch ticks
        // spent in them, in polling for calls, in executing calls and in updating streams
        internal ulong Updates;
        internal long UpdateTicks;
        internal long PollTicks;
        internal long ExecTicks;
        internal long StreamTicks;
    }
}
