#pragma warning disable 1591

using System;
using System.Collections.Generic;
using KRPC.Utils;
using UnityEngine;

namespace KRPC.UI
{
    public abstract class ImmediateWindow : MonoBehaviour, IWindow
    {
        int id;
        bool hasInit;
        GUIStyle closeButtonStyle;
        GUIContent closeButtonContent;
        bool rescale = true;
        int uiScale;

        /// <summary>
        /// The font size of the windows, before the UI scale.
        /// </summary>
        protected const int FontSize = 14;

        /// <summary>
        /// The default width of a window, before the UI scale: 22 times the font size.
        /// </summary>
        protected const float DefaultWidth = 22 * FontSize;

        /// <summary>
        /// The gap between a window and the window or HUD element it opens beside, before the UI scale.
        /// </summary>
        protected const float Gap = 8f;

        protected int Id { get { return id; } }

        protected string Title { get; set; }

        protected GUIStyle Style { get; set; }

        /// <summary>
        /// The width of the window, before the UI scale, or zero for the width it is moved to.
        /// </summary>
        protected virtual float Width {
            get { return DefaultWidth; }
        }

        public event EventHandler OnShow;
        public event EventHandler OnHide;
        public event EventHandler<MovedEventArgs> OnMoved;
        public event EventHandler<MovedEventArgs> OnFinishMoving;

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
        // Whether the player has placed the window, in this scene or an earlier one
        bool saved;
        // Where the window was last placed by default, to tell whether the player has moved it since
        Vector2? placedAt;
        // Whether to place the window again once its height is known, as it opens
        bool placeAgain;
        // Whether the content has shrunk, so the window shrinks to fit it
        bool shrink;
        // The frame the window was last drawn in, to tell when it opens
        int drawnFrame = -2;
        bool moving;
        int movingCounter;
        // Whether the window holds the lock on the game's cameras
        bool cameraLocked;

        /// <summary>
        /// The position and size of the window when it was last drawn. Its height fits its content.
        /// </summary>
        public Rect Position {
            get { return position; }
        }

        /// <summary>
        /// Place the window where the player last left it, or by default for a zero width.
        /// </summary>
        internal void Restore (Tuple<float,float,float,float> rect)
        {
            saved = rect.Item3 > 0;
            if (saved)
                position = new Rect (rect.Item1, rect.Item2, rect.Item3, rect.Item4);
        }

        /// <summary>
        /// Whether the window stays in front of the other windows.
        /// </summary>
        protected virtual bool InFront {
            get { return false; }
        }

        /// <summary>
        /// The windows this one opens to the right of, by default.
        /// </summary>
        internal IList<IWindow> Beside { get; set; }

