using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// The problems found when loading the services, in categories that expand when clicked.
    /// </summary>
    sealed class ProblemsWindow : Window
    {
        const float windowWidth = 500f;
        const float listHeight = 300f;
        const float indentWidth = 20f;

        GUIStyle labelStyle, categoryStyle, lineStyle, buttonStyle;
        Vector2 scroll;

        static ProblemsModel model;

        /// <summary>
        /// The model of the window, which saves to the settings file. The windows of every
        /// scene share it, so the expanded categories carry over a scene change.
        /// </summary>
        internal static ProblemsModel Model {
            get {
                if (model == null) {
                    var config = ConfigurationFile.Instance;
                    model = new ProblemsModel (config.Configuration, config.Save,
                        System.IO.Path.GetFullPath (KSPUtil.ApplicationRootPath + "KSP.log"));
                }
                return model;
            }
        }

        protected override void Init ()
        {
            Title = ProblemsModel.TitleText;
            Style.fixedWidth = windowWidth;
            Position = new Rect ((Screen.width - windowWidth) / 2, Screen.height / 4, windowWidth, 0f);

            var skin = Skin.DefaultSkin;
            labelStyle = new GUIStyle (skin.label);
            labelStyle.margin = new RectOffset (0, 0, 0, 0);
            labelStyle.wordWrap = true;

            categoryStyle = new GUIStyle (skin.button);
            categoryStyle.margin = new RectOffset (0, 0, 2, 2);
            categoryStyle.alignment = TextAnchor.MiddleLeft;

            lineStyle = new GUIStyle (labelStyle);
            lineStyle.margin = new RectOffset ((int)indentWidth, 0, 0, 2);

            buttonStyle = new GUIStyle (skin.button);
            buttonStyle.margin = new RectOffset (0, 4, 4, 0);
        }

        protected override void Draw (bool needRescale)
        {
            if (needRescale) {
                int scaledFontSize = Style.fontSize;
                Style.fixedWidth = windowWidth * GameSettings.UI_SCALE;
                labelStyle.fontSize = scaledFontSize;
                categoryStyle.fontSize = scaledFontSize;
                lineStyle.fontSize = scaledFontSize;
                lineStyle.margin.left = (int)(indentWidth * GameSettings.UI_SCALE);
                buttonStyle.fontSize = scaledFontSize;
                ResetHeight ();
            }

            GUILayout.BeginVertical ();
            scroll = GUILayout.BeginScrollView (scroll, GUILayout.Height (listHeight * GameSettings.UI_SCALE));
            var categories = Model.Categories;
            for (var i = 0; i < categories.Count; i++) {
                var category = categories [i];
                if (GUILayout.Button (category.Label, categoryStyle))
                    category.Expanded = !category.Expanded;
                if (category.Expanded) {
                    var lines = category.Lines;
                    for (var j = 0; j < lines.Count; j++)
                        GUILayout.Label (lines [j], lineStyle);
                }
            }
            GUILayout.EndScrollView ();
            GUILayout.Label (Model.LogText, labelStyle);
            DrawButtons ();
            GUILayout.EndVertical ();
            GUI.DragWindow ();
        }

        void DrawButtons ()
        {
            GUILayout.BeginHorizontal ();
            if (Model.CanHide && GUILayout.Button (ProblemsModel.HideText, buttonStyle)) {
                Model.Hide ();
                Visible = false;
            }
            if (GUILayout.Button (ProblemsModel.CloseText, buttonStyle))
                Visible = false;
            GUILayout.EndHorizontal ();
        }
    }
}
