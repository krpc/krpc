#pragma warning disable 1591

using System.Collections.Generic;
using UnityEngine;

namespace KRPC.UI
{
    public static class Skin
    {
        static GUISkin defaultSkin;
        static Texture2D windowBackground;
        static readonly Dictionary<Texture2D, Sprite> sprites = new Dictionary<Texture2D, Sprite> ();
        static readonly Dictionary<Color, Texture2D> solidTextures = new Dictionary<Color, Texture2D> ();

        /// <summary>
        /// The skin the windows are drawn with. Unity gives it only to an <c>OnGUI</c>, so
        /// it is null until <see cref="SkinCapture"/> has run.
        /// </summary>
        public static GUISkin DefaultSkin {
            get {
                if (defaultSkin == null && Event.current != null)
                    defaultSkin = GUI.skin;
                return defaultSkin;
            }
        }

        /// <summary>
        /// The font of the windows' text.
        /// </summary>
        internal static Font Font {
            get {
                var skin = DefaultSkin;
                return skin != null && skin.font != null ? skin.font : Resources.GetBuiltinResource<Font> ("Arial.ttf");
            }
        }

        /// <summary>
        /// A sprite of a style's texture, sliced by the style's border so that only its
        /// edges keep their size. One per texture, as the textures live as long as the game.
        /// </summary>
        internal static Sprite Sprite (Texture2D texture, RectOffset border)
        {
            if (texture == null)
                return null;
            Sprite sprite;
            if (!sprites.TryGetValue (texture, out sprite) || sprite == null) {
                sprite = UnityEngine.Sprite.Create (
                    texture, new Rect (0, 0, texture.width, texture.height), new Vector2 (0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4 (border.left, border.bottom, border.right, border.top));
                sprites [texture] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// An opaque background for the windows, in place of the skin's translucent one, with a
        /// gray border one pixel wide. Drawn with a border of one pixel, so the edges stay one
        /// pixel wide at any size.
        /// </summary>
        internal static Texture2D WindowBackground {
            get {
                if (windowBackground == null) {
                    windowBackground = new Texture2D (3, 3);
                    var fill = new Color (0.19f, 0.19f, 0.2f, 1f);
                    var border = new Color (0.5f, 0.5f, 0.5f, 1f);
                    for (var x = 0; x < 3; x++)
                        for (var y = 0; y < 3; y++)
                            windowBackground.SetPixel (x, y, x == 1 && y == 1 ? fill : border);
                    windowBackground.filterMode = FilterMode.Point;
                    windowBackground.Apply ();
                }
                return windowBackground;
            }
        }

        /// <summary>
        /// A button as wide as its label, with room either side of it.
        /// </summary>
        internal static GUIStyle ButtonStyle ()
        {
            var style = new GUIStyle (DefaultSkin.button);
            style.margin = new RectOffset (0, 0, 0, 0);
            style.padding = new RectOffset (8, 8, style.padding.top, style.padding.bottom);
            style.stretchWidth = false;
            style.fontSize = Controls.FontSize;
            return style;
        }

        /// <summary>
        /// A button of a dialog's row of buttons, at the bottom right of the dialog.
        /// </summary>
        internal static GUIStyle DialogButtonStyle ()
        {
            var style = ButtonStyle ();
            style.margin = new RectOffset (4, 0, 4, 0);
            return style;
        }

        /// <summary>
        /// A label in the windows' text.
        /// </summary>
        internal static GUIStyle LabelStyle ()
        {
            var style = new GUIStyle (DefaultSkin.label);
            style.margin = new RectOffset (0, 0, 0, 0);
            style.fontSize = Controls.FontSize;
            return style;
        }

        /// <summary>
        /// A texture of a single color. One per color, as the textures live as long as the game.
        /// </summary>
        internal static Texture2D SolidTexture (Color color)
        {
            Texture2D texture;
            if (!solidTextures.TryGetValue (color, out texture) || texture == null) {
                texture = new Texture2D (1, 1);
                texture.SetPixel (0, 0, color);
                texture.Apply ();
                solidTextures [color] = texture;
            }
            return texture;
        }
    }
}
