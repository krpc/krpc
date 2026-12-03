using System;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KRPC.UI;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The server statistics window, drawn from its model in core.
    /// </summary>
    sealed class InfoWindow : ConsoleWindow
    {
        readonly InfoModel model;

        public InfoWindow (InfoModel model, bool show, Tuple<float, float, float, float> rect)
            : base (InfoModel.TitleText, new float2 (DefaultWidth, 680), show, rect, FitHeight.Open)
        {
            this.model = model;
        }

        protected override void DrawWindow (IViewport viewport)
        {
            model.Update ();
            var sections = model.Sections;
            for (var i = 0; i < sections.Count; i++) {
                var section = sections [i];
                ConsoleWidgets.RegionHeader (section.Heading);
                var rows = section.Rows;
                for (var j = 0; j < rows.Count; j++) {
                    var row = rows [j];
                    if (row.Indented)
                        ImGui.Indent ();
                    ConsoleWidgets.Readout (row.Label, row.Value);
                    if (row.Indented)
                        ImGui.Unindent ();
                }
            }
            ConsoleWidgets.Rule ();
            if (ConsoleWidgets.Button (InfoModel.ClearText))
                model.Clear ();
        }
    }
}
