using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using HarmonyLib;
using KSA;
using Accessor = KRPC.Utils.Accessor;
using Logger = KRPC.Utils.Logger;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// A window in the game's console style, opened at its saved position and size, or at
    /// its own default size. Its view menu opens on a right click, as on the game's HUD.
    /// </summary>
    abstract class ConsoleWindow : ImGuiWindow, IStaticWindow
    {
        static MethodInfo computeSafeWindowSizeMethod;
        static MethodInfo computeCenteredWindowPositionMethod;
        static MethodInfo drawConsoleToolbarMethod;
        static Func<ImGuiWindow, float2> computeSafeWindowSize;
        static Func<float2, float2> computeCenteredWindowPosition;
        static Action<ImGuiWindow> drawConsoleToolbar;
        static readonly Action<float> setRowControlWidth = Accessor.StaticSetter<float> (typeof (ConsoleWidgets), "_rowControlWidth");
        static Func<float2> windowPos;
        static Func<float2> windowSize;
        readonly Tuple<float, float, float, float> savedRect;
        readonly FitHeight fitHeight;
        // The height of the content when it was last drawn, whether the height of the window
        // has been fitted to it, and whether it was fitted in this frame
        float contentHeight;
        bool fitted;
        bool fittedThisFrame;
        // Whether the player has moved or resized the window, in this game or an earlier one
        bool placed;
        // The frame the window was last drawn in, whether it opens in this frame, where it was
        // last placed at its default position, and where to place it as it opens again
        int drawnFrame = -2;
        bool opening;
        float2? placedAt;
        float2? placeAt;

        /// <summary>
        /// How the height of a window follows its content.
        /// </summary>
        protected enum FitHeight
        {
            /// <summary>The player sets the height.</summary>
            None,
            /// <summary>The window opens at the height of its content, then the player sets it.</summary>
            Open,
            /// <summary>The window is always the height of its content.</summary>
            Always
        }

        // The buffer of a text field, and the text it was last set to. ImGui edits the buffer
        // in place, so one lasts as long as its field
        sealed class TextField
        {
            public ImInputString Buffer;
            public string Text;
        }

        // The text fields, by ImGui id
        static readonly Dictionary<uint, TextField> textFields = new Dictionary<uint, TextField> ();

        /// <summary>
        /// The default width of a window, before it is scaled to the interface.
        /// </summary>
        protected const float DefaultWidth = 400;

        /// <summary>
        /// The color of an error, shared with KSP.
        /// </summary>
        protected static readonly float4 ErrorColor = new float4 (KRPC.UI.ErrorColor.Red, KRPC.UI.ErrorColor.Green, KRPC.UI.ErrorColor.Blue, 1f);

        /// <summary>
        /// Create the window. A saved rectangle is <c>(x, y, width, height)</c> in pixels, with
        /// a zero width for none. A window with a saved rectangle opens at its saved height.
        /// Without one, the window opens at its default position.
        /// </summary>
        protected ConsoleWindow (string title, float2 size, bool show, Tuple<float, float, float, float> rect,
            FitHeight fitHeight = FitHeight.None)
            : base (size, false, show)
        {
            SetWindowTitle (title);
            UseConsoleChrome = true;
            savedRect = rect;
            Rect = rect;
            placed = rect.Item3 > 0;
            this.fitHeight = fitHeight;
            fitted = fitHeight == FitHeight.Open && rect.Item3 > 0;
        }

        /// <summary>
        /// Whether the window has a footer, which <c>DrawConsoleFooter</c> draws.
        /// </summary>
        protected virtual bool HasFooter {
            get { return false; }
        }

        /// <summary>
        /// The windows this one opens to the right of, by default.
        /// </summary>
        internal IList<ConsoleWindow> Beside { get; set; }

        /// <summary>
        /// The position of the top left corner of the window of the given size when it has none
        /// saved, or null to center it. By default, to the right of the rightmost shown window
        /// it opens beside.
        /// </summary>
        protected virtual float2? DefaultPosition (float2 size)
        {
            if (Beside == null)
                return null;
            Tuple<float, float, float, float> rightmost = null;
            for (var i = 0; i < Beside.Count; i++) {
                var rect = Beside [i].Rect;
                if (Beside [i].IsShown && rect.Item3 > 0 &&
                    (rightmost == null || rect.Item1 + rect.Item3 > rightmost.Item1 + rightmost.Item3))
                    rightmost = rect;
            }
            if (rightmost == null)
                return null;
            return new float2 (rightmost.Item1 + rightmost.Item3 + ConsoleStyle.ContentPaddingPx, rightmost.Item2);
        }

        /// <summary>
        /// The position and size of the window when it was last drawn, as <c>(x, y, width, height)</c>.
        /// </summary>
        public Tuple<float, float, float, float> Rect { get; private set; }

        /// <summary>
        /// The rectangle to save, <see cref="Rect"/> once the player has moved or resized the
        /// window, and a zero width before, so that the window opens at its default position.
        /// </summary>
        public Tuple<float, float, float, float> SavedRect {
            get { return placed ? Rect : Tuple.Create (0f, 0f, 0f, 0f); }
        }

        public sealed override void DrawContent (IViewport viewport)
        {
            // The game's console style records the window it is drawing
            if (windowPos != null) {
                var pos = windowPos ();
                var size = windowSize ();
                var x = MathF.Round (pos.X);
                var y = MathF.Round (pos.Y);
                var width = MathF.Round (size.X);
                var height = MathF.Round (size.Y);
                // A new rectangle only on a change, as this runs every frame
                if (x != Rect.Item1 || y != Rect.Item2 || width != Rect.Item3 || height != Rect.Item4) {
                    // The player moves or resizes the window with the mouse held. The window
                    // changes size by itself as it opens and as its height fits its content
                    var resized = width != Rect.Item3 ||
                        (height != Rect.Item4 && fitHeight != FitHeight.Always && !fittedThisFrame);
                    if (!opening && ImGui.IsMouseDown (ImGuiMouseButton.Left) &&
                        (x != Rect.Item1 || y != Rect.Item2 || resized))
                        placed = true;
                    Rect = Tuple.Create (x, y, width, height);
                }
            }
            fittedThisFrame = false;
            DrawWindow (viewport);
            // The body is a child window, so the cursor is below the content
            contentHeight = ImGui.GetCursorPosY () - ImGui.GetStyle ().ItemSpacing.Y;
            if (ImGui.BeginPopupContextWindow ("##view")) {
                DrawViewMenu ();
                ImGui.EndPopup ();
            }
        }

        protected abstract void DrawWindow (IViewport viewport);

        /// <summary>
        /// Open our windows at their saved position and size, or default size, and without the
        /// toolbar that holds the view menu, or a footer unless they have buttons for it. Fit
        /// their height to their content.
        /// </summary>
        /// <remarks>
        /// The game opens a console window centered, and at no less than
        /// <c>ImGuiHelper.LargeResizableScaled</c>. We replace the calls in
        /// <c>ImGuiWindow.OnDrawUiConsole</c> that compute these and draw the toolbar, body and
        /// footer, and call the originals for the game's windows. We also place the window and
        /// set its size constraints just before it begins.
        /// </remarks>
        public static void Patch (Harmony harmony)
        {
            computeSafeWindowSizeMethod = Addon.Required (typeof (ImGuiWindow), "ComputeSafeWindowSize");
            computeCenteredWindowPositionMethod = Addon.Required (typeof (ImGuiWindow), "ComputeCenteredWindowPosition");
            drawConsoleToolbarMethod = Addon.Required (typeof (ImGuiWindow), "DrawConsoleToolbar");
            var draw = Addon.Required (typeof (ImGuiWindow), "OnDrawUiConsole");
            computeSafeWindowSize = AccessTools.MethodDelegate<Func<ImGuiWindow, float2>> (computeSafeWindowSizeMethod);
            computeCenteredWindowPosition = AccessTools.MethodDelegate<Func<float2, float2>> (computeCenteredWindowPositionMethod);
            drawConsoleToolbar = AccessTools.MethodDelegate<Action<ImGuiWindow>> (drawConsoleToolbarMethod);
            windowPos = Accessor.StaticGetter<float2> (typeof (ConsoleStyle), "_windowPos");
            windowSize = Accessor.StaticGetter<float2> (typeof (ConsoleStyle), "_windowSize");
            if (windowPos == null || windowSize == null) {
                Logger.WriteLine ("ConsoleStyle window fields not found, kRPC window positions are not saved", Logger.Severity.Error);
                windowPos = null;
            }
            harmony.Patch (draw, transpiler: new HarmonyMethod (typeof (ConsoleWindow), nameof (Transpiler)));
        }

        static IEnumerable<CodeInstruction> Transpiler (IEnumerable<CodeInstruction> instructions)
        {
            var result = new List<CodeInstruction> ();
            var computed = false;
            var centered = false;
            var toolbar = false;
            var begin = false;
            var body = false;
            var footer = 0;
            var beginBody = AccessTools.Method (typeof (ConsoleStyle), nameof (ConsoleStyle.BeginBody), Type.EmptyTypes);
            var beginFooter = AccessTools.Method (typeof (ConsoleStyle), nameof (ConsoleStyle.BeginFooter));
            var endFooter = AccessTools.Method (typeof (ConsoleStyle), nameof (ConsoleStyle.EndFooter));
            foreach (var instruction in instructions) {
                if (instruction.Calls (beginBody)) {
                    result.Add (new CodeInstruction (OpCodes.Ldarg_0));
                    instruction.operand = AccessTools.Method (typeof (ConsoleWindow), nameof (BeginBody));
                    body = true;
                } else if (instruction.Calls (beginFooter) || instruction.Calls (endFooter)) {
                    result.Add (new CodeInstruction (OpCodes.Ldarg_0));
                    instruction.operand = AccessTools.Method (typeof (ConsoleWindow),
                        instruction.Calls (beginFooter) ? nameof (BeginFooter) : nameof (EndFooter));
                    footer++;
                } else if (instruction.operand is MethodInfo method && method.DeclaringType == typeof (ConsoleStyle) &&
                    method.Name == nameof (ConsoleStyle.BeginWindow)) {
                    // The arguments of BeginWindow are on the stack, and the call leaves them
                    result.Add (new CodeInstruction (OpCodes.Ldarg_0));
                    result.Add (new CodeInstruction (OpCodes.Call, AccessTools.Method (typeof (ConsoleWindow), nameof (BeforeBeginWindow))));
                    begin = true;
                } else if (instruction.Calls (drawConsoleToolbarMethod)) {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method (typeof (ConsoleWindow), nameof (DrawConsoleToolbar));
                    toolbar = true;
                } else if (instruction.Calls (computeSafeWindowSizeMethod)) {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method (typeof (ConsoleWindow), nameof (ComputeSafeWindowSize));
                    computed = true;
                } else if (instruction.Calls (computeCenteredWindowPositionMethod)) {
                    // The size is on the stack, and the window is passed after it
                    result.Add (new CodeInstruction (OpCodes.Ldarg_0));
                    instruction.operand = AccessTools.Method (typeof (ConsoleWindow), nameof (ComputeWindowPosition));
                    centered = true;
                }
                result.Add (instruction);
            }
            if (!computed || !centered || !toolbar || !begin || !body || footer != 2)
                throw new InvalidOperationException (
                    "ImGuiWindow.OnDrawUiConsole does not compute its window size and position, draw its toolbar, " +
                    "or begin its window, body and footer");
            return result;
        }

        /// <summary>
        /// Draw an error, wrapped to the window.
        /// </summary>
        protected static void DrawError (string text)
        {
            ImGui.PushStyleColor (ImGuiCol.Text, ErrorColor);
            ImGui.TextWrapped (text);
            ImGui.PopStyleColor ();
        }

        /// <summary>
        /// The widths of the controls of a form, which all match its widest combo box or
        /// number field. Text fields take the same width, less the widest unit if they have one.
        /// The controls stop short of the form's widest label.
        /// </summary>
        internal struct FormWidths
        {
            float label;
            float combo;
            float number;
            float unit;

            /// <summary>
            /// The width of each control, before the row limits it.
            /// </summary>
            public float Control {
                get { return Math.Max (combo, number + unit); }
            }

            /// <summary>
            /// The width of the slot for a unit after a field.
            /// </summary>
            public float Unit {
                get { return unit; }
            }

            /// <summary>
            /// The width of the widest label.
            /// </summary>
            public float Label {
                get { return label; }
            }

            /// <summary>
            /// Make room for the label of a row.
            /// </summary>
            public void FitLabel (string text)
            {
                ConsoleStyle.PushLabelFont ();
                label = Math.Max (label, ImGui.CalcTextSize (text).X);
                ConsoleStyle.PopFont ();
            }

            /// <summary>
            /// Make room for a combo box with the given options.
            /// </summary>
            public void FitCombo (string labelText, IList<string> options)
            {
                FitLabel (labelText);
                ConsoleStyle.PushValueFont ();
                var text = 0f;
                for (var i = 0; i < options.Count; i++)
                    text = Math.Max (text, ImGui.CalcTextSize (options [i]).X);
                ConsoleStyle.PopFont ();
                // The text, its padding either side of the caret, and the caret
                combo = Math.Max (combo, text + 3 * ConsoleWidgets.ComboTextPaddingPx + ConsoleStyle.FrameHeightPx * 0.35f);
            }

            /// <summary>
            /// Make room for a number field, with an optional unit.
            /// </summary>
            public void FitNumber (string labelText, string unitText = null)
            {
                FitLabel (labelText);
                // Wide enough for a time in microseconds
                ConsoleStyle.PushValueFont ();
                number = Math.Max (number, ImGui.CalcTextSize ("00000000").X + 2 * ConsoleStyle.ScaledFramePaddingPx.X);
                ConsoleStyle.PopFont ();
                if (unitText != null)
                    unit = Math.Max (unit, ImGui.CalcTextSize (unitText).X + ImGui.GetStyle ().ItemSpacing.X);
            }
        }

        // Begin a row of a form, with its control at the right of the row. Returns the width
        // of the control, kept clear of the form's labels
        static float BeginFormRow (string label, FormWidths widths)
        {
            ConsoleWidgets.BeginRow (label);
            // Without the game's control width, a combo box keeps the game's width
            if (setRowControlWidth == null)
                return ConsoleWidgets.RowControlWidth;
            var cursor = ImGui.GetCursorScreenPos ();
            var right = cursor.X + ConsoleWidgets.RowControlWidth;
            var max = right - ConsoleWidgets.RowMin.X - ConsoleWidgets.RowLabelInsetPx - widths.Label - ConsoleWidgets.MinControlGapPx;
            var width = Math.Clamp (widths.Control, ConsoleWidgets.ControlColumnMinWidthPx,
                Math.Max (ConsoleWidgets.ControlColumnMinWidthPx, max));
            ImGui.SetCursorScreenPos (new float2 (right - width, cursor.Y));
            setRowControlWidth (width);
            return width;
        }

        /// <summary>
        /// Draw a labeled combo box. Returns whether the selection changed.
        /// </summary>
        internal static bool DrawComboRow (string label, string id, IList<string> options, ref int selected, FormWidths widths)
        {
            var changed = false;
            BeginFormRow (label, widths);
            if (ConsoleWidgets.BeginComboControl (id, options [selected], false)) {
                for (var i = 0; i < options.Count; i++) {
                    if (ImGui.Selectable (options [i], i == selected)) {
                        changed = i != selected;
                        selected = i;
                    }
                }
                ConsoleWidgets.EndComboControl ();
            }
            ConsoleWidgets.EndRow ();
            return changed;
        }

        /// <summary>
        /// Draw a labeled text field that takes every edit, and marks a value that cannot be
        /// saved. A field with a unit leaves the form's unit slot after it.
        /// <c>ConsoleWidgets.TextLine</c> takes an edit only when Enter is pressed. Returns
        /// whether the text changed.
        /// </summary>
        internal static bool DrawTextRow (string label, string id, ref string text, bool invalid, int maxLength,
            FormWidths widths, bool number = false, string unit = null)
        {
            var width = BeginFormRow (label, widths);
            if (invalid)
                ImGui.PushStyleColor (ImGuiCol.Text, ErrorColor);
            ConsoleStyle.PushValueFont ();
            ImGui.SetNextItemWidth (unit == null ? width : Math.Max (0, width - widths.Unit));
            // ImGui holds the text being edited, so the field itself refuses a character past
            // the length or a letter in a number. The buffer's length is in UTF-8 bytes, and
            // grows to fit a longer stored text. A number field also takes '.', '+' and '-',
            // which make the value invalid
            text = text ?? string.Empty;
            ImGui.PushID (id);
            var capacity = Math.Max (maxLength, Encoding.UTF8.GetByteCount (text)) + 1;
            var field = GetTextField (ImGui.GetID ("##value").Value, capacity, text);
            var changed = ImGui.InputText ("##value", field.Buffer,
                number ? ImGuiInputTextFlags.CharsDecimal : ImGuiInputTextFlags.None);
            ImGui.PopID ();
            if (changed) {
                text = field.Buffer.ToString ();
                field.Text = text;
            }
            ConsoleStyle.PopFont ();
            if (invalid)
                ImGui.PopStyleColor ();
            if (unit != null) {
                ImGui.SameLine ();
                ImGui.Text (unit);
            }
            ConsoleWidgets.EndRow ();
            return changed;
        }

        // The field with the given id, holding the text. Its buffer is set only when the text
        // differs from the field's, such as after the model filters an edit
        static TextField GetTextField (uint id, int capacity, string text)
        {
            TextField field;
            if (!textFields.TryGetValue (id, out field) || field.Buffer.Capacity < capacity) {
                field = new TextField { Buffer = new ImInputString (capacity, text), Text = text };
                textFields [id] = field;
            } else if (!string.Equals (field.Text, text, StringComparison.Ordinal)) {
                field.Buffer.SetValue (text.AsSpan ());
                field.Text = text;
            }
            return field;
        }

        // Place a window that opens again at its default position, and fit its height to the
        // content drawn in the last frame
        static void BeforeBeginWindow (ImGuiWindow window)
        {
            if (window is not ConsoleWindow consoleWindow)
                return;
            if (consoleWindow.placeAt.HasValue) {
                ImGui.SetNextWindowPos (consoleWindow.placeAt.Value, ImGuiCond.Always);
                consoleWindow.placeAt = null;
            }
            if (consoleWindow.contentHeight <= 0 || consoleWindow.fitHeight == FitHeight.None || consoleWindow.fitted)
                return;
            var height = MathF.Ceiling (consoleWindow.contentHeight + ConsoleStyle.TitlebarHeight + 2 * ConsoleStyle.ContentPaddingPx +
                (consoleWindow.HasFooter ? ConsoleStyle.FooterHeight : 0));
            ImGui.SetNextWindowSizeConstraints (new float2 (0, height), new float2 (float.MaxValue, height));
            consoleWindow.fitted = consoleWindow.fitHeight == FitHeight.Open;
            consoleWindow.fittedThisFrame = true;
        }

        // Begin the body of the window, which takes the place of the footer of our windows
        // without one. The body of a window that fits its content has no scrollbar, as the
        // content outgrows it for the frame before the window fits it
        static void BeginBody (ImGuiWindow window)
        {
            if (window is not ConsoleWindow consoleWindow) {
                ConsoleStyle.BeginBody ();
                return;
            }
            var layout = ConsoleStyle.CurrentLayout;
            var padding = ConsoleStyle.ContentPaddingPx;
            var flags = consoleWindow.fitHeight == FitHeight.Always ?
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse : ImGuiWindowFlags.None;
            ConsoleStyle.BeginBody ("ConsoleBody", layout.BodyPos + new float2 (padding, padding),
                layout.BodySize + new float2 (-2 * padding, (consoleWindow.HasFooter ? 0 : ConsoleStyle.FooterHeight) - 2 * padding), flags);
        }

        // Our windows have a footer only to hold buttons
        static void BeginFooter (ImGuiWindow window)
        {
            if (window is not ConsoleWindow consoleWindow || consoleWindow.HasFooter)
                ConsoleStyle.BeginFooter ();
        }

        static void EndFooter (ImGuiWindow window)
        {
            if (window is not ConsoleWindow consoleWindow || consoleWindow.HasFooter)
                ConsoleStyle.EndFooter ();
        }

        static void DrawConsoleToolbar (ImGuiWindow window)
        {
            if (window is not ConsoleWindow)
                drawConsoleToolbar (window);
        }

        static float2 ComputeSafeWindowSize (ImGuiWindow window)
        {
            if (window is not ConsoleWindow consoleWindow)
                return computeSafeWindowSize (window);
            var rect = consoleWindow.savedRect;
            var size = rect.Item3 > 0 ? new float2 (rect.Item3, rect.Item4) : consoleWindow._initialSize * ImGuiHelper.InterfaceScale;
            var screen = ImGui.GetMainViewport ().Size;
            return new float2 (Math.Min (size.X, screen.X - 32), Math.Min (size.Y, screen.Y - 32));
        }

        static float2 ComputeWindowPosition (float2 size, ImGuiWindow window)
        {
            if (window is not ConsoleWindow consoleWindow)
                return computeCenteredWindowPosition (size);
            var frame = ImGui.GetFrameCount ();
            var opening = frame != consoleWindow.drawnFrame + 1;
            consoleWindow.opening = opening;
            consoleWindow.drawnFrame = frame;
            var viewport = ImGui.GetMainViewport ();
            var min = viewport.WorkPos;
            var saved = consoleWindow.savedRect.Item3 > 0;
            float2 position;
            if (saved)
                position = new float2 (consoleWindow.savedRect.Item1, consoleWindow.savedRect.Item2);
            else
                position = consoleWindow.DefaultPosition (size) ?? computeCenteredWindowPosition (size);
            // Kept in the game's work area, as the game keeps it each frame after
            var max = min + viewport.WorkSize - size;
            position = new float2 (
                MathF.Round (Math.Clamp (position.X, min.X, Math.Max (min.X, max.X))),
                MathF.Round (Math.Clamp (position.Y, min.Y, Math.Max (min.Y, max.Y))));
            // The game places the window only as it first opens. A window the player has not
            // moved from its default position is placed again each time it opens, beside the
            // windows open then
            if (opening && !saved) {
                var rect = consoleWindow.Rect;
                var placed = consoleWindow.placedAt;
                if (!placed.HasValue || (placed.Value.X == rect.Item1 && placed.Value.Y == rect.Item2)) {
                    consoleWindow.placeAt = position;
                    consoleWindow.placedAt = position;
                }
            }
            return position;
        }
    }
}
