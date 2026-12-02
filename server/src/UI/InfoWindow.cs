using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace KRPC.UI
{
    sealed class InfoWindow : Window
    {
        const float windowWidth = 300f;
        const float nameWidth = 140f;
        const float valueWidth = 150f;
        const float indentWidth = 12f;
        GUIStyle labelStyle, nameLabelStyle, indentedNameLabelStyle, valueLabelStyle, separatorStyle, buttonStyle;

        const string frameText = "Frame";
        const string frameRateText = "Frame rate";
        const string budgetText = "Budget";
        const string serverTimeText = "Server time";
        const string executingText = "Executing";
        const string waitingText = "Waiting";
        const string streamTimeText = "Streams";

        const string callsText = "Calls";
        const string callRateText = "Call rate";
        const string limitedByText = "Limited by";
        const string medianTurnaroundText = "Median turnaround";
        const string deferredCallsText = "Deferred calls";
        const string callsExecutedText = "Calls executed";

        const string streamsText = "Streams";
        const string openStreamsText = "Open streams";
        const string evaluationsText = "Evaluations";
        const string updatesSentText = "Updates sent";

        const string networkText = "Network";
        const string readText = "Read";
        const string writtenText = "Written";

        const string noValueText = "-";
        const string limitSlowGameText = "Slow game";
        const string limitBudgetText = "Budget";
        const string limitMaxCallWaitText = "Max. call wait";
        const string limitClientText = "Client";

        const string clearStatisticsText = "Clear statistics";

        protected override void Init ()
        {
            Title = "kRPC Server Info";

            Style.fixedWidth = windowWidth;

            var skin = Skin.DefaultSkin;

            labelStyle = new GUIStyle (skin.label);
            labelStyle.margin = new RectOffset (0, 0, 0, 0);

            nameLabelStyle = new GUIStyle (skin.label);
            nameLabelStyle.margin = new RectOffset (0, 0, 0, 0);
            nameLabelStyle.fixedWidth = nameWidth;

            indentedNameLabelStyle = new GUIStyle (nameLabelStyle);
            indentedNameLabelStyle.padding.left += (int)indentWidth;

            valueLabelStyle = new GUIStyle (skin.label);
            valueLabelStyle.margin = new RectOffset (0, 0, 0, 0);
            valueLabelStyle.fixedWidth = valueWidth;

            separatorStyle = GUILayoutExtensions.SectionSeparatorStyle ();

            buttonStyle = new GUIStyle (skin.button);
            buttonStyle.margin = new RectOffset (0, 0, 0, 0);
        }

        const float updateTime = 0.2f;
        readonly Stopwatch sinceUpdate = Stopwatch.StartNew ();
        bool update = true;
        // The value shown in each row, by label, refreshed every updateTime seconds
        readonly IDictionary<string, string> values = new Dictionary<string, string> ();

        // The value is built only when it is shown for the first time or refreshed. Pass a
        // lambda that captures nothing, so that a draw allocates no delegate
        void DrawInfo (string label, Func<string> value, bool indented = false)
        {
            if (update || !values.ContainsKey (label))
                values [label] = value ();
            GUILayout.BeginHorizontal ();
            GUILayout.Label (label, indented ? indentedNameLabelStyle : nameLabelStyle);
            GUILayout.Label (values [label], valueLabelStyle);
            GUILayout.EndHorizontal ();
        }

        void DrawSection (string title)
        {
            GUILayout.Label (title, labelStyle);
        }

        protected override void Draw (bool needRescale)
        {
            if (needRescale) {
                int scaledFontSize = Style.fontSize;
                Style.fixedWidth = windowWidth * GameSettings.UI_SCALE;
                labelStyle.fontSize = scaledFontSize;
                nameLabelStyle.fontSize = scaledFontSize;
                nameLabelStyle.fixedWidth = nameWidth * GameSettings.UI_SCALE;
                indentedNameLabelStyle.fontSize = scaledFontSize;
                indentedNameLabelStyle.fixedWidth = nameWidth * GameSettings.UI_SCALE;
                indentedNameLabelStyle.padding.left = nameLabelStyle.padding.left + (int)(indentWidth * GameSettings.UI_SCALE);
                valueLabelStyle.fontSize = scaledFontSize;
                valueLabelStyle.fixedWidth = valueWidth * GameSettings.UI_SCALE;
                buttonStyle.fontSize = scaledFontSize;
                ResetHeight ();
            }

            update = sinceUpdate.Elapsed.TotalSeconds > updateTime;
            if (update)
                sinceUpdate.Restart ();

            GUILayout.BeginVertical ();

            DrawSection (frameText);
            DrawInfo (frameRateText, () => StatisticsText.FrameRate (Core.Instance.FrameRate, Core.Instance.Configuration));
            DrawInfo (budgetText, () => StatisticsText.Milliseconds (Core.Instance.BudgetPerFrame));
            DrawInfo (serverTimeText, () => StatisticsText.Milliseconds (Core.Instance.TimePerFrame));
            DrawInfo (executingText, () => StatisticsText.Milliseconds (Core.Instance.ExecTimePerFrame), true);
            DrawInfo (waitingText, () => StatisticsText.Milliseconds (Core.Instance.WaitTimePerFrame), true);
            DrawInfo (streamTimeText, () => StatisticsText.Milliseconds (Core.Instance.StreamTimePerFrame), true);

            GUILayoutExtensions.Separator (separatorStyle);

            DrawSection (callsText);
            DrawInfo (callRateText, () => StatisticsText.Count (Core.Instance.RPCRate) + " calls/s");
            DrawInfo (limitedByText, () => Limit (Core.Instance.CallRateLimit));
            DrawInfo (medianTurnaroundText, () => {
                var turnaround = Core.Instance.MedianTurnaround;
                return turnaround > 0 ? StatisticsText.Milliseconds (turnaround) : noValueText;
            });
            DrawInfo (deferredCallsText, () => StatisticsText.Count (Core.Instance.DeferredCalls));
            DrawInfo (callsExecutedText, () => StatisticsText.Count (Core.Instance.RPCsExecuted));

            GUILayoutExtensions.Separator (separatorStyle);

            DrawSection (streamsText);
            DrawInfo (openStreamsText, () => StatisticsText.Count (Core.Instance.Streams));
            DrawInfo (evaluationsText, () => StatisticsText.Count (Core.Instance.StreamEvaluationRate) + "/s (" + StatisticsText.Count (Core.Instance.StreamEvaluations) + ")");
            DrawInfo (updatesSentText, () => StatisticsText.Count (Core.Instance.StreamUpdatesSent));

            GUILayoutExtensions.Separator (separatorStyle);

            DrawSection (networkText);
            DrawInfo (readText, () => StatisticsText.BytesToString ((ulong)Core.Instance.BytesReadRate) + "/s (" + StatisticsText.BytesToString (Core.Instance.BytesRead) + ")");
            DrawInfo (writtenText, () => StatisticsText.BytesToString ((ulong)Core.Instance.BytesWrittenRate) + "/s (" + StatisticsText.BytesToString (Core.Instance.BytesWritten) + ")");

            GUILayoutExtensions.Separator (separatorStyle);

            if (GUILayout.Button (clearStatisticsText, buttonStyle))
                Core.Instance.ClearStats ();

            GUILayout.EndVertical ();
            GUI.DragWindow ();
        }

        static string Limit (CallRateLimit limit)
        {
            switch (limit) {
            case CallRateLimit.SlowGame:
                return limitSlowGameText;
            case CallRateLimit.Budget:
                return limitBudgetText;
            case CallRateLimit.MaxCallWait:
                return limitMaxCallWaitText;
            case CallRateLimit.Client:
                return limitClientText;
            default:
                return noValueText;
            }
        }
    }
}
