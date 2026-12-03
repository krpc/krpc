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
        // The background of the option under the mouse
        static readonly Color hoverBackground = new Color (0.5f, 0.5f, 0.5f, 0.4f);

        static Texture2D listTexture;
        static GameObject blocker;
        static Button openedBy;

        /// <summary>
        /// The style of the list: a dark box.
        /// </summary>
        internal static GUIStyle ListStyle ()
        {
            var style = new GUIStyle (Skin.DefaultSkin.window);
            style.normal.background = ListTexture ();
            style.border.top = style.border.bottom;
            style.padding.top = style.padding.bottom;
            return style;
        }

        static Texture2D ListTexture ()
        {
            if (listTexture != null)
                return listTexture;
            var texture = new Texture2D (16, 16, TextureFormat.RGBA32, false);
            const int border = 2;
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < texture.width; x++) {
                for (int y = 0; y < texture.height; y++) {
                    if (x < border || x > texture.width - border || y < border || y > texture.height - border)
                        texture.SetPixel (x, y, new Color (0, 0, 0, 0));
                    else
                        texture.SetPixel (x, y, new Color (0, 0, 0, 0.9f));
                }
            }
            texture.Apply ();
            listTexture = texture;
            return texture;
        }

        /// <summary>
        /// The style of an option: gray text, white under the mouse.
        /// </summary>
        internal static GUIStyle OptionStyle ()
        {
            var style = new GUIStyle (Skin.DefaultSkin.label);
            style.normal.textColor = new Color (0.8f, 0.8f, 0.8f);
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            return style;
        }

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
            Controls.Stretch (blockerRect);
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
                option.gameObject.AddComponent<OptionHover> ().Highlight = highlight;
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
        /// Highlights the option under the mouse. The button colors its label.
        /// </summary>
        sealed class OptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            internal Image Highlight { get; set; }

            public void OnPointerEnter (PointerEventData eventData)
            {
                Highlight.color = hoverBackground;
            }

            public void OnPointerExit (PointerEventData eventData)
            {
                Highlight.color = Color.clear;
            }
        }
    }
}
