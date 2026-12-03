using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// The problems found when loading the services, in categories that expand when clicked.
    /// </summary>
    sealed class ProblemsWindow : Window
    {
        const float indentWidth = 20f;

        GUIStyle labelStyle, categoryStyle, lineStyle, buttonStyle;
        Section list;
        RectTransform listContent;
        LayoutElement listSize;
        readonly StringBuilder key = new StringBuilder ();
        readonly Bindings bindings = new Bindings ();

        // The windows of every scene share one model, so the expanded categories carry over
        // a scene change
        static ProblemsModel Model {
            get { return ServicesChecker.Problems; }
        }

        protected override float Width {
            get { return 40 * FontSize; }
        }

        // Centered across the screen and a quarter of the way down, so that a list grown to its
        // limit of half the screen leaves the window centered
        protected override Vector2? DefaultPosition (Vector2 size)
        {
            return new Vector2 ((Screen.width - size.x) / 2, Screen.height / 4f);
        }

        protected override void Build ()
        {
            Title = ProblemsModel.TitleText;

            var skin = Skin.DefaultSkin;
            labelStyle = Skin.LabelStyle ();
            labelStyle.wordWrap = true;

            categoryStyle = Skin.ButtonStyle ();
            categoryStyle.margin = new RectOffset (0, 0, 2, 2);
            categoryStyle.alignment = TextAnchor.MiddleLeft;
            categoryStyle.stretchWidth = true;

            lineStyle = new GUIStyle (labelStyle);
            lineStyle.margin = new RectOffset ((int)indentWidth, 0, 0, 2);

            buttonStyle = Skin.DialogButtonStyle ();

            var content = Controls.ScrollView (Content, skin.verticalScrollbar, skin.verticalScrollbarThumb, out listSize);
            listContent = (RectTransform)content;
            list = new Section (content, "problems");
            Controls.Separator (Content, GUILayoutExtensions.SectionSeparatorStyle ());
            Controls.Label (Content, Model.LogText, labelStyle);

            // At the right, as in the game's dialogs
            var buttons = Controls.Row (Content, "buttons").transform;
            Controls.FlexibleSpace (buttons);
            var hide = Controls.Button (buttons, ProblemsModel.HideText, buttonStyle, () => {
                Model.Hide ();
                Visible = false;
            });
            Controls.Button (buttons, ProblemsModel.CloseText, buttonStyle, () => Visible = false);
            bindings.Shown (Controls.Outer (hide.gameObject), () => Model.CanHide);
        }

        protected override void Refresh ()
        {
            bindings.Update ();
            var categories = Model.Categories;
            key.Length = 0;
            for (var i = 0; i < categories.Count; i++)
                key.Append (categories [i].Expanded ? '1' : '0');
            list.Update (key.ToString (), BuildList);
            // As tall as the problems, and scrolls once it fills half the screen
            var maxHeight = Screen.height / 2f / CanvasScale;
            var height = Mathf.Min (LayoutUtility.GetPreferredHeight (listContent), maxHeight);
            if (listSize.preferredHeight != height) {
                listSize.minHeight = height;
                listSize.preferredHeight = height;
            }
        }

        void BuildList (Transform parent, Bindings bindings)
        {
            var categories = Model.Categories;
            for (var i = 0; i < categories.Count; i++) {
                var category = categories [i];
                Controls.Button (parent, category.Label, categoryStyle, () => category.Expanded = !category.Expanded);
                if (!category.Expanded)
                    continue;
                var lines = category.Lines;
                for (var j = 0; j < lines.Count; j++)
                    Controls.Label (parent, lines [j], lineStyle);
            }
        }
    }
}