        /// <summary>
        /// The position of the top left corner of the window of the given size when the player
        /// has not placed it, or null to center it. By default, to the right of the rightmost
        /// shown window it opens beside.
        /// </summary>
        protected virtual Vector2? DefaultPosition (Vector2 size)
        {
            if (Beside == null)
                return null;
            IWindow rightmost = null;
            for (var i = 0; i < Beside.Count; i++) {
                var window = Beside [i];
                if (window.Visible && window.Position.width > 0 &&
                    (rightmost == null || window.Position.xMax > rightmost.Position.xMax))
                    rightmost = window;
            }
            if (rightmost == null)
                return null;
            return new Vector2 (rightmost.Position.xMax + Gap * GameSettings.UI_SCALE, rightmost.Position.y);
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

        // The game's cameras take the scroll wheel and the mouse drags unless locked, so we
        // lock them while the mouse is over the window
        public void Update ()
        {
            var mouse = new Vector2 (Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            var over = hasInit && Visible && !GameUIHidden && position.Contains (mouse);
            if (over != cameraLocked)
                LockCameras (over);
        }

        public virtual void OnDestroy ()
        {
            if (cameraLocked)
                LockCameras (false);
        }

        void LockCameras (bool locked)
        {
            var lockId = "kRPC.Window." + id;
            if (locked)
                InputLockManager.SetControlLock (ControlTypes.CAMERACONTROLS, lockId);
            else
                InputLockManager.RemoveControlLock (lockId);
            cameraLocked = locked;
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
                Style.border = new RectOffset (1, 1, 1, 1);
                Init ();
                closeButtonStyle = CloseButtonStyle ();
                closeButtonContent = new GUIContent (Icons.Instance.ButtonCloseWindow, "Close window");
                hasInit = true;
            }
            if (Visible) {
                var newUiScale = (int)(GameSettings.UI_SCALE * 100);
                if (uiScale != newUiScale) {
                    rescale = true;
                    uiScale = newUiScale;
                    Style.fontSize = (int)(FontSize * GameSettings.UI_SCALE);
                    if (Width > 0)
                        Style.fixedWidth = Width * GameSettings.UI_SCALE;
                    ScaleCloseButtonStyle (closeButtonStyle);
                }
                Place ();
                // The window grows to fit its content, and a height of zero shrinks it to fit
                if (shrink && Event.current.type == EventType.Layout) {
                    position.height = 0;
                    shrink = false;
                }
                var rect = new Rect (position.x, position.y, Width > 0 ? Style.fixedWidth : position.width, position.height);
                var newPosition = GUILayout.Window (id, rect, DrawWindow, Title, Style);
                if (InFront)
                    GUI.BringWindowToFront (id);
                if (newPosition.x != rect.x || newPosition.y != rect.y) {
                    moving = true;
                    movingCounter = 0;
                    saved = true;
                    ConstrainToScreen (ref newPosition);
                    position = newPosition;
                    OnMoved?.Invoke (this, new MovedEventArgs (position));
                } else {
                    position = newPosition;
                }
            }
            if (moving) {
                if (movingCounter > 50) {
                    moving = false;
                    OnFinishMoving?.Invoke(this, new MovedEventArgs(Position));
                }
                movingCounter++;
            }
        }

        // Place the window by default as it opens, unless the player has moved it. A window
        // left where it was placed is placed again each time it opens, beside the windows open then
        void Place ()
        {
            var frame = Time.frameCount;
            var opening = frame > drawnFrame + 1;
            drawnFrame = frame;
            if (opening)
                placeAgain = true;
            else if (!placeAgain || position.height <= 0)
                return;
            else
                placeAgain = false;
            if (saved || (placedAt.HasValue && placedAt.Value != position.position))
                return;
            var size = new Vector2 (Width > 0 ? Style.fixedWidth : position.width, position.height);
            var placed = DefaultPosition (size) ??
                new Vector2 ((Screen.width - size.x) / 2, (Screen.height - size.y) / 2);
            // Kept on the screen
            placed.x = Mathf.Round (Mathf.Clamp (placed.x, 0, Mathf.Max (0, Screen.width - size.x)));
            placed.y = Mathf.Round (Mathf.Clamp (placed.y, 0, Mathf.Max (0, Screen.height - size.y)));
            position.position = placed;
            placedAt = placed;
        }

        /// <summary>
        /// The mouse, in the window. The game updates the event's mouse position only on an
        /// input event, which a slow or fast move of the mouse can skip.
        /// </summary>
        protected Vector2 Mouse {
            get { return new Vector2 (Input.mousePosition.x - Position.x, Screen.height - Input.mousePosition.y - Position.y); }
        }

        void DrawWindow (int windowId)
        {
            // The controls under the mouse highlight as they repaint
            if (Event.current.type == EventType.Repaint)
                Event.current.mousePosition = Mouse;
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
            GUILayout.BeginVertical ();
            Draw (rescale);
            GUILayout.EndVertical ();
            rescale = false;
            // The bottom of the content, which the window fits
            if (Event.current.type == EventType.Repaint &&
                GUILayoutUtility.GetLastRect ().yMax + Style.padding.bottom < position.height - 1)
                shrink = true;
        }

        /// <summary>
        /// Move the window to the given position and width, as the player would.
        /// </summary>
        protected void MoveTo (Rect rect)
        {
            saved = true;
            position = rect;
        }

        /// <summary>
        /// The style of the button that closes a window.
        /// </summary>
        internal static GUIStyle CloseButtonStyle ()
        {
            var style = new GUIStyle (Skin.DefaultSkin.button);
            style.margin = new RectOffset (0, 0, 0, 0);
            style.padding = new RectOffset (0, 0, 0, 0);
            ScaleCloseButtonStyle (style);
            return style;
        }

        internal static void ScaleCloseButtonStyle (GUIStyle style)
        {
            style.fixedWidth = 16 * GameSettings.UI_SCALE;
            style.fixedHeight = 16 * GameSettings.UI_SCALE;
        }

        /// <summary>
        /// The width of the window's content.
        /// </summary>
        protected float ContentWidth {
            get { return Style.fixedWidth - Style.padding.horizontal; }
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
