using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// The server window, drawn from its model in core: starts and stops the servers, edits
    /// them, lists their clients, and opens the other kRPC windows.
    /// </summary>
    sealed class MainWindow : Window
    {
        // The height of the clock at the top left of the screen, before its scale. The space
        // center's clock is the tallest
        const float clockHeight = 62f;
        // The space between the sections of the window, and between the servers
        const float sectionGap = 4f;
        // The width of the names of a server's details
        const float detailNameWidth = 110f;
        // The width of the arrow that expands a server, and of the button that disconnects a client
        const float iconSize = 16f;
        // The space before a light
        const float lightMargin = 4f;
        // The indent of an expanded server's details and buttons, half the width of its arrow
        const float bodyIndent = iconSize / 2;

        /// <summary>
        /// The model, which lasts as long as the core, across scenes.
        /// </summary>
        public ServerWindow Model { private get; set; }

        public IWindow SettingsWindow { private get; set; }

        public IWindow InfoWindow { private get; set; }

        public IWindow ProblemsWindow { private get; set; }

        Form form;
        GUIStyle valueStyle;
        Section saveError, body;
        // The list of servers, while the settings file is read
        Transform list;
        // The space that sets the window's buttons apart from those of an expanded last server
        GameObject lastGap;
        readonly Dictionary<Guid, ServerBlock> blocks = new Dictionary<Guid, ServerBlock> ();
        readonly List<ServerBlock> order = new List<ServerBlock> ();
        // The ids of the servers, and of the blocks to remove, kept between frames
        readonly HashSet<Guid> current = new HashSet<Guid> ();
        readonly List<Guid> removed = new List<Guid> ();

        // The server being dragged to a new place in the list, the gap left where it drops,
        // the slot of the gap, and the offset of the mouse from the top of the server's header
        ServerBlock dragged;
        GameObject gap;
        int dropAt;
        float grabOffset;
        // Where the mouse last was in the drag, and the camera of its screen position
        Vector2 dragMouse;
        Camera dragCamera;

        /// <summary>
        /// A server's rows: its header, its details or edit form, and its errors.
        /// </summary>
        sealed class ServerBlock
        {
            public ServerRow Row;
            public GameObject Root;
            public RectTransform Header;
            public Image Background;
            public Section Body;
            public Section Errors;
            public GameObject Space;
            public readonly Bindings Bindings = new Bindings ();
        }

        protected override void Build ()
        {
            Title = Model.Title;
            form = new Form ();
            valueStyle = new GUIStyle (form.LabelStyle);
            valueStyle.stretchWidth = true;
            saveError = new Section (Content, "save error");
            body = new Section (Content, "body");
        }

        // At the top left of the screen, below the clock of the flight scene
        protected override Vector2? DefaultPosition (Vector2 size)
        {
            var scale = GameSettings.UI_SCALE;
            return new Vector2 (Gap * scale, (clockHeight * GameSettings.UI_SCALE_TIME + Gap) * scale);
        }

        protected override void Refresh ()
        {
            Model.Update ();
            var file = Model.File;
            saveError.Update ("error", (parent, bindings) => form.Error (parent, bindings, () => Model.File.SaveError));
            if (file.ReadError != null) {
                body.Update (file.Retrying ? "retrying" : "unread", BuildUnreadSettings);
                list = null;
            } else {
                body.Update ("servers", BuildServers);
                UpdateServers ();
            }
        }

        // In place of the servers while the settings file cannot be read
        void BuildUnreadSettings (Transform parent, Bindings bindings)
        {
            var file = Model.File;
            if (file.Retrying)
                Controls.Label (parent, ServerWindow.RetryingText, form.LabelStyle);
            else
                form.Error (parent, bindings, () => Model.File.ReadError);
            var buttons = Controls.Row (parent, "buttons").transform;
            var retry = Controls.Button (buttons, ServerWindow.RetryText, form.ButtonStyle, Model.Retry);
            var useDefaults = Controls.Button (buttons, ServerWindow.UseDefaultsText, form.ButtonStyle, Model.UseDefaults);
            bindings.Enabled (retry, () => !Model.File.Retrying);
            bindings.Enabled (useDefaults, () => !Model.File.Retrying);
            Controls.FlexibleSpace (buttons);
        }

        void BuildServers (Transform parent, Bindings bindings)
        {
            blocks.Clear ();
            list = Controls.Column (parent, "servers").transform;
            lastGap = Controls.Space (parent, form.LabelStyle.lineHeight / 2);

            var addRow = Controls.Row (parent, "add").transform;
            Controls.Button (addRow, ServerWindow.AddServerText, form.ButtonStyle, Model.AddServer);
            var startAll = Controls.Button (addRow, string.Empty, form.ButtonStyle, Model.StartOrStopAll);
            bindings.Text (startAll.GetComponentInChildren<Text> (), () => Model.StartAllText);
            bindings.Enabled (startAll, () => Model.StartAllEnabled);
            Controls.FlexibleSpace (addRow);
            Controls.Space (parent, sectionGap);

            var buttons = Controls.Row (parent, "buttons").transform;
            Controls.Button (buttons, ServerWindow.SettingsText, form.ButtonStyle, () => Toggle (SettingsWindow));
            Controls.Button (buttons, ServerWindow.InfoText, form.ButtonStyle, () => Toggle (InfoWindow));
            var problems = Controls.Button (buttons, ProblemsModel.ToggleText, form.ButtonStyle, () => Toggle (ProblemsWindow));
            bindings.Shown (problems.gameObject, () => ServicesChecker.Problems.Any);
            Controls.FlexibleSpace (buttons);
        }

        static void Toggle (IWindow window)
        {
            window.Visible = !window.Visible;
        }

        // Keep a block for each server, in the order of the servers
        void UpdateServers ()
        {
            var rows = Model.Rows;
            if (dragged != null && !blocks.ContainsValue (dragged))
                EndDrag (false);
            order.Clear ();
            current.Clear ();
            for (var i = 0; i < rows.Count; i++) {
                var row = rows [i];
                current.Add (row.Id);
                ServerBlock block;
                if (!blocks.TryGetValue (row.Id, out block)) {
                    block = BuildServer (row);
                    blocks [row.Id] = block;
                }
                block.Row = row;
                order.Add (block);
            }
            removed.Clear ();
            foreach (var entry in blocks) {
                if (!current.Contains (entry.Key)) {
                    Destroy (entry.Value.Root);
                    removed.Add (entry.Key);
                }
            }
            foreach (var id in removed)
                blocks.Remove (id);

            // The servers in order, with the dragged one's gap in its slot
            var slot = 0;
            for (var i = 0; i < order.Count; i++) {
                if (order [i] == dragged)
                    continue;
                if (dragged != null && slot == dropAt)
                    gap.transform.SetSiblingIndex (slot++);
                order [i].Root.transform.SetSiblingIndex (slot++);
            }
            if (dragged != null && slot == dropAt)
                gap.transform.SetSiblingIndex (slot);

            for (var i = 0; i < order.Count; i++)
                UpdateServer (order [i]);
            if (dragged != null)
                Drag ();
            var last = LastShown ();
            var expanded = last != null && last.Row.Expanded;
            if (lastGap.activeSelf != expanded)
                lastGap.SetActive (expanded);
        }

        // The last server shown in the list, or null when the dragged server's gap is last
        ServerBlock LastShown ()
        {
            if (dragged != null && dropAt == order.Count - 1)
                return null;
            for (var i = order.Count - 1; i >= 0; i--) {
                if (order [i] != dragged)
                    return order [i];
            }
            return null;
        }

        ServerBlock BuildServer (ServerRow row)
        {
            var block = new ServerBlock ();
            block.Row = row;
            block.Root = Controls.Column (list, "server");
            block.Background = block.Root.AddComponent<Image> ();
            block.Background.sprite = Skin.Sprite (Skin.WindowBackground, new RectOffset (1, 1, 1, 1));
            block.Background.type = Image.Type.Sliced;
            block.Background.enabled = false;

            var header = Controls.Row (block.Root.transform, "header");
            block.Header = header.GetComponent<RectTransform> ();
            // Takes the clicks and drags across the whole header
            header.AddComponent<Image> ().color = Color.clear;
            header.AddComponent<HeaderInput> ().Init (this, block);
            var lineHeight = form.LabelStyle.CalcSize (new GUIContent (" ")).y;
            var arrow = Controls.Icon (header.transform, Icons.Instance.ButtonExpand, iconSize, lineHeight);
            Controls.Space (header.transform, lightMargin);
            var light = Controls.Light (header.transform, form.LabelStyle.lineHeight);
            var name = Controls.Label (header.transform, string.Empty, form.LabelStyle);
            Controls.FlexibleSpace (header.transform);
            var clients = Controls.Label (header.transform, string.Empty, form.LabelStyle);
            var bindings = block.Bindings;
            bindings.Add (() => {
                var icon = block.Row.Expanded ? Icons.Instance.ButtonCollapse : Icons.Instance.ButtonExpand;
                if (arrow.texture != icon)
                    arrow.texture = icon;
                // An unavailable server shows the unlit lamp of a stopped one
                Controls.SetLight (light, block.Row.Status == ServerStatus.Running);
            });
            bindings.Text (name, () => block.Row.Name);
            bindings.Shown (Controls.Outer (clients.transform.parent.gameObject), () => block.Row.ClientsText != null);
            bindings.Text (clients, () => block.Row.ClientsText);

            block.Body = new Section (block.Root.transform, "body");
            block.Body.Root.GetComponent<VerticalLayoutGroup> ().padding.left = (int)bodyIndent;
            block.Errors = new Section (block.Root.transform, "errors");
            block.Space = Controls.Space (block.Root.transform, sectionGap);
            return block;
        }

        void UpdateServer (ServerBlock block)
        {
            var row = block.Row;
            block.Bindings.Update ();
            block.Body.Update (BodyKey (row), (parent, bindings) => BuildBody (parent, bindings, block));
            var errors = row.Status == ServerStatus.Unavailable ? row.UnavailableText : string.Empty;
            errors += "|" + string.Join ("|", row.Errors);
            block.Errors.Update (errors, (parent, bindings) => {
                if (block.Row.Status == ServerStatus.Unavailable)
                    form.Error (parent, block.Row.UnavailableText);
                var rowErrors = block.Row.Errors;
                for (var i = 0; i < rowErrors.Count; i++)
                    form.Error (parent, rowErrors [i]);
            });
        }

        // The structure of a server's body, which is built again when it changes
        static string BodyKey (ServerRow row)
        {
            if (!row.Expanded)
                return string.Empty;
            if (row.Editing)
                return EditServer.Key (row.Edit) + " " + RuntimeHelpers.GetHashCode (row.Edit);
            return "details " + row.Details.Count + " " + (row.ListsClients ? row.Clients.Count : -1);
        }

        void BuildBody (Transform parent, Bindings bindings, ServerBlock block)
        {
            var row = block.Row;
            if (!row.Expanded)
                return;
            if (row.Editing)
                EditServer.Build (parent, bindings, form, row.Edit, ContentWidth - bodyIndent);
            else
                BuildDetails (parent, bindings, block);

            var buttons = Controls.Row (parent, "buttons").transform;
            var startStop = Controls.Button (buttons, string.Empty, form.ButtonStyle, () => block.Row.StartOrStop ());
            bindings.Text (startStop.GetComponentInChildren<Text> (), () => block.Row.StartStopText);
            bindings.Enabled (startStop, () => block.Row.StartStopEnabled);
            var editSave = Controls.Button (buttons, string.Empty, form.ButtonStyle, () => block.Row.EditOrSave ());
            bindings.Text (editSave.GetComponentInChildren<Text> (), () => block.Row.EditSaveText);
            bindings.Enabled (editSave, () => block.Row.EditSaveEnabled);
            if (row.Editing)
                Controls.Button (buttons, ServerRow.CancelText, form.ButtonStyle, () => block.Row.Cancel ());
            var remove = Controls.Button (buttons, ServerRow.RemoveText, form.ButtonStyle, () => block.Row.Remove ());
            bindings.Enabled (remove, () => block.Row.RemoveEnabled);
            Controls.FlexibleSpace (buttons);
        }

        void BuildDetails (Transform parent, Bindings bindings, ServerBlock block)
        {
            var nameStyle = new GUIStyle (form.LabelStyle);
            nameStyle.fixedWidth = detailNameWidth;
            nameStyle.stretchWidth = false;
            var details = block.Row.Details;
            for (var i = 0; i < details.Count; i++) {
                var index = i;
                var line = Controls.Row (parent, "detail").transform;
                Controls.Label (line, details [i].Key ?? string.Empty, nameStyle);
                bindings.Text (Controls.Label (line, string.Empty, valueStyle), () => block.Row.Details [index].Value);
            }
            if (!block.Row.ListsClients)
                return;
            var clients = block.Row.Clients;
            if (clients.Count == 0) {
                bindings.Text (Controls.Label (parent, string.Empty, form.LabelStyle), () => block.Row.NoClients);
                return;
            }
            for (var i = 0; i < clients.Count; i++) {
                var index = i;
                var line = Controls.Row (parent, "client").transform;
                var light = Controls.Light (line, form.LabelStyle.lineHeight);
                bindings.Add (() => Controls.SetLight (light, block.Row.Clients [index].Active));
                bindings.Text (Controls.Label (line, string.Empty, valueStyle), () => block.Row.Clients [index].Description);
                // The window's close button
                Controls.IconButton (line, Icons.Instance.ButtonCloseWindow, Skin.DefaultSkin.button, iconSize,
                    () => block.Row.Clients [index].Disconnect ());
            }
        }

        // A server's header is dragged to move the server in the list. The header follows
        // the mouse over the list, and a gap shows where it drops
        void BeginDrag (ServerBlock block, PointerEventData eventData)
        {
            if (list == null)
                return;
            dragged = block;
            dropAt = order.IndexOf (block);
            var listRect = (RectTransform)list;
            Vector2 mouse;
            RectTransformUtility.ScreenPointToLocalPointInRectangle (listRect, eventData.position, eventData.pressEventCamera, out mouse);
            grabOffset = HeaderTop (block, listRect) - mouse.y;

            gap = Controls.Object (list, "gap");
            var element = gap.AddComponent<LayoutElement> ();
            element.minHeight = block.Header.rect.height;
            element.preferredHeight = block.Header.rect.height;

            block.Body.Root.SetActive (false);
            block.Errors.Root.SetActive (false);
            block.Space.SetActive (false);
            block.Background.enabled = true;
            block.Root.AddComponent<LayoutElement> ().ignoreLayout = true;
            var rect = block.Root.GetComponent<RectTransform> ();
            rect.anchorMin = new Vector2 (0, 1);
            rect.anchorMax = new Vector2 (0, 1);
            rect.pivot = new Vector2 (0, 1);
            rect.sizeDelta = new Vector2 (listRect.rect.width, block.Header.rect.height);
            block.Root.transform.SetAsLastSibling ();
            MoveDrag (eventData);
        }

        void MoveDrag (PointerEventData eventData)
        {
            dragMouse = eventData.position;
            dragCamera = eventData.pressEventCamera;
        }

        // The top of a server's header, in the list's coordinates
        static float HeaderTop (ServerBlock block, RectTransform listRect)
        {
            var corners = new Vector3 [4];
            block.Header.GetWorldCorners (corners);
            return listRect.InverseTransformPoint (corners [1]).y;
        }

        // Follow the mouse, kept in the list, and find the slot the server drops in: after
        // each other server whose middle is above the middle of the dragged header
        void Drag ()
        {
            var listRect = (RectTransform)list;
            Vector2 mouse;
            RectTransformUtility.ScreenPointToLocalPointInRectangle (listRect, dragMouse, dragCamera, out mouse);
            var height = dragged.Header.rect.height;
            var fromTop = listRect.rect.yMax - (mouse.y + grabOffset);
            fromTop = Mathf.Clamp (fromTop, 0, Mathf.Max (0, listRect.rect.height - height));
            var rect = dragged.Root.GetComponent<RectTransform> ();
            rect.anchoredPosition = new Vector2 (0, -fromTop);
            rect.sizeDelta = new Vector2 (listRect.rect.width, height);

            var middle = listRect.rect.yMax - fromTop - height / 2;
            var slot = 0;
            var corners = new Vector3 [4];
            for (var i = 0; i < order.Count; i++) {
                if (order [i] == dragged)
                    continue;
                order [i].Root.GetComponent<RectTransform> ().GetWorldCorners (corners);
                var center = (listRect.InverseTransformPoint (corners [0]).y + listRect.InverseTransformPoint (corners [1]).y) / 2;
                if (center > middle)
                    slot++;
            }
            dropAt = slot;
        }

        void EndDrag (bool drop)
        {
            var block = dragged;
            dragged = null;
            if (gap != null)
                Destroy (gap);
            gap = null;
            if (block == null || block.Root == null)
                return;
            Destroy (block.Root.GetComponent<LayoutElement> ());
            block.Background.enabled = false;
            block.Body.Root.SetActive (true);
            block.Errors.Root.SetActive (true);
            block.Space.SetActive (true);
            var from = order.IndexOf (block);
            if (drop && from >= 0)
                Model.MoveServer (from, dropAt);
        }

        /// <summary>
        /// Expands or collapses a server on a click of its header, and moves it in the list
        /// on a drag.
        /// </summary>
        sealed class HeaderInput : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            MainWindow window;
            ServerBlock block;
            bool dragging;

            internal void Init (MainWindow window, ServerBlock block)
            {
                this.window = window;
                this.block = block;
            }

            // The release that ends a drag also clicks, before the drag ends
            public void OnPointerClick (PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
                    block.Row.Expanded = !block.Row.Expanded;
            }

            public void OnBeginDrag (PointerEventData eventData)
            {
                dragging = eventData.button == PointerEventData.InputButton.Left;
                if (dragging)
                    window.BeginDrag (block, eventData);
            }

            public void OnDrag (PointerEventData eventData)
            {
                if (dragging)
                    window.MoveDrag (eventData);
            }

            public void OnEndDrag (PointerEventData eventData)
            {
                if (dragging)
                    window.EndDrag (true);
                dragging = false;
            }
        }
    }
}
