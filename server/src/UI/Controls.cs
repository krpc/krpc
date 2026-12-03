using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// The uGUI controls of the windows. Each is drawn from a <see cref="GUIStyle"/> as IMGUI
    /// draws it: the style's textures, padding, alignment and text colors.
    /// </summary>
    static class Controls
    {
        /// <summary>
        /// The size of the windows' text, before the UI scale.
        /// </summary>
        internal const int FontSize = 14;

        /// <summary>
        /// The alpha of a disabled control, as IMGUI draws one.
        /// </summary>
        const float disabledAlpha = 0.5f;

        /// <summary>
        /// The size of a light's texture against its slot, and its offset from the slot's
        /// center, which put the bulb in the middle of the slot.
        /// </summary>
        const float lightOverflow = 2.1f;
        static readonly Vector2 lightOffset = new Vector2 (-3, 0.5f);

        // Taken by the controls, so that the keys the game uses do not move the focus
        static readonly Navigation noNavigation = new Navigation { mode = Navigation.Mode.None };

        /// <summary>
        /// A new object of the interface, in the given parent.
        /// </summary>
        internal static GameObject Object (Transform parent, string name)
        {
            var obj = new GameObject (name, typeof (RectTransform));
            obj.layer = parent.gameObject.layer;
            obj.transform.SetParent (parent, false);
            return obj;
        }

        /// <summary>
        /// A column of controls, each as wide as the column.
        /// </summary>
        internal static GameObject Column (Transform parent, string name)
        {
            var obj = Object (parent, name);
            var layout = obj.AddComponent<VerticalLayoutGroup> ();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return obj;
        }

        /// <summary>
        /// A row of controls, each as wide as it asks to be.
        /// </summary>
        internal static GameObject Row (Transform parent, string name)
        {
            var obj = Object (parent, name);
            var layout = obj.AddComponent<HorizontalLayoutGroup> ();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            return obj;
        }

        /// <summary>
        /// A box as a style lays it out: its margin, its padding around its content, its
        /// background, its fixed size and whether it stretches.
        /// </summary>
        static GameObject Box (Transform parent, string name, GUIStyle style)
        {
            var margin = style.margin;
            if (margin.left != 0 || margin.right != 0 || margin.top != 0 || margin.bottom != 0) {
                var outer = Object (parent, MarginName);
                var outerLayout = outer.AddComponent<HorizontalLayoutGroup> ();
                outerLayout.padding = new RectOffset (margin.left, margin.right, margin.top, margin.bottom);
                outerLayout.childControlWidth = true;
                outerLayout.childControlHeight = true;
                outerLayout.childForceExpandWidth = true;
                outerLayout.childForceExpandHeight = false;
                parent = outer.transform;
            }
            var obj = Object (parent, name);
            var layout = obj.AddComponent<HorizontalLayoutGroup> ();
            // The content offset moves the content without moving the box
            var offset = style.contentOffset;
            layout.padding = new RectOffset (style.padding.left + (int)offset.x, style.padding.right - (int)offset.x,
                style.padding.top + (int)offset.y, style.padding.bottom - (int)offset.y);
            layout.childAlignment = style.alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            if (style.normal.background != null)
                Background (obj.transform, style);
            var element = obj.AddComponent<LayoutElement> ();
            if (style.fixedWidth > 0) {
                element.minWidth = style.fixedWidth;
                element.preferredWidth = style.fixedWidth;
            }
            if (style.fixedHeight > 0) {
                element.minHeight = style.fixedHeight;
                element.preferredHeight = style.fixedHeight;
            }
            element.flexibleWidth = style.stretchWidth && style.fixedWidth <= 0 ? 1 : 0;
            return obj;
        }

        const string MarginName = "margin";

        /// <summary>
        /// The outermost object of a control's box: its margin, if its style has one.
        /// </summary>
        internal static GameObject Outer (GameObject box)
        {
            var parent = box.transform.parent;
            return parent != null && parent.name == MarginName ? parent.gameObject : box;
        }

        /// <summary>
        /// The background of a box in a style, drawn past the box by the style's overflow, as
        /// IMGUI draws it.
        /// </summary>
        static Image Background (Transform box, GUIStyle style)
        {
            var obj = Object (box, "background");
            obj.transform.SetAsFirstSibling ();
            obj.AddComponent<LayoutElement> ().ignoreLayout = true;
            var rect = obj.GetComponent<RectTransform> ();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2 (-style.overflow.left, -style.overflow.bottom);
            rect.offsetMax = new Vector2 (style.overflow.right, style.overflow.top);
            var image = obj.AddComponent<Image> ();
            image.sprite = Skin.Sprite (style.normal.background, style.border);
            image.type = Image.Type.Sliced;
            return image;
        }

        /// <summary>
        /// The background a box was given.
        /// </summary>
        static Image Background (Transform box)
        {
            var background = box.Find ("background");
            return background == null ? null : background.GetComponent<Image> ();
        }

        static Text Text (Transform parent, string text, GUIStyle style)
        {
            var label = Object (parent, "text").AddComponent<Text> ();
            label.font = style.font != null ? style.font : Skin.Font;
            label.fontSize = style.fontSize > 0 ? style.fontSize : FontSize;
            label.fontStyle = style.fontStyle;
            label.color = style.normal.textColor;
            label.alignment = style.alignment;
            label.horizontalOverflow = style.wordWrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        /// <summary>
        /// A label in the given style.
        /// </summary>
        internal static Text Label (Transform parent, string text, GUIStyle style)
        {
            var box = Box (parent, "label", style);
            var label = Text (box.transform, text, style);
            // A label that wraps is as wide as its box, and as tall as its lines
            if (style.wordWrap)
                box.GetComponent<HorizontalLayoutGroup> ().childForceExpandWidth = true;
            return label;
        }

        /// <summary>
        /// A button in the given style. It takes no keyboard focus, so a key the game uses
        /// cannot press it.
        /// </summary>
        internal static Button Button (Transform parent, string text, GUIStyle style, UnityAction onClick)
        {
            var box = Box (parent, "button", style);
            var button = box.AddComponent<Button> ();
            var color = box.AddComponent<LabelColor> ();
            color.Label = Text (box.transform, text, style);
            color.Style = style;
            button.targetGraphic = Background (box.transform);
            button.transition = Selectable.Transition.SpriteSwap;
            var state = new SpriteState ();
            state.highlightedSprite = Skin.Sprite (style.hover.background, style.border);
            state.pressedSprite = Skin.Sprite (style.active.background, style.border);
            state.selectedSprite = Skin.Sprite (style.normal.background, style.border);
            state.disabledSprite = Skin.Sprite (style.normal.background, style.border);
            button.spriteState = state;
            button.navigation = noNavigation;
            button.onClick.AddListener (onClick);
            return button;
        }

        /// <summary>
        /// A toggle in the given style, bound to its value. Its style's background draws the
        /// check box, on or off.
        /// </summary>
        internal static Button Toggle (Transform parent, string text, GUIStyle style, Bindings bindings,
            Func<bool> value, Action<bool> set)
        {
            var button = Button (parent, text, style, () => set (!value ()));
            var background = (Image)button.targetGraphic;
            bool? shown = null;
            bindings.Add (() => {
                var on = value ();
                if (shown == on)
                    return;
                shown = on;
                background.sprite = Skin.Sprite (on ? style.onNormal.background : style.normal.background, style.border);
                var state = new SpriteState ();
                state.highlightedSprite = Skin.Sprite (on ? style.onHover.background : style.hover.background, style.border);
                state.pressedSprite = Skin.Sprite (on ? style.onActive.background : style.active.background, style.border);
                state.selectedSprite = background.sprite;
                state.disabledSprite = background.sprite;
                button.spriteState = state;
            });
            return button;
        }

        /// <summary>
        /// A column that scrolls up and down, with a scroll bar in the given styles while its
        /// content is taller than it. Returns the column, for its content.
        /// </summary>
        internal static Transform ScrollView (Transform parent, GUIStyle scrollbar, GUIStyle thumb, out LayoutElement size)
        {
            var root = Object (parent, "scroll view");
            size = root.AddComponent<LayoutElement> ();
            var scroll = root.AddComponent<ScrollRect> ();

            var viewport = Object (root.transform, "viewport");
            Stretch (viewport.GetComponent<RectTransform> ());
            viewport.AddComponent<RectMask2D> ();
            // Takes the scroll wheel over the whole view
            viewport.AddComponent<Image> ().color = Color.clear;

            var content = Column (viewport.transform, "content");
            var contentRect = content.GetComponent<RectTransform> ();
            contentRect.anchorMin = new Vector2 (0, 1);
            contentRect.anchorMax = new Vector2 (1, 1);
            contentRect.pivot = new Vector2 (0.5f, 1);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            content.AddComponent<ContentSizeFitter> ().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = Object (root.transform, "scrollbar");
            var barRect = bar.GetComponent<RectTransform> ();
            barRect.anchorMin = new Vector2 (1, 0);
            barRect.anchorMax = new Vector2 (1, 1);
            barRect.pivot = new Vector2 (1, 0.5f);
            barRect.sizeDelta = new Vector2 (scrollbar.fixedWidth, 0);
            var track = bar.AddComponent<Image> ();
            track.sprite = Skin.Sprite (scrollbar.normal.background, scrollbar.border);
            track.type = Image.Type.Sliced;
            var area = Object (bar.transform, "sliding area");
            Stretch (area.GetComponent<RectTransform> ());
            var handle = Object (area.transform, "handle");
            Stretch (handle.GetComponent<RectTransform> ());
            var handleImage = handle.AddComponent<Image> ();
            handleImage.sprite = Skin.Sprite (thumb.normal.background, thumb.border);
            handleImage.type = Image.Type.Sliced;
            var scrollbarControl = bar.AddComponent<Scrollbar> ();
            scrollbarControl.handleRect = handle.GetComponent<RectTransform> ();
            scrollbarControl.targetGraphic = handleImage;
            scrollbarControl.direction = Scrollbar.Direction.BottomToTop;
            scrollbarControl.navigation = noNavigation;

            scroll.content = contentRect;
            scroll.viewport = viewport.GetComponent<RectTransform> ();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 2 * FontSize;
            scroll.verticalScrollbar = scrollbarControl;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            return content.transform;
        }

        internal static void Stretch (RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// A button of the given size, showing an icon over the whole of it.
        /// </summary>
        internal static RawImage IconButton (Transform parent, Texture texture, GUIStyle style, float size, UnityAction onClick)
        {
            var buttonStyle = new GUIStyle (style);
            buttonStyle.margin = new RectOffset (0, 0, 0, 0);
            buttonStyle.padding = new RectOffset (0, 0, 0, 0);
            buttonStyle.fixedWidth = size;
            buttonStyle.fixedHeight = size;
            var button = Button (parent, string.Empty, buttonStyle, onClick);
            var icon = Object (button.transform, "icon").AddComponent<RawImage> ();
            icon.texture = texture;
            icon.raycastTarget = false;
            // Over the whole button, rather than laid out by it
            icon.gameObject.AddComponent<LayoutElement> ().ignoreLayout = true;
            Stretch (icon.GetComponent<RectTransform> ());
            return icon;
        }

        /// <summary>
        /// The style of the line between the sections of a window.
        /// </summary>
        internal static GUIStyle SeparatorStyle ()
        {
            var style = new GUIStyle ();
            style.normal.background = Skin.SolidTexture (new Color (0f, 0f, 0f, 0.25f));
            style.fixedHeight = 2;
            style.stretchWidth = true;
            style.margin = new RectOffset (2, 2, 3, 3);
            return style;
        }

        /// <summary>
        /// A line across a column, between its sections.
        /// </summary>
        internal static void Separator (Transform parent, GUIStyle style)
        {
            var box = Box (parent, "separator", style);
            Background (box.transform).raycastTarget = false;
        }

        /// <summary>
        /// Empty space in a column or row, of the given height or width.
        /// </summary>
        internal static GameObject Space (Transform parent, float size)
        {
            var element = Object (parent, "space").AddComponent<LayoutElement> ();
            element.minHeight = size;
            element.minWidth = size;
            return element.gameObject;
        }

        /// <summary>
        /// Space that takes the room left in a row, pushing what follows to the right.
        /// </summary>
        internal static void FlexibleSpace (Transform parent)
        {
            Object (parent, "flexible space").AddComponent<LayoutElement> ().flexibleWidth = 1;
        }

        /// <summary>
        /// An icon, centered in a slot of the given size, and shrunk to fit it.
        /// </summary>
        internal static RawImage Icon (Transform parent, Texture texture, float width, float height)
        {
            var slot = Object (parent, "icon");
            var element = slot.AddComponent<LayoutElement> ();
            element.minWidth = width;
            element.preferredWidth = width;
            element.minHeight = height;
            element.preferredHeight = height;
            var icon = Object (slot.transform, "image").AddComponent<RawImage> ();
            icon.texture = texture;
            icon.raycastTarget = false;
            var rect = icon.GetComponent<RectTransform> ();
            var scale = Mathf.Min (1, Mathf.Min (width / texture.width, height / texture.height));
            rect.sizeDelta = new Vector2 (texture.width, texture.height) * scale;
            return icon;
        }

        /// <summary>
        /// A light, lit or not, drawn with the game's toggle in a slot of the given size. The
        /// toggle's bulb is a small part of its texture, which overflows the slot.
        /// </summary>
        internal static Image Light (Transform parent, float size)
        {
            var slot = Object (parent, "light");
            var element = slot.AddComponent<LayoutElement> ();
            element.minWidth = size;
            element.preferredWidth = size;
            element.minHeight = size;
            element.preferredHeight = size;
            var light = Object (slot.transform, "image").AddComponent<Image> ();
            light.raycastTarget = false;
            light.preserveAspect = true;
            var rect = light.GetComponent<RectTransform> ();
            rect.sizeDelta = new Vector2 (size, size) * lightOverflow;
            rect.anchoredPosition = lightOffset;
            SetLight (light, false);
            return light;
        }

        /// <summary>
        /// Light or put out a light.
        /// </summary>
        internal static void SetLight (Image light, bool lit)
        {
            var toggle = HighLogic.Skin.toggle;
            var texture = lit ? toggle.onNormal.background : toggle.normal.background;
            var sprite = Skin.Sprite (texture, new RectOffset (0, 0, 0, 0));
            if (light.sprite != sprite)
                light.sprite = sprite;
        }

        /// <summary>
        /// A text field in the given style, which takes the keyboard from the game while it
        /// has the focus.
        /// </summary>
        internal static InputField TextField (Transform parent, GUIStyle style, int maxLength)
        {
            var box = Object (parent, "field");
            var image = Background (box.transform, style);
            var element = box.AddComponent<LayoutElement> ();
            var height = style.CalcSize (new GUIContent (" ")).y;
            element.minHeight = height;
            element.preferredHeight = height;
            element.flexibleWidth = 1;

            var label = Text (box.transform, string.Empty, style);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rect = label.GetComponent<RectTransform> ();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2 (style.padding.left, style.padding.bottom);
            rect.offsetMax = new Vector2 (-style.padding.right, -style.padding.top);

            var field = box.AddComponent<InputField> ();
            field.textComponent = label;
            field.targetGraphic = image;
            field.characterLimit = maxLength;
            field.lineType = InputField.LineType.SingleLine;
            field.transition = Selectable.Transition.SpriteSwap;
            var state = new SpriteState ();
            state.highlightedSprite = Skin.Sprite (style.hover.background, style.border);
            state.pressedSprite = Skin.Sprite (style.focused.background, style.border);
            state.selectedSprite = Skin.Sprite (style.focused.background, style.border);
            state.disabledSprite = Skin.Sprite (style.normal.background, style.border);
            field.spriteState = state;
            field.caretColor = style.focused.textColor;
            field.customCaretColor = true;
            field.navigation = noNavigation;
            box.AddComponent<KeyboardLock> ().Field = field;
            return field;
        }

        /// <summary>
        /// Tint a field, and its text, while its value is not valid.
        /// </summary>
        internal static void SetValid (InputField field, GUIStyle style, bool valid, Color invalidColor)
        {
            var color = valid ? Color.white : invalidColor;
            if (field.targetGraphic.color != color) {
                field.targetGraphic.color = color;
                field.textComponent.color = style.normal.textColor * color;
            }
        }

        /// <summary>
        /// A combo box: a button showing the selected option, which opens the list of options
        /// over the window.
        /// </summary>
        internal static Button Combo (Transform parent, GUIStyle buttonStyle, GUIStyle optionsStyle, GUIStyle optionStyle,
            Func<IList<string>> options, Action<int> select)
        {
            var style = new GUIStyle (buttonStyle);
            style.alignment = TextAnchor.MiddleLeft;
            Button button = null;
            button = Button (parent, string.Empty, style, () => ComboList.Toggle (button, optionsStyle, optionStyle, options (), select));
            return button;
        }

        /// <summary>
        /// Enable or disable a control, which dims it as IMGUI does.
        /// </summary>
        internal static void SetEnabled (Selectable control, bool enabled)
        {
            if (control.interactable == enabled)
                return;
            control.interactable = enabled;
            var group = control.GetComponent<CanvasGroup> ();
            if (group == null)
                group = control.gameObject.AddComponent<CanvasGroup> ();
            group.alpha = enabled ? 1 : disabledAlpha;
        }
    }

    /// <summary>
    /// Gives a button's label the text color of its style's state, as IMGUI draws it.
    /// </summary>
    sealed class LabelColor : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        bool hovered;
        bool pressed;

        internal Text Label { get; set; }

        internal GUIStyle Style { get; set; }

        public void OnPointerEnter (PointerEventData eventData)
        {
            hovered = true;
            UpdateLabel ();
        }

        public void OnPointerExit (PointerEventData eventData)
        {
            hovered = false;
            UpdateLabel ();
        }

        public void OnPointerDown (PointerEventData eventData)
        {
            pressed = eventData.button == PointerEventData.InputButton.Left;
            UpdateLabel ();
        }

        public void OnPointerUp (PointerEventData eventData)
        {
            pressed = false;
            UpdateLabel ();
        }

        void UpdateLabel ()
        {
            if (Label == null || Style == null)
                return;
            var state = pressed && hovered ? Style.active : hovered ? Style.hover : Style.normal;
            Label.color = state.textColor;
        }
    }

    /// <summary>
    /// Raise a lock on the game's keyboard controls while a field has the focus, so that a
    /// key typed in it does not also fly the vessel.
    /// </summary>
    sealed class KeyboardLock : MonoBehaviour
    {
        bool locked;

        internal InputField Field { get; set; }

        string LockId {
            get { return "kRPC.Field." + GetInstanceID (); }
        }

        public void Update ()
        {
            var focused = Field != null && Field.isFocused;
            if (focused == locked)
                return;
            if (focused)
                InputLockManager.SetControlLock (ControlTypes.KEYBOARDINPUT, LockId);
            else
                InputLockManager.RemoveControlLock (LockId);
            locked = focused;
        }

        public void OnDisable ()
        {
            if (locked)
                InputLockManager.RemoveControlLock (LockId);
            locked = false;
        }
    }
}
