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

        public ProblemsWindow (ProblemsModel model)
            : base (ProblemsModel.TitleText, "KRPC-PRB", new float2 (500, 400), model.ShowAtStart, Tuple.Create (0f, 0f, 0f, 0f))
        {
            this.model = model;
        }

        protected override void DrawWindow (IViewport viewport)
        {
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
            ConsoleWidgets.Rule ();
            ImGui.TextWrapped (model.LogText);
            if (model.CanHide) {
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
