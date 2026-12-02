using System;
using System.Collections.Generic;
using System.Diagnostics;
using KRPC.Utils;

namespace KRPC.UI
{
    /// <summary>
    /// The model of the server info window: the core's statistics in sections, refreshed a few
    /// times a second so that they can be read.
    /// </summary>
    public sealed class InfoModel
    {
        /// <summary>The window title.</summary>
        public const string TitleText = "kRPC Server Info";
        /// <summary>The text of the button that clears the statistics.</summary>
        public const string ClearText = "Clear statistics";

        // Seconds between refreshes of the values
        const double RefreshInterval = 0.2;
        const string NoValueText = "-";

        /// <summary>
        /// A section of rows under a heading.
        /// </summary>
        public sealed class Section
        {
            internal Section (string heading, IList<Row> rows)
            {
                Heading = heading;
                Rows = rows;
            }

            /// <summary>The heading.</summary>
            public string Heading { get; private set; }

            /// <summary>The rows.</summary>
            public IList<Row> Rows { get; private set; }
        }

        /// <summary>
        /// A statistic.
        /// </summary>
        public sealed class Row
        {
            readonly Func<Core, string> value;

            internal Row (string label, Func<Core, string> value, bool indented = false)
            {
                Label = label;
                this.value = value;
                Indented = indented;
            }

            /// <summary>The label.</summary>
            public string Label { get; private set; }

            /// <summary>Whether the row is a part of the row above it.</summary>
            public bool Indented { get; private set; }

            /// <summary>The value, as of the last refresh.</summary>
            public string Value { get; private set; }

            internal void Refresh (Core core)
            {
                Value = value (core);
            }
        }

        readonly Core core;
        readonly Func<double> clock;
        double refreshed;

        internal InfoModel (Core core) : this (core, StopwatchSeconds ())
        {
        }

        /// <summary>
        /// The model, refreshed by a clock in seconds, for the tests.
        /// </summary>
        internal InfoModel (Core core, Func<double> clock)
        {
            this.core = core;
            this.clock = clock;
            // Each value takes the core, so that its lambda captures nothing
            Sections = new List<Section> {
                new Section ("Frame", new List<Row> {
                    new Row ("Frame rate", x => StatisticsText.FrameRate (x.FrameRate, x.Configuration)),
                    new Row ("Budget", x => StatisticsText.Milliseconds (x.BudgetPerFrame)),
                    new Row ("Server time", x => StatisticsText.Milliseconds (x.TimePerFrame)),
                    new Row ("Executing", x => StatisticsText.Milliseconds (x.ExecTimePerFrame), true),
                    new Row ("Waiting", x => StatisticsText.Milliseconds (x.WaitTimePerFrame), true),
                    new Row ("Streams", x => StatisticsText.Milliseconds (x.StreamTimePerFrame), true)
                }.AsReadOnly ()),
                new Section ("Calls", new List<Row> {
                    new Row ("Call rate", x => StatisticsText.Count (x.RPCRate) + " calls/s"),
                    new Row ("Limited by", x => Limit (x.CallRateLimit)),
                    new Row ("Median turnaround", x => x.MedianTurnaround > 0 ? StatisticsText.Milliseconds (x.MedianTurnaround) : NoValueText),
                    new Row ("Deferred calls", x => StatisticsText.Count (x.DeferredCalls)),
                    new Row ("Calls executed", x => StatisticsText.Count (x.RPCsExecuted))
                }.AsReadOnly ()),
                new Section ("Streams", new List<Row> {
                    new Row ("Open streams", x => StatisticsText.Count (x.Streams)),
                    new Row ("Evaluations", x => StatisticsText.CountRate (x.StreamEvaluationRate, x.StreamEvaluations)),
                    new Row ("Updates sent", x => StatisticsText.Count (x.StreamUpdatesSent))
                }.AsReadOnly ()),
                new Section ("Network", new List<Row> {
                    new Row ("Read", x => StatisticsText.BytesRate (x.BytesReadRate, x.BytesRead)),
                    new Row ("Written", x => StatisticsText.BytesRate (x.BytesWrittenRate, x.BytesWritten))
                }.AsReadOnly ())
            }.AsReadOnly ();
            Refresh ();
        }

        static Func<double> StopwatchSeconds ()
        {
            var stopwatch = Stopwatch.StartNew ();
            return () => stopwatch.ElapsedSeconds ();
        }

        /// <summary>
        /// The sections, in order.
        /// </summary>
        public IList<Section> Sections { get; private set; }

        /// <summary>
        /// Refresh the values, if it is time to. Called before each draw.
        /// </summary>
        public void Update ()
        {
            if (clock () - refreshed > RefreshInterval)
                Refresh ();
        }

        /// <summary>
        /// Clear the statistics.
        /// </summary>
        public void Clear ()
        {
            core.ClearStats ();
            Refresh ();
        }

        void Refresh ()
        {
            refreshed = clock ();
            for (var i = 0; i < Sections.Count; i++) {
                var rows = Sections [i].Rows;
                for (var j = 0; j < rows.Count; j++)
                    rows [j].Refresh (core);
            }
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
