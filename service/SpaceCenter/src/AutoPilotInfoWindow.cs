#pragma warning disable 1591

using System;
using System.Collections.Generic;
using System.Globalization;
using KRPC.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KRPC.SpaceCenter
{
    /// <summary>
    /// An Apollo-era control-panel style window showing the live state of a vessel's auto-pilot:
    /// backlit annunciator lamps for status (dim when nominal, amber to flag a problem), and
    /// digital register readouts for the numeric target, attitude error, inner-loop PID gains,
    /// oscillation detector/gate/mitigation values and aerodynamic limits. One instance per
    /// vessel, managed by <see cref="AutoPilotInfoAddon"/>.
    /// </summary>
    /// <remarks>
    /// The draw methods run each frame in the same order. The first run after the expanded
    /// sections change builds the cells, and each later run updates the cells in that order.
    /// </remarks>
    public class AutoPilotInfoWindow : Window
    {
        // Panel colors, matched to the stock navball's speed display: the register text and the
        // ENGAGED lamp use the navball's readout green, amber is the caution color.
        static readonly Color green = new Color (0.00f, 1.00f, 0.00f);
        static readonly Color amber = new Color (1.00f, 0.72f, 0.10f);
        // Background of the digital registers, and the unlit lamp color, so an off lamp matches
        // a register cell: the dark gray behind the navball's speed text (#3A3A3F).
        static readonly Color registerBackground = new Color (0.227f, 0.227f, 0.247f);
        // Text color of an unlit status lamp (and of a data lamp that is not live): faint gray
        // "engraved" text on the dark lamp background.
        static readonly Color engravedGrey = new Color (0.55f, 0.55f, 0.55f);
        // The tooltip's outline and fill, darker than the registers so it reads as a layer
        // above them
        static readonly Color tooltipBorder = new Color (0.55f, 0.55f, 0.55f);
        static readonly Color tooltipBackground = new Color (0.10f, 0.10f, 0.12f);

        const float baseWidth = 250f;

        // Point sizes of the panel's monospace font: body text (registers, lamps, labels) and
        // the slightly smaller sub-labels (column headers).
        const int BodyFontSize = 12;
        const int SmallFontSize = 10;

        // The space between the cells of a row, and at its ends
        const float cellSpacing = 2f;
        // The space above and below the cells of a row, and of a row of column headers
        const float cellMargin = 1f;
        const float headerMargin = 3f;
        // The width of a section's expand arrow, and the space after it
        const float arrowWidth = 16f;
        const float arrowSpacing = 4f;

        public Guid VesselId { get; set; }

        /// <summary>
        /// The position of the window among the vessels' windows, which cascade.
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// How a cell draws its text: font, size, weight, alignment, padding and whether it
        /// wraps.
        /// </summary>
        sealed class CellStyle
        {
            public Font Font;
            public int FontSize;
            public FontStyle FontStyle;
            public TextAnchor Alignment;
            public RectOffset Padding;
            public bool Wrap;
        }

        /// <summary>
        /// A cell built by a draw method, kept to be updated on the later runs.
        /// </summary>
        sealed class Cell
        {
            public Image Background;
            public Text Label;
            public RawImage Icon;
        }

        CellStyle lampStyle, registerStyle, registerCenterStyle, rowLabelStyle, headerStyle, columnHeadStyle, nameStyle;
        Color labelColor;
        Font monoFont;
        // The width of one of the panel's four columns
        float column;

        // The titles of the expanded sections, shared by the windows of every vessel
        static readonly HashSet<string> expandedSections = new HashSet<string> { "TARGET", "ATTITUDE ERROR" };
        static readonly string [] sections = {
            "TARGET", "ATTITUDE ERROR", "PID GAIN", "OSCILLATION", "GATES", "MITIGATIONS", "AERODYNAMICS"
        };

        Transform panel;
        // The expanded sections the panel was built for, one bit per section
        int builtFor = -1;
        bool building;
        readonly List<Cell> cells = new List<Cell> ();
        int nextCell;
        Transform row;
        Transform lastRow;

        RectTransform tooltip;
        Text tooltipText;
        Transform tooltipRow;

        protected override float Width {
            get { return baseWidth; }
        }

        // On the right of the screen, down a little and in from the edge, clear of the
        // application launcher at the top right. Each further window cascades down and left
        protected override Vector2? DefaultPosition (Vector2 size)
        {
            var scale = CanvasScale;
            return new Vector2 (Screen.width - size.x - 60f * scale - 30f * Index, 80f * scale + 30f * Index);
        }

        static CellStyle CellStyleOf (Font font, int size, FontStyle fontStyle, TextAnchor alignment, RectOffset padding)
        {
            return new CellStyle {
                Font = font, FontSize = size, FontStyle = fontStyle, Alignment = alignment, Padding = padding
            };
        }

        protected override void Build ()
        {
            Title = "AutoPilot";
            var skin = Skin.DefaultSkin;
            labelColor = skin.label.normal.textColor;

            // A fixed-width (monospace) font across the panel lines up the digital readouts and
            // columns. The names cover Windows and Linux. The title keeps the stock font.
            monoFont = Font.CreateDynamicFontFromOSFont (
                new [] { "Consolas", "Courier New", "DejaVu Sans Mono", "Liberation Mono", "monospace" }, BodyFontSize);
            lampStyle = CellStyleOf (monoFont, BodyFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, new RectOffset (4, 4, 4, 4));
            // Registers carry data, and the lamps carry status, so the registers read in plain
            // white
            registerStyle = CellStyleOf (monoFont, BodyFontSize, FontStyle.Bold, TextAnchor.MiddleRight, new RectOffset (6, 6, 4, 4));
            // For cells whose content reads better centered (the tool name, the percentages)
            registerCenterStyle = CellStyleOf (monoFont, BodyFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, new RectOffset (6, 6, 4, 4));
            rowLabelStyle = CellStyleOf (monoFont, BodyFontSize, FontStyle.Normal, TextAnchor.MiddleLeft, new RectOffset (2, 2, 2, 2));
            headerStyle = CellStyleOf (monoFont, BodyFontSize, FontStyle.Bold, TextAnchor.MiddleLeft, new RectOffset (0, 0, 0, 0));
            // Centered, so it reads over both the right-aligned registers and the centered lamps
            columnHeadStyle = CellStyleOf (monoFont, SmallFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, new RectOffset (4, 4, 0, 0));
            // The vessel's name, in the stock font, which wraps
            nameStyle = CellStyleOf (Skin.Font, FontSize, FontStyle.Normal, TextAnchor.UpperLeft, new RectOffset (0, 0, 0, 2));
            nameStyle.Wrap = true;

            // Four columns, with the gaps between them and at the ends, fill the content
            column = (ContentWidth - 5f * cellSpacing) / 4f;

            panel = new GameObject ("panel", typeof (RectTransform)).transform;
            panel.SetParent (Content, false);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup> ();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            BuildTooltip ();
        }

        protected override void Refresh ()
        {
            var key = 0;
            for (var i = 0; i < sections.Length; i++) {
                if (expandedSections.Contains (sections [i]))
                    key |= 1 << i;
            }
            building = key != builtFor;
            if (building) {
                builtFor = key;
                for (var i = panel.childCount - 1; i >= 0; i--) {
                    var child = panel.GetChild (i);
                    child.SetParent (null, false);
                    Destroy (child.gameObject);
                }
                cells.Clear ();
                tooltipRow = null;
                tooltip.gameObject.SetActive (false);
            }
            nextCell = 0;
            Draw ();
        }

        string DisplayName ()
        {
            var vessel = FlightGlobalsExtensions.FindVesselById (VesselId);
            return vessel == null ? "Vessel" : vessel.GetDisplayName ();
        }

        void Draw ()
        {
            var ap = Services.AutoPilot.GetEngaged (VesselId);
            bool engaged = ap != null;

            BeginRow (0, 0, 0, 0);
            Text (DisplayName (), nameStyle, 0, null, labelColor);
            EndRow ();

            // Engagement annunciator lamp: green when engaged and controlling, amber HELD while
            // the engaged auto-pilot is held inert on the launch clamps (PRELAUNCH).
            var held = engaged && ap.Held;
            BeginRow ();
            Lamp (held ? "HELD" : "ENGAGED", engaged, held ? amber : green, 4);
            EndRow ();
            RowTooltip ("Auto-pilot engagement. HELD: engaged but held inert on the launch clamps.");

            if (Section ("TARGET"))
                DrawTarget (ap, engaged);
            if (Section ("ATTITUDE ERROR"))
                DrawAttitudeError (ap, engaged);
            if (Section ("PID GAIN"))
                DrawPIDGain (ap, engaged);
            if (Section ("OSCILLATION"))
                DrawOscillation (ap, engaged);
            if (Section ("GATES"))
                DrawGates (ap, engaged);
            if (Section ("MITIGATIONS"))
                DrawMitigations (ap, engaged);
            if (Section ("AERODYNAMICS"))
                DrawAerodynamics (ap, engaged);
        }

        // Target: axis column headers, then the target the auto-pilot is tracking right now
        // (CURRENT) and below it the commanded target (COMMAND). COMMAND is shown only while
        // smoothing is active (TargetSmoothingTime > 0), as CURRENT always equals the command
        // without it. RLL is blank when no specific roll is held. Values carry a degree
        // symbol, so the section needs no unit label.
        void DrawTarget (Services.AutoPilot ap, bool engaged)
        {
            bool showCmd = engaged && ap.TargetSmoothingTime > 0;
            AxisColumnHeader ("PCH", "HDG", "RLL");
            BeginRow ();
            RowLabel ("CURRENT");
            Register (engaged ? Deg (ap.CurrentTargetPitch) : Blank);
            Register (engaged ? Deg (ap.CurrentTargetHeading) : Blank);
            Register (engaged ? DegOrBlank (ap.CurrentTargetRoll) : Blank);
            EndRow ();
            RowTooltip ("Target the auto-pilot is tracking right now (slewed toward COMMAND when target smoothing is on).");
            BeginRow ();
            RowLabel ("COMMAND");
            Register (showCmd ? Deg (ap.TargetPitch) : Blank);
            Register (showCmd ? Deg (ap.TargetHeading) : Blank);
            Register (showCmd ? DegOrBlank (ap.TargetRoll) : Blank);
            EndRow ();
            RowTooltip ("Commanded (requested) target; shown while target smoothing is still slewing CURRENT toward it.");
        }

        // Attitude error: the four axis column headers on one row, error lamps on the next,
        // each dim within the AutoPilot.Wait() stopping angle threshold and amber outside it.
        // These are errors to the CURRENT (tracked) target, so they stay small while a
        // smoothed change is being slewed in.
        void DrawAttitudeError (Services.AutoPilot ap, bool engaged)
        {
            BeginRow (headerMargin);
            ColumnHead ("TOT");
            ColumnHead ("PCH");
            ColumnHead ("HDG");
            ColumnHead ("RLL");
            EndRow ();
            // CurrentRollError throws when roll is not held, so only read it when it is (mirrors the
            // CurrentTargetRoll NaN guard the other roll readouts use).
            float errorThreshold = engaged ? ap.StoppingAngleThreshold : 0f;
            bool rollShown = engaged && !float.IsNaN (ap.CurrentTargetRoll);
            BeginRow ();
            ErrorLamp (engaged, engaged ? ap.CurrentError : 0f, errorThreshold);
            ErrorLamp (engaged, engaged ? ap.CurrentPitchError : 0f, errorThreshold);
            HeadingErrorLamp (engaged, engaged ? ap.CurrentHeadingError : 0f, errorThreshold, engaged ? ap.CurrentPitch : 0f);
            ErrorLamp (rollShown, rollShown ? ap.CurrentRollError : 0f, errorThreshold);
            EndRow ();
            RowTooltip ("Attitude error to the current target, total and per axis. Amber when outside the stopping angle threshold.");
        }

        // Inner-loop PID gains (autotuned each tick when AutoTune is on): axis column headers,
        // then a Kp, a Ki and a gimbal LAG row.
        void DrawPIDGain (Services.AutoPilot ap, bool engaged)
        {
            var gainP = engaged ? ap.PitchPIDGains : null;
            var gainR = engaged ? ap.RollPIDGains : null;
            var gainY = engaged ? ap.YawPIDGains : null;
            AxisColumnHeader ("PCH", "YAW", "RLL");
            BeginRow ();
            RowLabel ("KP");
            Register (gainP == null ? Blank : Gain (gainP.Item1));
            Register (gainY == null ? Blank : Gain (gainY.Item1));
            Register (gainR == null ? Blank : Gain (gainR.Item1));
            EndRow ();
            RowTooltip ("Inner rate-loop proportional gain (set by the autotuner each tick when auto-tune is on).");
            BeginRow ();
            RowLabel ("KI");
            Register (gainP == null ? Blank : Gain (gainP.Item2));
            Register (gainY == null ? Blank : Gain (gainY.Item2));
            Register (gainR == null ? Blank : Gain (gainR.Item2));
            EndRow ();
            RowTooltip ("Inner rate-loop integral gain (set by the autotuner each tick when auto-tune is on).");
            var lag = engaged ? ap.GimbalLag : null;
            BeginRow ();
            RowLabel ("LAG");
            Register (lag == null ? Blank : Seconds (lag.Item1));
            Register (lag == null ? Blank : Seconds (lag.Item3));
            Register (lag == null ? Blank : Seconds (lag.Item2));
            EndRow ();
            RowTooltip ("Time constant of the engine gimbals' response, which the autotuner lowers the bandwidth for.");
        }

        // Oscillation handling, mirroring the controller's detector, gates and mitigations
        // structure. DETECTOR: the per-axis structural level, the post-floor loop bandwidth,
        // the estimated mode frequency and the control-output envelope. GATES: the [0,1]
        // weights that decide how strongly the mitigations engage. MITIGATIONS: one combined
        // mode and engagement lamp per individually controllable mitigation, dim whenever the
        // mitigation is not acting (manually Off or automatically idle), amber when engaged.
        void DrawOscillation (Services.AutoPilot ap, bool engaged)
        {
            var level = engaged ? ap.OscillationLevel : null;
            // Beyond reach of a level of 0 when disengaged, so the lamp stays green while not engaged.
            double latchThreshold = engaged ? ap.OscillationLatchThreshold : double.PositiveInfinity;
            AxisColumnHeader ("PCH", "YAW", "RLL");
            // Structural-wobble level the detector reads off the measured angular rate, per axis.
            BeginRow ();
            RowLabel ("STRUC");
            LevelLamp (engaged, level == null ? 0 : level.Item1, engaged && ap.PitchYawOscillationLatched, latchThreshold);
            LevelLamp (engaged, level == null ? 0 : level.Item3, engaged && ap.PitchYawOscillationLatched, latchThreshold);
            LevelLamp (engaged, level == null ? 0 : level.Item2, engaged && ap.RollOscillationLatched, latchThreshold);
            EndRow ();
            RowTooltip ("Structural oscillation measurement: bending-mode chatter detected in the measured rate, per axis. Amber: at the latch threshold, or latched.");

            TwoColumnHeader ("PCH/YAW", "RLL");

            // Control-output oscillation envelope per group: the about-mean amplitude of the
            // delivered command that drives the back-off gate, lit amber at or above the engage
            // threshold.
            var oscThreshold = engaged ? ap.OscillationControlThreshold : double.PositiveInfinity;
            BeginRow ();
            RowLabel ("CTRL");
            OscCell (engaged, engaged ? ap.PitchYawControlOscillation : 0.0, oscThreshold, 2);
            OscCell (engaged, engaged ? ap.RollControlOscillation : 0.0, oscThreshold);
            EndRow ();
            RowTooltip ("Oscillation envelope of the delivered control output. Amber at the level that engages BACKOFF.");

            // Estimated structural mode frequency per group (held estimator value).
            BeginRow ();
            RowLabel ("FREQ");
            RegisterCentered (engaged ? FreqText (ap.PitchYawOscillationDetectedFrequency) : Blank, 2);
            RegisterCentered (engaged ? FreqText (ap.RollOscillationDetectedFrequency) : Blank);
            EndRow ();
            RowTooltip ("Estimated structural mode frequency; holds the last acquired lock. Routes the rate filter (FILTER).");
        }

        // The gates: HOLD (the pointing-error hold factor, global), LATCH (the detector's
        // persistent flexible-craft verdict), RAMP (the eased latch weight), BACKOFF (the
        // limit-cycle back-off) and GATE (the net hold-gated mitigation level,
        // ramp * max(hold, bko), which drives the floor and the feedforward cut).
        void DrawGates (Services.AutoPilot ap, bool engaged)
        {
            var ramp = engaged ? ap.SuppressionRamp : null;
            var backoff = engaged ? ap.OscillationBackoff : null;
            var mitigation = engaged ? ap.MitigationLevel : null;
            TwoColumnHeader ("PCH/YAW", "RLL");
            BeginRow ();
            RowLabel ("HOLD");
            RegisterCentered (engaged ? Percent (ap.PitchYawHoldFactor) : Blank, 2);
            RegisterCentered (engaged ? Percent (ap.RollHoldFactor) : Blank);
            EndRow ();
            RowTooltip ("Hold factor: 100% holding attitude, 0% slewing. Gates the latched mitigations via GATE.");
            BeginRow ();
            RowLabel ("LATCH");
            LatchLamp (engaged && ap.PitchYawOscillationLatched, 2);
            LatchLamp (engaged && ap.RollOscillationLatched, 1);
            EndRow ();
            RowTooltip ("The detector's persistent verdict that the craft is flexible; lasts for the rest of the engagement.");
            BeginRow ();
            RowLabel ("RAMP");
            GateLamp (engaged, GroupMax (ramp), 2);
            GateLamp (engaged, ramp == null ? 0.0 : ramp.Item2);
            EndRow ();
            RowTooltip ("Eased weight of the latched mitigations, ramped in/out so the control does not step.");
            BeginRow ();
            RowLabel ("BACKOFF");
            GateLamp (engaged, GroupMax (backoff), 2);
            GateLamp (engaged, backoff == null ? 0.0 : backoff.Item2);
            EndRow ();
            RowTooltip ("Limit-cycle back-off: keeps the mitigations engaged while CTRL shows a sustained oscillation during a slew.");
            BeginRow ();
            RowLabel ("GATE");
            GateLamp (engaged, GroupMax (mitigation), 2);
            GateLamp (engaged, mitigation == null ? 0.0 : mitigation.Item2);
            EndRow ();
            RowTooltip ("Net mitigation level, RAMP × max(HOLD, BACKOFF); drives FLOOR and FFCUT.");
        }

        // The mitigations, one combined mode and engagement lamp each. FILTER is the rate
        // filter, per group, showing the tool Automatic routed to or the forced tool. FLOOR is
        // the bandwidth-floor engagement, FFCUT the applied feedforward-cut fraction, and
        // SMOOTH the output-smoothing blend weight.
        void DrawMitigations (Services.AutoPilot ap, bool engaged)
        {
            var mitigation = engaged ? ap.MitigationLevel : null;
            var ffCut = engaged ? ap.FeedforwardCut : null;
            var outWeight = engaged ? ap.OutputFilterWeight : null;
            TwoColumnHeader ("PCH/YAW", "RLL");
            BeginRow ();
            RowLabel ("FILTER");
            RateFilterLamp (engaged, engaged ? ap.PitchYawRateFilterMode : default (Services.RateFilterMode),
                engaged ? ap.ActiveSuppressionTool (0) : 0, 2);
            RateFilterLamp (engaged, engaged ? ap.RollRateFilterMode : default (Services.RateFilterMode),
                engaged ? ap.ActiveSuppressionTool (1) : 0);
            EndRow ();
            RowTooltip ("Rate filter suppressing the structural mode in the measured rate: a notch or low-pass, routed by FREQ.");
            var floorMode = engaged ? ap.OscillationBandwidthFloorMode : default (Services.MitigationMode);
            BeginRow ();
            RowLabel ("FLOOR");
            MitigationLamp (engaged, floorMode, GroupMax (mitigation), 2);
            MitigationLamp (engaged, floorMode, mitigation == null ? 0.0 : mitigation.Item2);
            EndRow ();
            RowTooltip ("Bandwidth floor: pulls the inner-loop bandwidth down on a latched axis while holding.");
            var ffMode = engaged ? ap.OscillationFeedforwardMode : default (Services.MitigationMode);
            BeginRow ();
            RowLabel ("FFCUT");
            MitigationLamp (engaged, ffMode, GroupMax (ffCut), 2);
            MitigationLamp (engaged, ffMode, ffCut == null ? 0.0 : ffCut.Item2);
            EndRow ();
            RowTooltip ("Feedforward cut: fraction of the feedforward removed on a latched axis while holding.");
            var outMode = engaged ? ap.OscillationOutputFilterMode : default (Services.MitigationMode);
            BeginRow ();
            RowLabel ("SMOOTH");
            MitigationLamp (engaged, outMode, GroupMax (outWeight), 2);
            MitigationLamp (engaged, outMode, outWeight == null ? 0.0 : outWeight.Item2);
            EndRow ();
            RowTooltip ("Output smoothing: low-pass blend applied to the delivered control output.");
        }

        // Aerodynamic handling, per roll-invariant axis. SURF scales the other rows: the rate
        // limit and the reversal time apply in proportion to it, and an axis with no control
        // surface torque has none of them.
        void DrawAerodynamics (Services.AutoPilot ap, bool engaged)
        {
            AxisColumnHeader ("PCH", "YAW", "RLL");
            var share = engaged ? ap.SurfaceShare : null;
            BeginRow ();
            RowLabel ("SURF");
            RegisterCentered (share == null ? Blank : Percent (share.Item1));
            RegisterCentered (share == null ? Blank : Percent (share.Item3));
            RegisterCentered (share == null ? Blank : Percent (share.Item2));
            EndRow ();
            RowTooltip ("Share of the available torque that comes from control surfaces.");
            bool limitOn = engaged && ap.LimitAngularVelocity;
            var limit = engaged ? ap.AngularVelocityLimit : null;
            var maxRate = engaged ? ap.MaxAngularVelocity : null;
            var target = engaged ? ap.TargetAngularVelocity : null;
            BeginRow ();
            RowLabel ("LIMIT");
            RateLimitLamp (limitOn, limit, maxRate, target, t => t.Item1);
            RateLimitLamp (limitOn, limit, maxRate, target, t => t.Item3);
            RateLimitLamp (limitOn, limit, maxRate, target, t => t.Item2);
            EndRow ();
            RowTooltip ("Angular velocity limit toward the target, in °/s. Amber while the aerodynamic limit holds the target rate.");
            var lag = engaged ? ap.ActuatorLag : null;
            BeginRow ();
            RowLabel ("LAG");
            Register (lag == null ? Blank : Seconds (lag.Item1));
            Register (lag == null ? Blank : Seconds (lag.Item3));
            Register (lag == null ? Blank : Seconds (lag.Item2));
            EndRow ();
            RowTooltip ("Time for the control surfaces to reverse, added to the stopping distance.");
            var limited = engaged ? ap.ActuatorLimitedFraction : null;
            double limitedThreshold = engaged ? ap.ActuatorLimitedThreshold : double.PositiveInfinity;
            BeginRow ();
            RowLabel ("SLEW");
            OscCell (engaged, limited == null ? 0.0 : limited.Item1, limitedThreshold);
            OscCell (engaged, limited == null ? 0.0 : limited.Item3, limitedThreshold);
            OscCell (engaged, limited == null ? 0.0 : limited.Item2, limitedThreshold);
            EndRow ();
            RowTooltip ("Fraction of recent ticks the control surface speed held back the command. Amber at the level that engages BWCUT.");
            var actuatorBackoff = engaged ? ap.ActuatorBackoff : null;
            BeginRow ();
            RowLabel ("BWCUT");
            GateLamp (engaged, actuatorBackoff == null ? 0.0 : 1.0 - actuatorBackoff.Item1);
            GateLamp (engaged, actuatorBackoff == null ? 0.0 : 1.0 - actuatorBackoff.Item3);
            GateLamp (engaged, actuatorBackoff == null ? 0.0 : 1.0 - actuatorBackoff.Item2);
            EndRow ();
            RowTooltip ("Bandwidth cut: reduction in the inner-loop bandwidth while the control surfaces cycle at their speed limit.");
        }

        // One control-oscillation envelope lamp, matching the structural LevelLamp: lit amber at
        // or above the engage threshold, green below, dim when disengaged.
        void OscCell (bool engaged, double level, double threshold, int span = 1)
        {
            DataLamp (engaged ? Percent (level) : Blank, engaged && level >= threshold, amber, span);
        }

        // Attitude-error lamp: green when the axis error is within the AutoPilot.Wait() stopping
        // angle threshold, amber when outside it. Dim and blank when not shown (disengaged, or
        // roll on an axis whose roll is not held).
        void ErrorLamp (bool show, float error, float threshold)
        {
            DataLamp (show ? Deg (error) : Blank, show && Math.Abs (error) > threshold, amber);
        }

        // Heading-error lamp. Heading is a coordinate singularity at the poles: near vertical
        // pitch, swinging the heading barely moves where the craft points, so a negligible
        // pointing error shows up as a huge heading-angle error and would pin the lamp
        // permanently lit. Gate on the heading error's contribution to the pointing error,
        // error * cos(pitch), which widens the allowed heading error as the craft nears vertical
        // and drops it to zero at the pole. The displayed value is still the raw heading error.
        void HeadingErrorLamp (bool show, float error, float threshold, float pitch)
        {
            double effective = Math.Abs (error) * Math.Abs (Math.Cos (pitch * Math.PI / 180.0));
            DataLamp (show ? Deg (error) : Blank, show && effective > threshold, amber);
        }

        // Frequency lamp: green showing the detected structural frequency once the tracker has a
        // lock, amber em dash until then, and dim when disengaged. A single glyph, so it fits the
        // one-column RLL cell without word-wrapping.
        static string FreqText (double freq)
        {
            return double.IsNaN (freq) ? "—" : string.Format (CultureInfo.CurrentCulture, "{0:F1}Hz", freq);
        }

        // The axis is identified by the PCH/YAW/RLL column header, so the lamp shows only the level value.
        void LevelLamp (bool engaged, double level, bool latched, double latchThreshold)
        {
            // Amber once the level reaches the controller's latch threshold, so it is in the
            // range that triggers the latch, or the axis has already latched. Dim below.
            DataLamp (engaged ? Percent (level) : Blank, engaged && (latched || level >= latchThreshold), amber);
        }

        // Latch lamp: amber ENGAGED once the axis group has latched as flexible, and blank when
        // unlatched or disengaged, so the word only ever appears lit.
        void LatchLamp (bool latched, int span)
        {
            Lamp (latched ? "ENGAGED" : Blank, latched, amber, span);
        }

        // Gate readout lamp: dim while the gate is inactive (at zero), amber once it is engaged.
        void GateLamp (bool engaged, double level, int span = 1)
        {
            Lamp (engaged ? Percent (level) : Blank, engaged && level > 0.01, amber, span);
        }

        // Combined mode and engagement lamp for one mitigation cell: dim whenever the mitigation
        // is not acting (manually Off, or automatically idle at about 0), amber when engaged. The
        // label carries the mode (OFF) or the engagement level. Forced pins the mitigation fully
        // on, so its lamp reads 100% whatever the gate.
        void MitigationLamp (bool engaged, Services.MitigationMode mode, double level, int span = 1)
        {
            if (engaged && mode == Services.MitigationMode.Off) {
                Lamp ("OFF", false, amber, span);
                return;
            }
            if (engaged && mode == Services.MitigationMode.Forced)
                level = 1.0;
            Lamp (engaged ? Percent (level) : Blank, engaged && level > 0.01, amber, span);
        }

        // Combined mode and engagement lamp for the rate filter on one axis group: dim when Off
        // or while Automatic has no tool engaged, amber with the tool name whenever a filter is
        // running, automatic-routed or forced.
        void RateFilterLamp (bool engaged, Services.RateFilterMode mode, int tool, int span = 1)
        {
            if (engaged && mode == Services.RateFilterMode.Off) {
                Lamp ("OFF", false, amber, span);
                return;
            }
            if (tool != 0) {
                Lamp (ToolName (tool), engaged, amber, span);
                return;
            }
            Lamp (engaged ? "AUTO" : Blank, false, amber, span);
        }

        // Angular velocity limit lamp, in degrees per second: OFF when the aerodynamic limit is
        // disabled, and amber while the aerodynamic limit is below MaxAngularVelocity and the
        // target angular velocity is at it. The tuples are null when disengaged, and axis picks
        // the lamp's axis from each.
        void RateLimitLamp (bool limitOn, Tuple<double, double, double> limit,
            Tuple<double, double, double> maxRate, Tuple<double, double, double> target,
            Func<Tuple<double, double, double>, double> axis)
        {
            if (limit == null) {
                DataLamp (Blank, false, amber);
                return;
            }
            if (!limitOn) {
                Lamp ("OFF", false, amber, 1);
                return;
            }
            var value = axis (limit);
            bool holding = value < axis (maxRate) && Math.Abs (axis (target)) >= 0.95 * value;
            DataLamp (DegreesPerSecond (value), holding, amber);
        }

        // The pitch/yaw group cell for a per-axis (pitch, roll, yaw) tuple: the two transverse
        // axes latch together, so the group shows the larger of the two.
        static double GroupMax (Tuple<double, double, double> t)
        {
            return t == null ? 0.0 : Math.Max (t.Item1, t.Item3);
        }

        // Draws one square backlit annunciator lamp spanning the given number of grid columns.
        // When unlit, the lamp shows the register background with faint gray "engraved" text.
        // When lit, it shows the full color with black text.
        void Lamp (string label, bool lit, Color colour, int span = 1)
        {
            Lamp (label, lit, colour, engravedGrey, span);
        }

        // Lamp variant for cells that carry a data readout as well as a status color (attitude
        // error, STRUC, CTRL). The unlit text stays plain white, so the value remains readable
        // when the status is nominal. Callers blank the label when there is no live value
        // (auto-pilot disengaged), so white never shows a stale or placeholder reading.
        void DataLamp (string label, bool lit, Color colour, int span = 1)
        {
            Lamp (label, lit, colour, Color.white, span);
        }

        void Lamp (string label, bool lit, Color colour, Color unlitText, int span)
        {
            Text (label, lampStyle, SpanWidth (span), lit ? colour : registerBackground, lit ? Color.black : unlitText);
        }

        // Draws a section header with an expand and collapse arrow, and returns whether the
        // section is expanded. Clicking the header row toggles the section.
        bool Section (string title)
        {
            bool expanded = expandedSections.Contains (title);
            BeginRow (0, 4, 1, arrowSpacing);
            if (building) {
                row.gameObject.AddComponent<Image> ().color = Color.clear;
                row.gameObject.AddComponent<SectionToggle> ().Title = title;
            }
            var icons = Icons.Instance;
            Icon (expanded ? icons.ButtonCollapse : icons.ButtonExpand);
            Text (title, headerStyle, 0, null, labelColor);
            EndRow ();
            return expanded;
        }

        // Draws one digital-register value cell spanning the given number of grid columns.
        void Register (string value, int span = 1)
        {
            Text (value, registerStyle, SpanWidth (span), registerBackground, Color.white);
        }

        // As Register, but the content is centered and not right-aligned.
        void RegisterCentered (string value, int span = 1)
        {
            Text (value, registerCenterStyle, SpanWidth (span), registerBackground, Color.white);
        }

        // The label of a row, in the first column
        void RowLabel (string text)
        {
            Text (text, rowLabelStyle, column, null, labelColor);
        }

        // Draws one centered column-header cell on the grid, matching the value/lamp cells drawn
        // below it.
        void ColumnHead (string text, int span = 1)
        {
            Text (text, columnHeadStyle, SpanWidth (span), null, labelColor);
        }

        // An empty header over the row labels, in the small header font so that it keeps the
        // header row short
        void ColumnSpacer ()
        {
            Text (Blank, columnHeadStyle, column, null, labelColor);
        }

        // A sub-header labelling the PCH/YAW group (two grid columns) and RLL (one) over a
        // leading row-label column.
        void TwoColumnHeader (string left, string right)
        {
            BeginRow (headerMargin);
            ColumnSpacer ();
            ColumnHead (left, 2);
            ColumnHead (right);
            EndRow ();
        }

        // A sub-header labelling three axis columns over a leading row-label column.
        void AxisColumnHeader (string a, string b, string c)
        {
            BeginRow (headerMargin);
            ColumnSpacer ();
            ColumnHead (a);
            ColumnHead (b);
            ColumnHead (c);
            EndRow ();
        }

        // The width of a cell spanning the given number of grid columns
        float SpanWidth (int span)
        {
            return column * span + cellSpacing * (span - 1);
        }

        void BeginRow ()
        {
            BeginRow (cellMargin);
        }

        void BeginRow (float margin)
        {
            BeginRow ((int)cellSpacing, (int)margin, (int)margin, cellSpacing);
        }

        void BeginRow (int horizontal, int top, int bottom, float spacing)
        {
            if (!building)
                return;
            var obj = new GameObject ("row", typeof (RectTransform));
            obj.transform.SetParent (panel, false);
            var layout = obj.AddComponent<HorizontalLayoutGroup> ();
            layout.padding = new RectOffset (horizontal, horizontal, top, bottom);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            // The cells of a row are as tall as each other
            layout.childForceExpandHeight = true;
            row = obj.transform;
        }

        void EndRow ()
        {
            if (building)
                lastRow = row;
            row = null;
        }

        // Shows a description while the mouse is over the row just drawn
        void RowTooltip (string text)
        {
            if (!building)
                return;
            lastRow.gameObject.AddComponent<Image> ().color = Color.clear;
            var hover = lastRow.gameObject.AddComponent<RowHover> ();
            hover.Window = this;
            hover.Text = text;
        }

        // The next cell: built in the current row on a building run, and updated on the
        // others. A width of zero makes the cell take the rest of the row
        void Text (string text, CellStyle style, float width, Color? background, Color color)
        {
            // A blank cell holds a non-breaking space, so it keeps the height of a line
            if (string.IsNullOrEmpty (text))
                text = NonBreakingSpace;
            var cell = NextCell ();
            if (cell == null) {
                cell = new Cell ();
                var obj = CellObject (width);
                var layout = obj.AddComponent<HorizontalLayoutGroup> ();
                layout.padding = style.Padding;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
                if (background.HasValue) {
                    cell.Background = obj.AddComponent<Image> ();
                    cell.Background.raycastTarget = false;
                }
                var label = new GameObject ("text", typeof (RectTransform)).AddComponent<Text> ();
                label.transform.SetParent (obj.transform, false);
                label.font = style.Font;
                label.fontSize = style.FontSize;
                label.fontStyle = style.FontStyle;
                label.alignment = style.Alignment;
                label.horizontalOverflow = style.Wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.supportRichText = false;
                label.raycastTarget = false;
                cell.Label = label;
                cells.Add (cell);
            }
            if (cell.Label.text != text)
                cell.Label.text = text;
            if (cell.Label.color != color)
                cell.Label.color = color;
            if (background.HasValue && cell.Background.color != background.Value)
                cell.Background.color = background.Value;
        }

        // An icon, scaled down to fit the width of a section's arrow
        void Icon (Texture texture)
        {
            var cell = NextCell ();
            if (cell == null) {
                cell = new Cell ();
                var obj = CellObject (arrowWidth);
                cell.Icon = new GameObject ("icon", typeof (RectTransform)).AddComponent<RawImage> ();
                cell.Icon.transform.SetParent (obj.transform, false);
                cell.Icon.raycastTarget = false;
                cell.Icon.gameObject.AddComponent<LayoutElement> ().ignoreLayout = true;
                var scale = Mathf.Min (1, arrowWidth / texture.width);
                cell.Icon.rectTransform.sizeDelta = new Vector2 (texture.width, texture.height) * scale;
                cells.Add (cell);
            }
            if (cell.Icon.texture != texture)
                cell.Icon.texture = texture;
        }

        // The cell to update, or null on a building run
        Cell NextCell ()
        {
            if (building)
                return null;
            return cells [nextCell++];
        }

        GameObject CellObject (float width)
        {
            var obj = new GameObject ("cell", typeof (RectTransform));
            obj.transform.SetParent (row, false);
            var element = obj.AddComponent<LayoutElement> ();
            if (width > 0) {
                element.minWidth = width;
                element.preferredWidth = width;
            } else {
                element.flexibleWidth = 1;
            }
            return obj;
        }

        // A box over the panel, below or above the row it describes, shown while the mouse is
        // over the row
        void BuildTooltip ()
        {
            var obj = new GameObject ("tooltip", typeof (RectTransform));
            obj.transform.SetParent (Content, false);
            obj.AddComponent<LayoutElement> ().ignoreLayout = true;
            tooltip = obj.GetComponent<RectTransform> ();
            tooltip.anchorMin = new Vector2 (0.5f, 1);
            tooltip.anchorMax = new Vector2 (0.5f, 1);
            tooltip.pivot = new Vector2 (0.5f, 1);
            tooltip.sizeDelta = new Vector2 (Width - 16f, 0);
            var border = obj.AddComponent<Image> ();
            border.color = tooltipBorder;
            border.raycastTarget = false;
            var layout = obj.AddComponent<VerticalLayoutGroup> ();
            layout.padding = new RectOffset (6, 6, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            obj.AddComponent<ContentSizeFitter> ().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var fill = new GameObject ("fill", typeof (RectTransform)).AddComponent<Image> ();
            fill.transform.SetParent (obj.transform, false);
            fill.gameObject.AddComponent<LayoutElement> ().ignoreLayout = true;
            fill.color = tooltipBackground;
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.one;
            fill.rectTransform.offsetMax = -Vector2.one;

            // The stock font, as the tooltip is prose rather than a readout
            tooltipText = new GameObject ("text", typeof (RectTransform)).AddComponent<Text> ();
            tooltipText.transform.SetParent (obj.transform, false);
            tooltipText.font = Skin.Font;
            tooltipText.fontSize = BodyFontSize;
            tooltipText.color = Color.white;
            tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltipText.verticalOverflow = VerticalWrapMode.Overflow;
            tooltipText.raycastTarget = false;
            obj.SetActive (false);
        }

        void ShowTooltip (Transform rowTransform, string text)
        {
            tooltipRow = rowTransform;
            tooltipText.text = text;
            tooltip.gameObject.SetActive (true);
            tooltip.SetAsLastSibling ();
            LayoutRebuilder.ForceRebuildLayoutImmediate (tooltip);
            // Just below the row, or just above it when it would pass the bottom of the window
            var content = (RectTransform)Content;
            var corners = new Vector3 [4];
            ((RectTransform)rowTransform).GetWorldCorners (corners);
            var top = content.InverseTransformPoint (corners [1]).y - content.rect.yMax;
            var bottom = content.InverseTransformPoint (corners [0]).y - content.rect.yMax;
            var height = tooltip.rect.height;
            var y = bottom - 2f;
            if (y - height < content.rect.yMin - content.rect.yMax)
                y = top + 2f + height;
            tooltip.anchoredPosition = new Vector2 (0, y);
        }

        void HideTooltip (Transform rowTransform)
        {
            if (tooltipRow != rowTransform)
                return;
            tooltipRow = null;
            tooltip.gameObject.SetActive (false);
        }

        /// <summary>
        /// Shows a row's description while the mouse is over it.
        /// </summary>
        sealed class RowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            internal AutoPilotInfoWindow Window { get; set; }

            internal string Text { get; set; }

            public void OnPointerEnter (PointerEventData eventData)
            {
                Window.ShowTooltip (transform, Text);
            }

            public void OnPointerExit (PointerEventData eventData)
            {
                Window.HideTooltip (transform);
            }
        }

        /// <summary>
        /// Expands or collapses a section on a click of its header.
        /// </summary>
        sealed class SectionToggle : MonoBehaviour, IPointerClickHandler
        {
            internal string Title { get; set; }

            public void OnPointerClick (PointerEventData eventData)
            {
                if (eventData.button != PointerEventData.InputButton.Left)
                    return;
                if (!expandedSections.Remove (Title))
                    expandedSections.Add (Title);
            }
        }

        // Rounds to the displayed number of decimals and normalizes negative zero to positive
        // zero, so a value dithering either side of zero settles on a single displayed form (e.g.
        // "+0.000") and keeps its sign between frames.
        static double Stable (double value, int decimals)
        {
            double rounded = Math.Round (value, decimals);
            return rounded == 0.0 ? 0.0 : rounded;
        }

        // Always carries an explicit leading sign (positive and zero show "+", negative "-") so the
        // sign never appears or disappears between frames.
        static string Rate (double value)
        {
            return string.Format (CultureInfo.CurrentCulture, "{0:+0.000;-0.000;+0.000}", Stable (value, 3));
        }

        static string Gain (double value)
        {
            return string.Format (CultureInfo.CurrentCulture, "{0:0.0}", Stable (value, 1));
        }

        // A fraction from 0 to 1 (oscillation level, control-output envelope, hold-mitigation
        // weight) shown as a whole-number percentage. The number is left-padded to three
        // figure-spaces (U+2007, digit-width) so the trailing "%" stays in a fixed position as the
        // value gains or loses a digit (e.g. 10% to 9%) even when the cell is center-aligned.
        static string Percent (double value)
        {
            return ((int) Math.Round (value * 100.0)).ToString (CultureInfo.CurrentCulture).PadLeft (3, ' ') + "%";
        }

        // An angular velocity in rad/s shown in degrees per second, with the fractional degree
        // dropped past 100 to fit a one-column cell
        static string DegreesPerSecond (double value)
        {
            if (double.IsInfinity (value))
                return "—";
            var degrees = value * 180.0 / Math.PI;
            return string.Format (CultureInfo.CurrentCulture, degrees >= 100.0 ? "{0:F0}" : "{0:F1}", degrees);
        }

        static string Seconds (double value)
        {
            return string.Format (CultureInfo.CurrentCulture, "{0:F2}s", value);
        }

        static string ToolName (int tool)
        {
            switch (tool) {
            case 1:
                return "NOTCH";
            case 2:
                return "LOWPASS";
            default:
                return Blank;
            }
        }

        // Empty cells are drawn blank, with no placeholder glyph in every disengaged or unset
        // readout.
        const string Blank = "";

        // U+00A0, the content of a blank cell
        const string NonBreakingSpace = " ";

        // An angle readout that is blank for an unset (NaN) roll target, otherwise the degrees.
        // Roll, unlike pitch and heading, can reach 180 degrees, and "-100.0" with its degree sign
        // is 7 glyphs, one too many for the one-column RLL cell, which wraps it. Drop the
        // fractional degree once past 100 degrees so that the readout stays inside the cell. The
        // cutoff is on the magnitude, so both signs are shown the same way and the common case
        // keeps its 0.1 degree resolution.
        static string DegOrBlank (float value)
        {
            if (float.IsNaN (value))
                return Blank;
            return Math.Abs (Stable (value, 1)) >= 100.0
                ? string.Format (CultureInfo.CurrentCulture, "{0:F0}°", Stable (value, 0))
                : Deg (value);
        }

        static string Deg (float value)
        {
            return string.Format (CultureInfo.CurrentCulture, "{0:F1}°", Stable (value, 1));
        }

        public override void OnDestroy ()
        {
            base.OnDestroy ();
            if (monoFont != null)
                Destroy (monoFont);
        }
    }
}
