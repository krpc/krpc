using System;
using System.Collections.Generic;
using KSP.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// A window of the server, drawn with uGUI on the game's canvas of app windows. The pause
    /// menu, its settings and the game's dialogs draw over it, and hiding the game's interface
    /// hides it.
    /// </summary>
    /// <remarks>
    /// Sizes are in the canvas's units, which the canvas scales by the UI scale. Positions are
    /// in screen pixels from the top left, as the addon saves them.
    /// </remarks>
    public abstract class Window : MonoBehaviour
    {
        /// <summary>
        /// The size of the windows' text, before the UI scale.
        /// </summary>
        protected const int FontSize = Controls.FontSize;

        /// <summary>
        /// The default width of a window, before the UI scale: 22 times the font size.
        /// </summary>
        protected const float DefaultWidth = 22 * FontSize;

        /// <summary>
        /// The gap between a window and the window or HUD element it opens beside, before the UI scale.
        /// </summary>
        protected const float Gap = 8f;

        // The size of the close button, and its distance from the corner
        const float closeSize = 16f;
        const float closeInset = 2f;

        GameObject root;
        RectTransform rect;
        Canvas canvas;
        Text title;
        string titleText;
        // Where the window is on the screen, in pixels from the top left
        Vector2 position;
        // The screen and scale the position was applied for
        Vector2 appliedScreen;
        float appliedScale;
        // Whether the player has placed the window, in this scene or an earlier one
        bool saved;
        // Where the window was last placed by default, to tell whether the player has moved it since
        Vector2? placedAt;
        bool visible = true;
        // Whether the window holds the lock on the game's cameras
        bool cameraLocked;

        /// <summary>
        /// The window's title.
        /// </summary>
        protected string Title {
            get { return titleText; }
            set {
                titleText = value;
                if (title != null)
                    title.text = value;
            }
        }

        /// <summary>
        /// The width of the window, before the UI scale.
        /// </summary>
        protected virtual float Width {
            get { return DefaultWidth; }
        }

        /// <summary>
        /// The style of the window, from the skin.
        /// </summary>
        protected GUIStyle Style { get; private set; }

        /// <summary>
        /// The column the window's controls go in.
        /// </summary>
        protected Transform Content { get; private set; }

        /// <summary>
        /// Whether the window goes on the game's canvas of dialogs, in front of the other
        /// windows and the pause menu.
        /// </summary>
        protected virtual bool InFront {
            get { return false; }
        }

        /// <summary>
        /// The scale of the canvas, from its units to screen pixels.
        /// </summary>
        protected float CanvasScale {
            get { return canvas.scaleFactor; }
        }

        /// <summary>
        /// The width of the window's content, before the UI scale.
        /// </summary>
        protected float ContentWidth {
            get { return Width - Style.padding.horizontal; }
        }

        /// <summary>
        /// Raised when the window is shown.
        /// </summary>
        public event EventHandler OnShow;

        /// <summary>
        /// Raised when the window is hidden.
        /// </summary>
        public event EventHandler OnHide;

        /// <summary>
        /// Raised as the player moves the window.
        /// </summary>
        public event EventHandler<MovedEventArgs> OnMoved;

        /// <summary>
        /// Raised once the player stops moving the window.
        /// </summary>
        public event EventHandler<MovedEventArgs> OnFinishMoving;

        /// <summary>
        /// Whether the window is shown.
        /// </summary>
        public bool Visible {
            get { return visible; }
            set {
                if (!visible && value)
                    OnShow?.Invoke (this, EventArgs.Empty);
                if (visible && !value)
                    OnHide?.Invoke (this, EventArgs.Empty);
                visible = value;
                if (root != null && root.activeSelf != value) {
                    root.SetActive (value);
                    if (value) {
                        root.transform.SetAsLastSibling ();
                        Place ();
                    }
                }
            }
        }

        /// <summary>
        /// Whether the window has a button that closes it.
        /// </summary>
        public bool Closable { get; set; }

        /// <summary>
        /// The windows this one opens to the right of, by default.
        /// </summary>
        internal IList<Window> Beside { get; set; }

        /// <summary>
        /// The position and size of the window on the screen, in pixels from the top left.
        /// </summary>
        public Rect Position {
            get {
                if (rect == null)
                    return new Rect (position, Vector2.zero);
                var size = rect.rect.size * canvas.scaleFactor;
                return new Rect (position, size);
            }
        }

        /// <summary>
        /// Place the window where the player last left it, or by default for a zero width.
        /// </summary>
        internal void Restore (Tuple<float,float,float,float> saved)
        {
            this.saved = saved.Item3 > 0;
            if (this.saved)
                position = new Vector2 (saved.Item1, saved.Item2);
        }

        /// <summary>
        /// Add the window's controls to <see cref="Content"/>.
        /// </summary>
        protected abstract void Build ();

        /// <summary>
        /// Update the window's controls from their model, once a frame while it is shown.
        /// </summary>
        protected virtual void Refresh ()
        {
        }

        /// <summary>
        /// The position of the top left corner of the window of the given size when the player
        /// has not placed it, or null to center it. By default, to the right of the rightmost
        /// shown window it opens beside.
        /// </summary>
        protected virtual Vector2? DefaultPosition (Vector2 size)
        {
            if (Beside == null)
                return null;
            Window rightmost = null;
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

        /// <summary>
        /// Build the window once it can be, and keep it up to date.
        /// </summary>
        public void Update ()
        {
            if (root == null && !Create ())
                return;
            if (visible) {
                Refresh ();
                Apply ();
                if (Input.GetMouseButtonDown (0) && Clicked ())
                    root.transform.SetAsLastSibling ();
            }
            var over = visible && UIMasterController.Instance.IsUIShowing && Position.Contains (ScreenMouse);
            if (over != cameraLocked)
                LockCameras (over);
        }

        /// <summary>
        /// Remove the window with the scene.
        /// </summary>
        public virtual void OnDestroy ()
        {
            ComboList.Close ();
            if (cameraLocked)
                LockCameras (false);
            // The canvas outlives the scene, and the window with it
            if (root != null)
                Destroy (root);
        }

        // The game's cameras take the scroll wheel and the mouse drags unless locked, so we
        // lock them while the mouse is over the window
        void LockCameras (bool locked)
        {
            var lockId = "kRPC.Window." + GetInstanceID ();
            if (locked)
                InputLockManager.SetControlLock (ControlTypes.CAMERACONTROLS, lockId);
            else
                InputLockManager.RemoveControlLock (lockId);
            cameraLocked = locked;
        }

        static readonly List<RaycastResult> raycastResults = new List<RaycastResult> ();

        // Whether the click is on the window, rather than on what is in front of it. The
        // control clicked takes the click's events, so we ask the event system what is under it
        bool Clicked ()
        {
            var events = EventSystem.current;
            if (events == null || !Position.Contains (ScreenMouse))
                return false;
            var pointer = new PointerEventData (events);
            pointer.position = Input.mousePosition;
            events.RaycastAll (pointer, raycastResults);
            var clicked = raycastResults.Count > 0 && raycastResults [0].gameObject.transform.IsChildOf (root.transform);
            raycastResults.Clear ();
            return clicked;
        }

        static Vector2 ScreenMouse {
            get { return new Vector2 (Input.mousePosition.x, Screen.height - Input.mousePosition.y); }
        }

        // Build the window once the skin and the game's canvas exist
        bool Create ()
        {
            var controller = UIMasterController.Instance;
            var skin = Skin.DefaultSkin;
            if (controller == null || skin == null)
                return false;
            canvas = InFront ? controller.dialogCanvas : controller.appCanvas;
            if (canvas == null)
                return false;
            Style = new GUIStyle (skin.window);

            root = Controls.Object (canvas.transform, "kRPC." + GetType ().Name);
            rect = root.GetComponent<RectTransform> ();
            rect.anchorMin = new Vector2 (0, 1);
            rect.anchorMax = new Vector2 (0, 1);
            rect.pivot = new Vector2 (0, 1);
            rect.sizeDelta = new Vector2 (Width, 0);
            var background = root.AddComponent<Image> ();
            background.sprite = Skin.Sprite (Skin.WindowBackground, new RectOffset (1, 1, 1, 1));
            background.type = Image.Type.Sliced;
            var layout = root.AddComponent<VerticalLayoutGroup> ();
            layout.padding = new RectOffset (Style.padding.left, Style.padding.right, Style.padding.top, Style.padding.bottom);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            // The window is as tall as its content
            var fitter = root.AddComponent<ContentSizeFitter> ();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            root.AddComponent<WindowDrag> ().Window = this;

            CreateTitle ();
            if (Closable)
                CreateCloseButton ();
            Content = Controls.Column (root.transform, "content").transform;
            Build ();

            root.SetActive (visible);
            if (visible)
                Place ();
            return true;
        }

        // The title, centered in the window's top padding
        void CreateTitle ()
        {
            var obj = Controls.Object (root.transform, "title");
            obj.AddComponent<LayoutElement> ().ignoreLayout = true;
            var titleRect = obj.GetComponent<RectTransform> ();
            titleRect.anchorMin = new Vector2 (0, 1);
            titleRect.anchorMax = new Vector2 (1, 1);
            titleRect.pivot = new Vector2 (0.5f, 1);
            titleRect.offsetMin = new Vector2 (0, -Style.padding.top);
            titleRect.offsetMax = Vector2.zero;
            title = obj.AddComponent<Text> ();
            title.font = Skin.Font;
            title.fontSize = FontSize;
            title.color = Style.normal.textColor;
            title.alignment = TextAnchor.MiddleCenter;
            title.raycastTarget = false;
            title.text = titleText;
        }

        void CreateCloseButton ()
        {
            var icon = Controls.IconButton (root.transform, Icons.Instance.ButtonCloseWindow, Skin.DefaultSkin.button, closeSize, () => Visible = false);
            var button = icon.transform.parent;
            button.name = "close";
            button.GetComponent<LayoutElement> ().ignoreLayout = true;
            var buttonRect = button.GetComponent<RectTransform> ();
            buttonRect.anchorMin = new Vector2 (1, 1);
            buttonRect.anchorMax = new Vector2 (1, 1);
            buttonRect.pivot = new Vector2 (1, 1);
            buttonRect.anchoredPosition = new Vector2 (-closeInset, -closeInset);
            buttonRect.sizeDelta = new Vector2 (closeSize, closeSize);
        }

        // Place the window by default as it opens, unless the player has moved it. A window
        // left where it was placed is placed again each time it opens, beside the windows open then
        void Place ()
        {
            // The height of the window, which its default position depends on
            LayoutRebuilder.ForceRebuildLayoutImmediate (rect);
            if (!saved && (!placedAt.HasValue || placedAt.Value == position)) {
                var size = Position.size;
                var placed = DefaultPosition (size) ??
                    new Vector2 ((Screen.width - size.x) / 2, (Screen.height - size.y) / 2);
                // Kept on the screen
                placed.x = Mathf.Round (Mathf.Clamp (placed.x, 0, Mathf.Max (0, Screen.width - size.x)));
                placed.y = Mathf.Round (Mathf.Clamp (placed.y, 0, Mathf.Max (0, Screen.height - size.y)));
                position = placed;
                placedAt = placed;
            }
            appliedScale = 0;
            Apply ();
        }

        // Put the window at its position, when the position, the screen or the scale changed
        void Apply ()
        {
            var screen = new Vector2 (Screen.width, Screen.height);
            var scale = canvas.scaleFactor;
            if (scale == appliedScale && screen == appliedScreen &&
                rect.anchoredPosition == AnchoredPosition (scale))
                return;
            appliedScale = scale;
            appliedScreen = screen;
            position = Constrained (position, Position.size);
            rect.anchoredPosition = AnchoredPosition (scale);
        }

        Vector2 AnchoredPosition (float scale)
        {
            return new Vector2 (position.x / scale, -position.y / scale);
        }

        // Most of the window kept on the screen
        static Vector2 Constrained (Vector2 position, Vector2 size)
        {
            const int border = 10;
            position.x = Math.Max (-(size.x - border), position.x);
            position.y = Math.Max (-(size.y - border), position.y);
            position.x = Math.Min (Screen.width - border, position.x);
            position.y = Math.Min (Screen.height - border, position.y);
            return position;
        }

        void Drag (Vector2 delta)
        {
            saved = true;
            position = Constrained (position + new Vector2 (delta.x, -delta.y), Position.size);
            if (rect != null)
                rect.anchoredPosition = AnchoredPosition (canvas.scaleFactor);
            OnMoved?.Invoke (this, new MovedEventArgs (Position));
        }

        void EndDrag ()
        {
            OnFinishMoving?.Invoke (this, new MovedEventArgs (Position));
        }

        /// <summary>
        /// Moves its window as the player drags it, by a part of it that is not a control.
        /// </summary>
        sealed class WindowDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            internal Window Window { get; set; }

            bool dragging;

            public void OnBeginDrag (PointerEventData eventData)
            {
                var pressed = eventData.pointerPressRaycast.gameObject;
                dragging = eventData.button == PointerEventData.InputButton.Left &&
                    (pressed == null || pressed.GetComponentInParent<Selectable> () == null);
            }

            public void OnDrag (PointerEventData eventData)
            {
                if (dragging)
                    Window.Drag (eventData.delta);
            }

            public void OnEndDrag (PointerEventData eventData)
            {
                if (dragging)
                    Window.EndDrag ();
                dragging = false;
            }
        }
    }
}
