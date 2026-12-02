using System;
using System.Collections.Generic;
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
        DateTime lastUpdate = DateTime.MinValue;
        bool update;

        public InfoWindow (Core core, bool show, Tuple<float, float, float, float> rect)
            : base ("kRPC Server Info", "KRPC-INF", new float2 (340, 680), show, rect)
        {
            this.core = core;
        }

        protected override void DrawWindow (IViewport viewport)
        {
            var now = DateTime.UtcNow;
            update = (now - lastUpdate).TotalSeconds > UpdateInterval;
            if (update)
                lastUpdate = now;
            var config = Configuration.Instance;

            ConsoleWidgets.RegionHeader ("Frame");
            DrawInfo ("Frame rate", StatisticsText.FrameRate (core.FrameRate, config));
            DrawInfo ("Budget", StatisticsText.Milliseconds (core.BudgetPerFrame));
            DrawInfo ("Server time", StatisticsText.Milliseconds (core.TimePerFrame));
            DrawInfo ("  Executing", StatisticsText.Milliseconds (core.ExecTimePerFrame));
            DrawInfo ("  Waiting", StatisticsText.Milliseconds (core.WaitTimePerFrame));
            DrawInfo ("  Streams", StatisticsText.Milliseconds (core.StreamTimePerFrame));

            ConsoleWidgets.RegionHeader ("Calls");
            DrawInfo ("Call rate", StatisticsText.Count (core.RPCRate) + " calls/s");
            DrawInfo ("Limited by", Limit (core.CallRateLimit));
            var turnaround = core.MedianTurnaround;
            DrawInfo ("Median turnaround", turnaround > 0 ? StatisticsText.Milliseconds (turnaround) : NoValueText);
            DrawInfo ("Deferred calls", StatisticsText.Count (core.DeferredCalls));
            DrawInfo ("Calls executed", StatisticsText.Count (core.RPCsExecuted));

            ConsoleWidgets.RegionHeader ("Streams");
            DrawInfo ("Open streams", StatisticsText.Count (core.Streams));
            DrawInfo ("Evaluations", StatisticsText.Count (core.StreamEvaluationRate) + "/s (" + StatisticsText.Count (core.StreamEvaluations) + ")");
            DrawInfo ("Updates sent", StatisticsText.Count (core.StreamUpdatesSent));

            ConsoleWidgets.RegionHeader ("Network");
            DrawInfo ("Read", StatisticsText.BytesToString ((ulong)core.BytesReadRate) + "/s (" + StatisticsText.BytesToString (core.BytesRead) + ")");
            DrawInfo ("Written", StatisticsText.BytesToString ((ulong)core.BytesWrittenRate) + "/s (" + StatisticsText.BytesToString (core.BytesWritten) + ")");

            ConsoleWidgets.Rule ();
            if (ConsoleWidgets.Button ("Clear statistics"))
                core.ClearStats ();
        }

        void DrawInfo (string label, string value)
        {
            if (update || !values.ContainsKey (label))
                values [label] = value;
            ConsoleWidgets.Readout (label, values [label]);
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
