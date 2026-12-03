using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// The options of a combo box, listed over its button and the windows. A click outside
    /// the list closes it. One list is open at a time.
    /// </summary>
    static class ComboList
    {
        // The background of the option under the mouse, and the text colors of the options
        static readonly Color hoverBackground = new Color (0.5f, 0.5f, 0.5f, 0.4f);
        static readonly Color hoverTextColor = Color.white;
        static readonly Color normalTextColor = new Color (0.8f, 0.8f, 0.8f);

        static GameObject blocker;
        static Button openedBy;

        /// <summary>
        /// Open the list of a combo box's button, or close it if it is open.
        /// </summary>
        internal static void Toggle (Button button, GUIStyle listStyle, GUIStyle optionStyle, IList<string> options, Action<int> select)
        {
            var wasOpen = openedBy == button;
            Close ();
            if (!wasOpen)
                Open (button, listStyle, optionStyle, options, select);
        }

        /// <summary>
        /// Close the list.
        /// </summary>
        internal static void Close ()
        {
            if (blocker != null)
                UnityEngine.Object.Destroy (blocker);
            blocker = null;
            openedBy = null;
        }

        static void Open (Button button, GUIStyle listStyle, GUIStyle optionStyle, IList<string> options, Action<int> select)
        {
            var canvas = button.GetComponentInParent<Canvas> ().rootCanvas;
            openedBy = button;

            // Over the whole screen, under the list, to catch a click outside it
            blocker = Controls.Object (canvas.transform, "kRPC.ComboList");
            var blockerRect = blocker.GetComponent<RectTransform> ();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            blocker.AddComponent<Image> ().color = Color.clear;
            blocker.AddComponent<CloseOnClick> ();

            // At the button, as wide as it
            var list = Controls.Column (blocker.transform, "list");
            var buttonRect = button.GetComponent<RectTransform> ();
            var corners = new Vector3 [4];
            buttonRect.GetWorldCorners (corners);
            var rect = list.GetComponent<RectTransform> ();
            rect.anchorMin = new Vector2 (0, 1);
            rect.anchorMax = new Vector2 (0, 1);
            rect.pivot = new Vector2 (0, 1);
            rect.position = corners [1];
            rect.sizeDelta = new Vector2 (buttonRect.rect.width, 0);
            var background = list.AddComponent<Image> ();
            background.sprite = Skin.Sprite (listStyle.normal.background, listStyle.border);
            background.type = Image.Type.Sliced;
            list.GetComponent<VerticalLayoutGroup> ().padding =
                new RectOffset (listStyle.padding.left, listStyle.padding.right, listStyle.padding.top, listStyle.padding.bottom);
            list.AddComponent<ContentSizeFitter> ().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (var i = 0; i < options.Count; i++) {
                var index = i;
                var option = Controls.Button (list.transform, options [i], optionStyle, () => {
                    Close ();
                    select (index);
                });
                var highlight = option.gameObject.AddComponent<Image> ();
                // The button draws no sprite of its own, so the highlight is its graphic
                option.transition = Selectable.Transition.None;
                highlight.color = Color.clear;
                var label = option.GetComponentInChildren<Text> ();
                label.color = normalTextColor;
                var hover = option.gameObject.AddComponent<OptionHover> ();
                hover.Highlight = highlight;
                hover.Label = label;
            }
        }

        /// <summary>
        /// Closes the list on a click outside it.
        /// </summary>
        sealed class CloseOnClick : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick (PointerEventData eventData)
            {
                Close ();
            }
        }

        /// <summary>
        /// Highlights the option under the mouse.
        /// </summary>
        sealed class OptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            internal Image Highlight { get; set; }

            internal Text Label { get; set; }

            public void OnPointerEnter (PointerEventData eventData)
            {
                Highlight.color = hoverBackground;
                Label.color = hoverTextColor;
            }

            public void OnPointerExit (PointerEventData eventData)
            {
                Highlight.color = Color.clear;
                Label.color = normalTextColor;
            }
        }
    }
}
