using System.Collections.Generic;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// The widths of the rows of a form. Every control of the form is as wide as its widest
    /// combo box or number field, and sits at the right of its row, clear of the labels.
    /// </summary>
    sealed class FormWidths
    {
        // The narrowest a control gets, before the scale
        const float minControlWidth = 80f;
        // The space between a label and its control, before the scale
        const float labelGap = 8f;

        static readonly GUIContent content = new GUIContent ();

        readonly Form form;
        float label;
        float combo;
        float number;
        float unit;

        public FormWidths (Form form)
        {
            this.form = form;
        }

        static float Width (GUIStyle style, string text)
        {
            content.text = text;
            return style.CalcSize (content).x;
        }

        /// <summary>
        /// Make room for the label of a row.
        /// </summary>
        public void FitLabel (string text)
        {
            label = Mathf.Max (label, Width (form.LabelStyle, text));
        }

        /// <summary>
        /// Make room for a combo box with the given options.
        /// </summary>
        public void FitCombo (string labelText, IList<string> options)
        {
            FitLabel (labelText);
            for (var i = 0; i < options.Count; i++)
                combo = Mathf.Max (combo, Width (form.ButtonStyle, options [i]));
        }

        /// <summary>
        /// Make room for a number field, with an optional unit.
        /// </summary>
        public void FitNumber (string labelText, string unitText)
        {
            FitLabel (labelText);
            // Wide enough for a time in microseconds
            number = Mathf.Max (number, Width (form.FieldStyle, "00000000"));
            if (unitText != null)
                unit = Mathf.Max (unit, Width (form.LabelStyle, unitText));
        }

        /// <summary>
        /// The width of the slot for a unit after a field.
        /// </summary>
        public float Unit {
            get { return unit; }
        }

        /// <summary>
        /// The width of each control in a row of the given width, kept clear of the labels. The
        /// scale is the one the styles' sizes are in.
        /// </summary>
        public float Control (float rowWidth, float scale)
        {
            var width = Mathf.Max (combo, number + unit);
            var max = rowWidth - label - labelGap * scale;
            return Mathf.Max (minControlWidth * scale, Mathf.Min (width, max));
        }
    }
}
