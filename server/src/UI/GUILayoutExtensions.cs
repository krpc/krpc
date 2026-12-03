#pragma warning disable 1591

using UnityEngine;

namespace KRPC.UI
{
    public static class GUILayoutExtensions
    {
        public static GUIStyle SeparatorStyle (Color color)
        {
            var style = new GUIStyle ();
            style.normal.background = Skin.SolidTexture (color);
            return style;
        }

        /// <summary>
        /// The style of the line between the sections of a window.
        /// </summary>
        internal static GUIStyle SectionSeparatorStyle ()
        {
            var style = SeparatorStyle (new Color (0f, 0f, 0f, 0.25f));
            style.fixedHeight = 2;
            style.stretchWidth = true;
            style.margin = new RectOffset (2, 2, 3, 3);
            return style;
        }

        /// <summary>
        /// The style of the arrow that expands or collapses a section: the arrow alone,
        /// centered in a slot as tall as the section's header.
        /// </summary>
        public static GUIStyle ExpandStyle ()
        {
            var style = new GUIStyle ();
            style.imagePosition = ImagePosition.ImageOnly;
            style.alignment = TextAnchor.MiddleCenter;
            return style;
        }

        /// <summary>
        /// Size the arrow that expands or collapses a section to its header's style.
        /// </summary>
        public static void ScaleExpandStyle (GUIStyle style, GUIStyle header)
        {
            style.fixedWidth = 16 * GameSettings.UI_SCALE;
            style.fixedHeight = header.CalcSize (new GUIContent (" ")).y;
            style.margin.top = header.margin.top;
            style.margin.bottom = header.margin.bottom;
        }

        internal static GUIStyle ComboOptionsStyle ()
        {
            var style = new GUIStyle (Skin.DefaultSkin.window);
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
            style.normal.background = texture;
            style.onNormal.background = texture;
            style.border.top = style.border.bottom;
            style.padding.top = style.padding.bottom;
            return style;
        }

        internal static GUIStyle ComboOptionStyle ()
        {
            var style = new GUIStyle (Skin.DefaultSkin.label);
            // The combo list colors the option under the mouse
            style.normal.textColor = Color.white;
            style.hover.textColor = style.normal.textColor;
            style.active.textColor = style.normal.textColor;
            style.onHover.textColor = style.normal.textColor;
            style.onActive.textColor = style.normal.textColor;
            var texture = Skin.SolidTexture (new Color (0, 0, 0, 0));
            style.hover.background = texture;
            style.active.background = texture;
            return style;
        }
    }
}
