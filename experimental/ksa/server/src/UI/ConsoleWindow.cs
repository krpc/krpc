using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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
    /// its own default size.
    /// </summary>
    abstract class ConsoleWindow : ImGuiWindow, IStaticWindow
    {
        static MethodInfo computeSafeWindowSizeMethod;
        static MethodInfo computeCenteredWindowPositionMethod;
        static Func<ImGuiWindow, float2> computeSafeWindowSize;
        static Func<float2, float2> computeCenteredWindowPosition;
        static Func<float2> windowPos;
        static Func<float2> windowSize;
        readonly Tuple<float, float, float, float> savedRect;

        /// <summary>
        /// Create the window. A saved rectangle is <c>(x, y, width, height)</c> in pixels, with
        /// a zero width for none.
        /// </summary>
        protected ConsoleWindow (string title, string signature, float2 size, bool show, Tuple<float, float, float, float> rect)
            : base (size, false, show)
        {
            SetWindowTitle (title);
            UseConsoleChrome = true;
            ConsoleSignature = signature;
            savedRect = rect;
            Rect = rect;
        }

        /// <summary>
        /// The position and size of the window when it was last drawn, as <c>(x, y, width, height)</c>.
        /// </summary>
        public Tuple<float, float, float, float> Rect { get; private set; }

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
                if (x != Rect.Item1 || y != Rect.Item2 || width != Rect.Item3 || height != Rect.Item4)
                    Rect = Tuple.Create (x, y, width, height);
            }
            DrawWindow (viewport);
        }

        protected abstract void DrawWindow (IViewport viewport);

        /// <summary>
        /// Open our windows at their saved position and size, or default size.
        /// </summary>
        /// <remarks>
        /// The game opens a console window centered, and at no less than
        /// <c>ImGuiHelper.LargeResizableScaled</c>. We replace the calls in
        /// <c>ImGuiWindow.OnDrawUiConsole</c> that compute these, and call the originals for
        /// the game's windows.
        /// </remarks>
        public static void Patch (Harmony harmony)
        {
            computeSafeWindowSizeMethod = Addon.Required (typeof (ImGuiWindow), "ComputeSafeWindowSize");
            computeCenteredWindowPositionMethod = Addon.Required (typeof (ImGuiWindow), "ComputeCenteredWindowPosition");
            var draw = Addon.Required (typeof (ImGuiWindow), "OnDrawUiConsole");
            computeSafeWindowSize = AccessTools.MethodDelegate<Func<ImGuiWindow, float2>> (computeSafeWindowSizeMethod);
            computeCenteredWindowPosition = AccessTools.MethodDelegate<Func<float2, float2>> (computeCenteredWindowPositionMethod);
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
            foreach (var instruction in instructions) {
                if (instruction.Calls (computeSafeWindowSizeMethod)) {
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
            if (!computed || !centered)
                throw new InvalidOperationException ("ImGuiWindow.OnDrawUiConsole does not compute its window size and position");
            return result;
        }

        /// <summary>
        /// Draw a labeled combo box. Returns whether the selection changed.
        /// </summary>
        internal static bool DrawComboRow (string label, string id, IList<string> options, ref int selected)
        {
            var changed = false;
            ConsoleWidgets.BeginRow (label);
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
        /// saved. <c>ConsoleWidgets.TextLine</c> takes an edit only when Enter is pressed.
        /// </summary>
        internal static bool DrawTextRow (string label, string id, ref string text, bool invalid, bool number)
        {
            ConsoleWidgets.BeginRow (label);
            if (invalid)
                ImGui.PushStyleColor (ImGuiCol.Text, ConsoleStyle.Pending);
            ConsoleStyle.PushValueFont ();
            if (number) {
                // Wide enough for a time in microseconds, at the right of the row
                var width = ImGui.CalcTextSize ("00000000").X + 2 * ConsoleStyle.ScaledFramePaddingPx.X;
                ImGui.SetCursorPosX (ImGui.GetCursorPosX () + Math.Max (0, ImGui.GetContentRegionAvail ().X - width));
                ImGui.SetNextItemWidth (width);
            } else {
                ImGui.SetNextItemWidth (-1);
            }
            // ImGui holds the text being edited, and copies it into the buffer on each edit
            var buffer = new ImInputString (256, text);
            var changed = ImGui.InputText ("##" + id, buffer);
            if (changed)
                text = buffer.ToString ();
            ConsoleStyle.PopFont ();
            if (invalid)
                ImGui.PopStyleColor ();
            ConsoleWidgets.EndRow ();
            return changed;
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
            if (window is not ConsoleWindow consoleWindow || consoleWindow.savedRect.Item3 <= 0)
                return computeCenteredWindowPosition (size);
            // Kept in the game's work area, as the game keeps it each frame after
            var rect = consoleWindow.savedRect;
            var viewport = ImGui.GetMainViewport ();
            var min = viewport.WorkPos;
            var max = min + viewport.WorkSize - size;
            return new float2 (
                Math.Clamp (rect.Item1, min.X, Math.Max (min.X, max.X)),
                Math.Clamp (rect.Item2, min.Y, Math.Max (min.Y, max.Y)));
        }
    }
}
