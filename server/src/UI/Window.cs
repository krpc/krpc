#pragma warning disable 1591

using System;
using KRPC.Utils;
using UnityEngine;

namespace KRPC.UI
{
    public abstract class Window : MonoBehaviour
    {
        int id;
        bool hasInit;
        GUIStyle closeButtonStyle;
        GUIContent closeButtonContent;
        bool rescale = true;
        int uiScale;

        protected int Id { get { return id; } }

        protected string Title { get; set; }

        protected GUIStyle Style { get; set; }

        internal event EventHandler OnShow;
        public event EventHandler OnHide;
        internal event EventHandler<MovedEventArgs> OnStartMoving;
        internal event EventHandler<MovedEventArgs> OnMoved;
        internal event EventHandler<MovedEventArgs> OnFinishMoving;

        bool visible = true;

        public bool Visible {
            get { return visible; }
            set {
                if (!visible && value)
                    OnShow?.Invoke (this, EventArgs.Empty);
                if (visible && !value)
                    OnHide?.Invoke (this, EventArgs.Empty);
                visible = value;
            }
        }

        public bool Closable { get; set; }

        Rect position;
        bool moving;
        int movingCounter;

        public Rect Position {
            get { return position; }
            set {
                ConstrainToScreen (ref value);
                if (position != value)
                    OnMoved?.Invoke (this, new MovedEventArgs (value));
                position = value;
            }
        }
        
        private void Awake()
        {
            id = UnityEngine.Random.Range(1000, 2000000);
        }

        protected abstract void Init ();

        protected abstract void Draw (bool needRescale);

        // The game's loading screen, shown from a scene change's request until some frames
        // after the new scene has loaded
        static readonly Func<LoadingBufferMask> loadingScreen =
            Accessor.StaticGetter<LoadingBufferMask> (typeof (LoadingBufferMask), "Instance");

        /// <summary>
        /// Whether the game is hiding its own UI: while its loading screen shows, or once the
        /// player has hidden the UI.
        /// </summary>
        static bool GameUIHidden {
            get {
                var mask = loadingScreen == null ? null : loadingScreen ();
                if (mask != null && mask.loadingObject != null && mask.loadingObject.activeSelf)
                    return true;
                var ui = KSP.UI.UIMasterController.Instance;
                return ui != null && !ui.IsUIShowing;
            }
        }

        public void OnGUI ()
        {
            if (GameUIHidden)
                return;
            if (!hasInit) {
                var skin = Skin.DefaultSkin;
                Style = new GUIStyle (skin.window);
                Style.normal.background = Skin.WindowBackground;
                Style.onNormal.background = Skin.WindowBackground;
                Init ();
                closeButtonStyle = new GUIStyle (skin.button);
                closeButtonStyle.margin = new RectOffset (0, 0, 0, 0);
                closeButtonStyle.padding = new RectOffset (0, 0, 0, 0);
                closeButtonContent = new GUIContent (Icons.Instance.ButtonCloseWindow, "Close window");
                hasInit = true;
            }
            if (Visible) {
                var newUiScale = (int)(GameSettings.UI_SCALE * 100);
                if (uiScale != newUiScale) {
                    rescale = true;
                    uiScale = newUiScale;
                    Style.fontSize = (int)(14 * GameSettings.UI_SCALE);
                    closeButtonStyle.fixedWidth = 16 * GameSettings.UI_SCALE;
                    closeButtonStyle.fixedHeight = 16 * GameSettings.UI_SCALE;
                }
                var newPosition = GUILayout.Window (id, Position, DrawWindow, Title, Style);
                if (newPosition != Position) {
                    if (!moving) {
                        moving = true;
                        OnStartMoving?.Invoke(this, new MovedEventArgs(Position));
                    }
                    movingCounter = 0;
                }
                Position = newPosition;
            }
            if (moving) {
                if (movingCounter > 50) {
                    moving = false;
                    OnFinishMoving?.Invoke(this, new MovedEventArgs(Position));
                }
                movingCounter++;
            }
        }

        void DrawWindow (int windowId)
        {
            if (Closable) {
                if (GUI.Button (new Rect (Position.width - (2 + closeButtonStyle.fixedWidth), 2, closeButtonStyle.fixedWidth, closeButtonStyle.fixedHeight),
                        closeButtonContent, closeButtonStyle)) {
                    Visible = false;
                }
            }
            // The title font is scaled with UI_SCALE (see OnGUI) but the skin's window
            // style reserves a fixed-height title area, so reserve the extra height the
            // scaled title needs to stop the content overlapping it.
            GUILayout.Space ((int)(20 * (GameSettings.UI_SCALE - 1)));
            Draw (rescale);
            rescale = false;
        }

        /// <summary>
        /// Shrink the window to the height of its content.
        /// </summary>
        protected void ResetHeight ()
        {
            Position = new Rect (Position.x, Position.y, Position.width, 0f);
        }

        static void ConstrainToScreen (ref Rect rect)
        {
            const int border = 10;
            rect.x = Math.Max (-(rect.width - border), rect.x);
            rect.y = Math.Max (-(rect.height - border), rect.y);
            rect.x = Math.Min (Screen.width - border, rect.x);
            rect.y = Math.Min (Screen.height - border, rect.y);
        }
    }
}
