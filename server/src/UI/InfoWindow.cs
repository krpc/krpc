using UnityEngine;

namespace KRPC.UI
{
    sealed class InfoWindow : Window
    {
        const float nameWidth = 140f;
        const float indentWidth = 12f;

        readonly Bindings bindings = new Bindings ();

        /// <summary>
        /// The model, which refreshes the values.
        /// </summary>
        public InfoModel Model { private get; set; }

        protected override void Build ()
        {
            Title = InfoModel.TitleText;

            var labelStyle = Skin.LabelStyle ();

            var nameStyle = new GUIStyle (labelStyle);
            nameStyle.fixedWidth = nameWidth;
            nameStyle.stretchWidth = false;

            var indentedNameStyle = new GUIStyle (nameStyle);
            indentedNameStyle.padding.left += (int)indentWidth;

            var valueStyle = new GUIStyle (labelStyle);
            valueStyle.stretchWidth = true;

            var separatorStyle = GUILayoutExtensions.SectionSeparatorStyle ();

            var sections = Model.Sections;
            for (var i = 0; i < sections.Count; i++) {
                var section = sections [i];
                Controls.Label (Content, section.Heading, labelStyle);
                var rows = section.Rows;
                for (var j = 0; j < rows.Count; j++) {
                    var row = rows [j];
                    var line = Controls.Row (Content, "row").transform;
                    Controls.Label (line, row.Label, row.Indented ? indentedNameStyle : nameStyle);
                    bindings.Text (Controls.Label (line, row.Value, valueStyle), () => row.Value);
                }
                Controls.Separator (Content, separatorStyle);
            }

            var buttons = Controls.Row (Content, "buttons").transform;
            Controls.Button (buttons, InfoModel.ClearText, Skin.ButtonStyle (), Model.Clear);
        }

        protected override void Refresh ()
        {
            Model.Update ();
            bindings.Update ();
        }
    }
}
