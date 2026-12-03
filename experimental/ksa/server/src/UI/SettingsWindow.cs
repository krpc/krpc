using System;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KRPC.UI;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The server settings window, drawn from its model in core.
    /// </summary>
    sealed class SettingsWindow : ConsoleWindow
    {
        readonly ServerWindow model;

        public SettingsWindow (ServerWindow model, bool show, Tuple<float, float, float, float> rect)
            : base (ServerWindow.SettingsTitleText, new float2 (DefaultWidth, 420), show, rect, FitHeight.Always)
        {
            this.model = model;
        }

        protected override void DrawWindow (IViewport viewport)
        {
            // The server window offers to read the file again, or to use the defaults
            var readError = model.File.ReadError;
            if (readError != null) {
                DrawError (readError);
                return;
            }
            var rows = model.Settings.Rows;
            var widths = new FormWidths ();
            for (var i = 0; i < rows.Count; i++) {
                var row = rows [i];
                if (row.Kind == SettingsForm.Kind.Choice)
                    widths.FitCombo (row.Label, row.Options);
                else if (row.Kind == SettingsForm.Kind.Number)
                    widths.FitNumber (row.Label, row.Unit);
            }
            for (var i = 0; i < rows.Count; i++) {
                var row = rows [i];
                ImGui.BeginDisabled (!row.Enabled);
                switch (row.Kind) {
                case SettingsForm.Kind.Toggle:
                    DrawToggleRow (row);
                    break;
                case SettingsForm.Kind.Choice:
                    var selected = row.Selected;
                    if (DrawComboRow (row.Label, row.Id, row.Options, ref selected, widths))
                        row.Selected = selected;
                    break;
                default:
                    var text = row.Text;
                    if (DrawTextRow (row.Label, row.Id, ref text, row.ErrorText != null, row.MaxLength, widths, true, row.Unit))
                        row.Text = text;
                    if (row.ErrorText != null)
                        DrawError (row.ErrorText);
                    break;
                }
                ImGui.EndDisabled ();
            }
        }

        // A click anywhere on the row toggles the checkbox
        static void DrawToggleRow (SettingsForm.Row row)
        {
            ConsoleWidgets.BeginRow (row.Label);
            var rowHovered = ConsoleWidgets.RowHovered;
            var value = row.Value;
            var changed = ConsoleWidgets.Checkbox (row.Id, ref value, false);
            // The checkbox itself toggles on the release of a click
            if (!changed && row.Enabled && rowHovered && !ImGui.IsItemHovered () && ImGui.IsMouseClicked (ImGuiMouseButton.Left)) {
                value = !value;
                changed = true;
            }
            ConsoleWidgets.EndRow ();
            if (changed)
                row.Value = value;
        }
    }
}
