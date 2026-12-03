using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// The styles and rows of a window's forms: a label at the left of each row, and its
    /// control at the right, as wide as every other control of the form.
    /// </summary>
    sealed class Form
    {
        internal static readonly Color ErrorColor = new Color (UI.ErrorColor.Red, UI.ErrorColor.Green, UI.ErrorColor.Blue);

        public Form ()
        {
            var skin = Skin.DefaultSkin;

            LabelStyle = Skin.LabelStyle ();
            // As wide as its text, leaving the rest of a row to what follows
            LabelStyle.stretchWidth = false;

            FieldStyle = new GUIStyle (skin.textField);
            FieldStyle.margin = new RectOffset (0, 0, 0, 0);
            FieldStyle.fontSize = Controls.FontSize;

            UnitFieldStyle = new GUIStyle (FieldStyle);
            UnitFieldStyle.alignment = TextAnchor.MiddleRight;

            ButtonStyle = Skin.ButtonStyle ();

            ErrorStyle = new GUIStyle (LabelStyle);
            ErrorStyle.wordWrap = true;
            ErrorStyle.normal.textColor = ErrorColor;

            ComboListStyle = GUILayoutExtensions.ComboOptionsStyle ();
            ComboOptionStyle = GUILayoutExtensions.ComboOptionStyle ();
            ComboOptionStyle.fontSize = Controls.FontSize;
        }

        public GUIStyle LabelStyle { get; private set; }

        public GUIStyle FieldStyle { get; private set; }

        public GUIStyle UnitFieldStyle { get; private set; }

        public GUIStyle ButtonStyle { get; private set; }

        public GUIStyle ErrorStyle { get; private set; }

        public GUIStyle ComboListStyle { get; private set; }

        public GUIStyle ComboOptionStyle { get; private set; }

        /// <summary>
        /// A row, with its label. Returns the row, for the control that follows at its right.
        /// </summary>
        public Transform Row (Transform parent, string label)
        {
            var row = Controls.Row (parent, "row").transform;
            Controls.Label (row, label, LabelStyle);
            Controls.FlexibleSpace (row);
            return row;
        }

        /// <summary>
        /// A control's slot of the given width, at the right of a row.
        /// </summary>
        public static Transform Slot (Transform row, float width)
        {
            var slot = Controls.Row (row, "slot");
            var element = slot.AddComponent<LayoutElement> ();
            element.minWidth = width;
            element.preferredWidth = width;
            // A flexible control would make the slot flexible
            element.flexibleWidth = 0;
            slot.GetComponent<HorizontalLayoutGroup> ().childForceExpandWidth = true;
            return slot.transform;
        }

        /// <summary>
        /// A combo box of the given width, bound to its selected option.
        /// </summary>
        public Selectable Combo (Transform row, float width, Bindings bindings,
            Func<IList<string>> options, Func<int> selected, Action<int> select)
        {
            var button = Controls.Combo (Slot (row, width), ButtonStyle, ComboListStyle, ComboOptionStyle, options, select);
            bindings.Text (button.GetComponentInChildren<Text> (), () => options () [selected ()]);
            return button;
        }

        /// <summary>
        /// A text field of the given width, bound to its value and whether it is valid. A
        /// number field takes only digits.
        /// </summary>
        public InputField TextField (Transform row, float width, Bindings bindings, int maxLength, bool number,
            Func<string> value, Action<string> setValue, Func<bool> valid)
        {
            return TextField (Slot (row, width), FieldStyle, bindings, maxLength, number, value, setValue, valid);
        }

        /// <summary>
        /// A number field of the given width, with its unit after it in a slot of the given
        /// width. The number is right-aligned, against its unit.
        /// </summary>
        public InputField NumberField (Transform row, float width, string unit, float unitWidth, Bindings bindings,
            int maxLength, Func<string> value, Action<string> setValue, Func<bool> valid)
        {
            var slot = Slot (row, width);
            slot.GetComponent<HorizontalLayoutGroup> ().childForceExpandWidth = false;
            var field = TextField (slot, UnitFieldStyle, bindings, maxLength, true, value, setValue, valid);
            var unitStyle = new GUIStyle (LabelStyle);
            unitStyle.fixedWidth = unitWidth;
            Controls.Label (slot, unit, unitStyle);
            return field;
        }

        InputField TextField (Transform slot, GUIStyle style, Bindings bindings, int maxLength, bool number,
            Func<string> value, Action<string> setValue, Func<bool> valid)
        {
            var field = Controls.TextField (slot, style, maxLength);
            if (number)
                field.onValidateInput = (text, index, c) => char.IsDigit (c) ? c : '\0';
            field.onValueChanged.AddListener (x => setValue (x));
            bindings.Add (() => {
                // The field holds the text being typed, which the model may filter
                var text = value () ?? string.Empty;
                if (!field.isFocused && field.text != text)
                    field.text = text;
                Controls.SetValid (field, style, valid (), ErrorColor);
            });
            return field;
        }

        /// <summary>
        /// An error, which wraps, shown while the model has one.
        /// </summary>
        public void Error (Transform parent, Bindings bindings, Func<string> error)
        {
            var label = Controls.Label (parent, string.Empty, ErrorStyle);
            var box = Controls.Outer (label.transform.parent.gameObject);
            bindings.Add (() => {
                var text = error ();
                if (box.activeSelf != (text != null))
                    box.SetActive (text != null);
                if (text != null && label.text != text)
                    label.text = text;
            });
        }

        /// <summary>
        /// An error that is always shown.
        /// </summary>
        public void Error (Transform parent, string error)
        {
            Controls.Label (parent, error, ErrorStyle);
        }
    }
}
