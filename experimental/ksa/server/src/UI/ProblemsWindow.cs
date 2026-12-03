using System;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KRPC.UI;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The problems found as kRPC loaded, in categories that expand.
    /// </summary>
    sealed class ProblemsWindow : ConsoleWindow
    {
        readonly ProblemsModel model;
        float listHeight;

        public ProblemsWindow (ProblemsModel model)
            : base (ProblemsModel.TitleText, new float2 (750, 400), model.ShowAtStart, Tuple.Create (0f, 0f, 0f, 0f),
                FitHeight.Always)
        {
            this.model = model;
        }

        // Centered across the screen and a quarter of the way down, so that a list grown to its
        // limit of half the screen leaves the window centered
        protected override float2? DefaultPosition (float2 size)
        {
            var viewport = ImGui.GetMainViewport ();
            return viewport.WorkPos + new float2 ((viewport.WorkSize.X - size.X) * 0.5f, viewport.WorkSize.Y * 0.25f);
        }

        protected override void DrawWindow (IViewport viewport)
        {
            // The list fits its problems, and scrolls once taller than half the game's window.
            // Its height follows the problems drawn in the last frame
            var maxHeight = ImGui.GetMainViewport ().WorkSize.Y * 0.5f;
            var scrolls = listHeight <= 0 || listHeight > maxHeight;
            ImGui.BeginChild ("problems", new float2 (0, scrolls ? maxHeight : listHeight), ImGuiChildFlags.None,
                scrolls ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
            var categories = model.Categories;
            for (var i = 0; i < categories.Count; i++) {
                var category = categories [i];
                ImGui.SetNextItemOpen (category.Expanded);
                category.Expanded = ImGui.CollapsingHeader (category.Heading);
                if (!category.Expanded)
                    continue;
                ImGui.Indent ();
                var lines = category.Lines;
                for (var j = 0; j < lines.Count; j++)
                    ImGui.TextWrapped (lines [j]);
                ImGui.Unindent ();
            }
            listHeight = ImGui.GetCursorPosY () - ImGui.GetStyle ().ItemSpacing.Y;
            ImGui.EndChild ();
            ConsoleWidgets.Rule ();
            ImGui.TextWrapped (model.LogText);
        }

        protected override bool HasFooter {
            get { return true; }
        }

        // The buttons, at the right of the footer as in the game's dialogs
        protected override void DrawConsoleFooter ()
        {
            var canHide = model.CanHide;
            var width = ConsoleWidgets.ButtonWidth (ProblemsModel.CloseText);
            if (canHide)
                width += ConsoleWidgets.ButtonWidth (ProblemsModel.HideText) + ImGui.GetStyle ().ItemSpacing.X;
            ConsoleStyle.FooterRightAlign (width);
            if (canHide) {
                if (ConsoleWidgets.Button (ProblemsModel.HideText)) {
                    model.Hide ();
                    SetShown (false);
                }
                ImGui.SameLine ();
            }
            if (ConsoleWidgets.Button (ProblemsModel.CloseText))
                SetShown (false);
        }
    }
}
