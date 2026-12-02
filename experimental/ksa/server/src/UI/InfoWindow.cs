using System;
using System.Collections.Generic;
using System.Diagnostics;
using Brutal.Numerics;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The server statistics window.
    /// </summary>
    sealed class InfoWindow : ConsoleWindow
    {
        const string NoValueText = "-";
        // Seconds between updates of the values, so that they can be read
        const double UpdateInterval = 0.2;

        readonly Core core;
        readonly Dictionary<string, string> values = new Dictionary<string, string> ();
        readonly Stopwatch sinceUpdate = Stopwatch.StartNew ();
        bool update;

        public InfoWindow (Core core, bool show, Tuple<float, float, float, float> rect)
            : base ("kRPC Server Info", "KRPC-INF", new float2 (340, 680), show, rect)
        {
            this.core = core;
        }

        protected override void DrawWindow (IViewport viewport)
        {
            update = sinceUpdate.Elapsed.TotalSeconds > UpdateInterval;
            if (update)
                sinceUpdate.Restart ();

            ConsoleWidgets.RegionHeader ("Frame");
            DrawInfo ("Frame rate", x => StatisticsText.FrameRate (x.FrameRate, Configuration.Instance));
            DrawInfo ("Budget", x => StatisticsText.Milliseconds (x.BudgetPerFrame));
            DrawInfo ("Server time", x => StatisticsText.Milliseconds (x.TimePerFrame));
            DrawInfo ("  Executing", x => StatisticsText.Milliseconds (x.ExecTimePerFrame));
            DrawInfo ("  Waiting", x => StatisticsText.Milliseconds (x.WaitTimePerFrame));
            DrawInfo ("  Streams", x => StatisticsText.Milliseconds (x.StreamTimePerFrame));

            ConsoleWidgets.RegionHeader ("Calls");
            DrawInfo ("Call rate", x => StatisticsText.Count (x.RPCRate) + " calls/s");
            DrawInfo ("Limited by", x => Limit (x.CallRateLimit));
            DrawInfo ("Median turnaround", x => {
                var turnaround = x.MedianTurnaround;
                return turnaround > 0 ? StatisticsText.Milliseconds (turnaround) : NoValueText;
            });
            DrawInfo ("Deferred calls", x => StatisticsText.Count (x.DeferredCalls));
            DrawInfo ("Calls executed", x => StatisticsText.Count (x.RPCsExecuted));

            ConsoleWidgets.RegionHeader ("Streams");
            DrawInfo ("Open streams", x => StatisticsText.Count (x.Streams));
            DrawInfo ("Evaluations", x => StatisticsText.Count (x.StreamEvaluationRate) + "/s (" + StatisticsText.Count (x.StreamEvaluations) + ")");
            DrawInfo ("Updates sent", x => StatisticsText.Count (x.StreamUpdatesSent));

            ConsoleWidgets.RegionHeader ("Network");
            DrawInfo ("Read", x => StatisticsText.BytesToString ((ulong)x.BytesReadRate) + "/s (" + StatisticsText.BytesToString (x.BytesRead) + ")");
            DrawInfo ("Written", x => StatisticsText.BytesToString ((ulong)x.BytesWrittenRate) + "/s (" + StatisticsText.BytesToString (x.BytesWritten) + ")");

            ConsoleWidgets.Rule ();
            if (ConsoleWidgets.Button ("Clear statistics"))
                core.ClearStats ();
        }

        // The value is built only on an update, and takes the core so that its lambda captures
        // nothing
        void DrawInfo (string label, Func<Core, string> value)
        {
            if (update || !values.TryGetValue (label, out var text)) {
                text = value (core);
                values [label] = text;
            }
            ConsoleWidgets.Readout (label, text);
        }

        static string Limit (CallRateLimit limit)
        {
            switch (limit) {
            case CallRateLimit.SlowGame:
                return "Slow game";
            case CallRateLimit.Budget:
                return "Budget";
            case CallRateLimit.MaxCallWait:
                return "Max. call wait";
            case CallRateLimit.Client:
                return "Client";
            default:
                return NoValueText;
            }
        }
    }
}
