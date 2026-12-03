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

        /// <summary>
        /// The model, which refreshes the values.
        /// </summary>
        public InfoModel Model { private get; set; }

        protected override void Init ()
        {
            Title = InfoModel.TitleText;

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

            Model.Update ();
            GUILayout.BeginVertical ();
            var sections = Model.Sections;
            for (var i = 0; i < sections.Count; i++) {
                var section = sections [i];
                GUILayout.Label (section.Heading, labelStyle);
                var rows = section.Rows;
                for (var j = 0; j < rows.Count; j++) {
                    var row = rows [j];
                    GUILayout.BeginHorizontal ();
                    GUILayout.Label (row.Label, row.Indented ? indentedNameLabelStyle : nameLabelStyle);
                    GUILayout.Label (row.Value, valueLabelStyle);
                    GUILayout.EndHorizontal ();
                }
                GUILayoutExtensions.Separator (separatorStyle);
            }

            if (GUILayout.Button (InfoModel.ClearText, buttonStyle))
                Model.Clear ();

            GUILayout.EndVertical ();
            GUI.DragWindow ();
        }
    }
}
