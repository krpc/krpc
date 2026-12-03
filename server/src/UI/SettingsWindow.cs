using UnityEngine;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// The server settings window, drawn from its model in core.
    /// </summary>
    sealed class SettingsWindow : Window
    {
        /// <summary>
        /// The model, which lasts as long as the core, across scenes.
        /// </summary>
        public ServerWindow Model { private get; set; }

        Form form;
        GUIStyle toggleStyle;
        Section body;

        protected override void Build ()
        {
            Title = ServerWindow.SettingsTitleText;
            form = new Form ();
            // The toggle fills its row, so a click anywhere on the row toggles it
            toggleStyle = new GUIStyle (Skin.DefaultSkin.toggle);
            toggleStyle.margin = new RectOffset (0, 0, 0, 0);
            toggleStyle.stretchWidth = true;
            toggleStyle.contentOffset = new Vector2 (4, 0);
            toggleStyle.fontSize = FontSize;
            body = new Section (Content, "body");
        }

        protected override void Refresh ()
        {
            // The server window offers to read the file again, or to use the defaults
            if (Model.File.ReadError != null)
                body.Update ("error", (parent, bindings) => form.Error (parent, bindings, () => Model.File.ReadError));
            else
                body.Update ("settings", BuildSettings);
        }

        void BuildSettings (Transform parent, Bindings bindings)
        {
            var rows = Model.Settings.Rows;
            var widths = new FormWidths (form);
            for (var i = 0; i < rows.Count; i++) {
                var row = rows [i];
                if (row.Kind == SettingsForm.Kind.Choice)
                    widths.FitCombo (row.Label, row.Options);
                else if (row.Kind == SettingsForm.Kind.Number)
                    widths.FitNumber (row.Label, row.Unit);
            }
            var width = widths.Control (ContentWidth, 1);
            for (var i = 0; i < rows.Count; i++) {
                var row = rows [i];
                Selectable control;
                switch (row.Kind) {
                case SettingsForm.Kind.Toggle:
                    control = Controls.Toggle (parent, row.Label, toggleStyle, bindings, () => row.Value, x => row.Value = x);
                    break;
                case SettingsForm.Kind.Choice:
                    control = form.Combo (form.Row (parent, row.Label), width, bindings,
                        () => row.Options, () => row.Selected, x => row.Selected = x);
                    break;
                default:
                    var formRow = form.Row (parent, row.Label);
                    if (row.Unit == null)
                        control = form.TextField (formRow, width, bindings, row.MaxLength, true,
                            () => row.Text, x => row.Text = x, () => row.ErrorText == null);
                    else
                        control = form.NumberField (formRow, width, row.Unit, widths.Unit, bindings, row.MaxLength,
                            () => row.Text, x => row.Text = x, () => row.ErrorText == null);
                    break;
                }
                bindings.Enabled (control, () => row.Enabled);
                form.Error (parent, bindings, () => row.ErrorText);
            }
        }
    }
}
