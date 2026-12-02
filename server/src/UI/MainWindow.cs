using System;
using System.Collections.Generic;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// The server window, drawn from its model in core.
    /// </summary>
    sealed class MainWindow : Window
    {
        /// <summary>
        /// The model, which lasts as long as the core, across scenes.
        /// </summary>
        public ServerWindow Model { private get; set; }

        public InfoWindow InfoWindow { private get; set; }

        public ProblemsWindow ProblemsWindow { private get; set; }

        bool Resized { get; set; }

        // Rows whose number changes outside the window, i.e. clients, server info and errors
        int rows;
        int previousRows;

        // The combo boxes of the settings form, by row id. They must be stable across frames
        readonly ComboIds comboIds = new ComboIds ();
        // The edit forms' drawing, by server id
        readonly Dictionary<Guid, EditServer> editServers = new Dictionary<Guid, EditServer> ();
        // Style settings
        internal readonly Color errorColor = new Color (ErrorColor.Red, ErrorColor.Green, ErrorColor.Blue);
        internal GUIStyle labelStyle, stretchyTextFieldStyle, buttonStyle, comboOptionsStyle, comboOptionStyle;
        GUIStyle stretchyLabelStyle, fixedLabelStyle, longTextFieldStyle, toggleStyle, expandStyle, separatorStyle, lightStyle,
            errorLabelStyle;
        // The styles whose font size follows the window's
        GUIStyle[] scaledStyles;
        GUIContent expandContent, collapseContent, disconnectClientContent;
        const float windowWidth = 310f;
        const float longTextFieldWidth = 80f;
        const float fixedLabelWidth = 160f;
        const float serverInfoLabelWidth = 110f;
        const float indentWidth = 15f;
        float scaledIndentWidth;

        protected override void Init ()
        {
            Title = Model.Title;

            Style.fixedWidth = windowWidth;

            var skin = Skin.DefaultSkin;

            labelStyle = new GUIStyle (skin.label);
            labelStyle.margin = new RectOffset (0, 0, 0, 0);

            stretchyLabelStyle = new GUIStyle (skin.label);
            stretchyLabelStyle.margin = new RectOffset (0, 0, 0, 0);
            stretchyLabelStyle.stretchWidth = true;

            // No vertical margin, as the text fields beside these labels have none
            fixedLabelStyle = new GUIStyle (skin.label);
            fixedLabelStyle.margin = new RectOffset (skin.label.margin.left, skin.label.margin.right, 0, 0);

            longTextFieldStyle = new GUIStyle (skin.textField);
            longTextFieldStyle.margin = new RectOffset (0, 0, 0, 0);

            stretchyTextFieldStyle = new GUIStyle (skin.textField);
            stretchyTextFieldStyle.margin = new RectOffset (0, 0, 0, 0);
            stretchyTextFieldStyle.stretchWidth = true;

            buttonStyle = new GUIStyle (skin.button);
            buttonStyle.margin = new RectOffset (0, 0, 0, 0);

            toggleStyle = new GUIStyle (skin.toggle);
            toggleStyle.margin = new RectOffset (0, 0, 0, 0);
            toggleStyle.stretchWidth = false;
            toggleStyle.contentOffset = new Vector2 (4, 0);

            expandStyle = new GUIStyle (skin.button);
            expandStyle.margin = new RectOffset (0, 0, 0, 0);
            expandStyle.padding = new RectOffset (0, 0, 0, 0);
            expandStyle.fixedWidth = 16;
            expandStyle.fixedHeight = 16;

            separatorStyle = GUILayoutExtensions.SectionSeparatorStyle ();

            lightStyle = GUILayoutExtensions.LightStyle ();

            errorLabelStyle = new GUIStyle (skin.label);
            errorLabelStyle.margin = new RectOffset (0, 0, 0, 0);
            errorLabelStyle.stretchWidth = true;
            errorLabelStyle.normal.textColor = errorColor;

            comboOptionsStyle = GUILayoutExtensions.ComboOptionsStyle ();
            comboOptionStyle = GUILayoutExtensions.ComboOptionStyle ();

            scaledStyles = new [] {
                labelStyle, stretchyLabelStyle, fixedLabelStyle, longTextFieldStyle, stretchyTextFieldStyle, buttonStyle,
                toggleStyle, separatorStyle, lightStyle, errorLabelStyle, comboOptionsStyle, comboOptionStyle
            };
            var icons = Icons.Instance;
            expandContent = new GUIContent (icons.ButtonExpand, "Expand");
            collapseContent = new GUIContent (icons.ButtonCollapse, "Collapse");
            disconnectClientContent = new GUIContent (icons.ButtonDisconnectClient, ClientRow.DisconnectText);

        }

        protected override void Draw (bool needRescale)
        {
            if (needRescale) {
                int scaledFontSize = Style.fontSize;
                scaledIndentWidth = indentWidth * GameSettings.UI_SCALE;
                Style.fixedWidth = windowWidth * GameSettings.UI_SCALE;

                foreach (var style in scaledStyles)
                    style.fontSize = scaledFontSize;
                fixedLabelStyle.fixedWidth = fixedLabelWidth * GameSettings.UI_SCALE;
                longTextFieldStyle.fixedWidth = longTextFieldWidth * GameSettings.UI_SCALE;
                GUILayoutExtensions.SetLightStyleSize (lightStyle, Style.lineHeight);
                Resized = true;
            }

            if (Resized)
            {
                ResetHeight ();
                Resized = false;
            }

            // Once per frame, which also keeps the rows the same between layout and repaint
            if (Event.current.type == EventType.Layout)
                Model.Update ();
            rows = 0;
            GUILayout.BeginVertical();
            var file = Model.File;
            if (file.SaveError != null)
                DrawError (file.SaveError);
            if (file.ReadError != null)
                DrawUnreadSettings ();
            else
                DrawServers ();
            GUILayout.EndVertical();

            // The window grows to fit its content, but only shrinks when its height is reset
            if (rows < previousRows)
                Resized = true;
            previousRows = rows;

            GUI.DragWindow ();
        }

        // In place of the servers while the settings file cannot be read
        void DrawUnreadSettings ()
        {
            var file = Model.File;
            var retrying = file.Retrying;
            if (retrying)
                GUILayout.Label (ServerWindow.RetryingText, labelStyle);
            else
                DrawError (file.ReadError);
            GUI.enabled = !retrying;
            GUILayout.BeginHorizontal ();
            var retry = GUILayout.Button (ServerWindow.RetryText, buttonStyle);
            var useDefaults = GUILayout.Button (ServerWindow.UseDefaultsText, buttonStyle);
            GUILayout.EndHorizontal ();
            GUI.enabled = true;
            if (!retry && !useDefaults)
                return;
            Resized = true;
            if (retry)
                Model.Retry ();
            else
                Model.UseDefaults ();
        }

        void DrawServers ()
        {
            GUI.enabled = Model.StartAllEnabled;
            if (GUILayout.Button (Model.StartAllText, buttonStyle)) {
                Resized = true;
                Model.StartOrStopAll ();
            }
            GUI.enabled = true;
            GUILayoutExtensions.Separator (separatorStyle);

            var serverRows = Model.Rows;
            for (var i = 0; i < serverRows.Count; i++) {
                DrawServer (serverRows [i]);
                GUILayoutExtensions.Separator (separatorStyle);
            }

            if (GUILayout.Button (ServerWindow.AddServerText, buttonStyle)) {
                Resized = true;
                Model.AddServer ();
            }
            GUILayoutExtensions.Separator (separatorStyle);

            DrawAdvancedSettings ();
            InfoWindow.Visible = GUILayout.Toggle (InfoWindow.Visible, ServerWindow.ShowInfoText, toggleStyle);
            if (ServicesChecker.Problems.Any)
                ProblemsWindow.Visible = GUILayout.Toggle (ProblemsWindow.Visible, ProblemsModel.ShowText, toggleStyle);
        }

        EditServer EditForm (ServerRow row)
        {
            EditServer form;
            if (!editServers.TryGetValue (row.Id, out form) || form.Edit != row.Edit) {
                form = new EditServer (this, row.Edit);
                editServers [row.Id] = form;
            }
            return form;
        }

        void DrawServer (ServerRow row)
        {
            var expanded = DrawServerHeader (row);
            if (expanded) {
                if (row.Editing)
                    EditForm (row).Draw ();
                else
                    DrawDetails (row);
            }

            GUILayout.BeginHorizontal ();
            GUI.enabled = row.StartStopEnabled;
            if (GUILayout.Button (row.StartStopText, buttonStyle)) {
                Resized = true;
                row.StartOrStop ();
            }
            GUI.enabled = row.EditSaveEnabled;
            if (GUILayout.Button (row.EditSaveText, buttonStyle)) {
                Resized = true;
                row.EditOrSave ();
            }
            if (row.Editing) {
                GUI.enabled = true;
                if (GUILayout.Button (ServerRow.CancelText, buttonStyle)) {
                    Resized = true;
                    row.Cancel ();
                }
            }
            GUI.enabled = row.RemoveEnabled;
            if (GUILayout.Button (ServerRow.RemoveText, buttonStyle)) {
                Resized = true;
                row.Remove ();
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal ();
            if (row.Status == ServerStatus.Unavailable)
                DrawError (row.UnavailableText);
            var errors = row.Errors;
            for (var i = 0; i < errors.Count; i++)
                DrawError (errors [i]);
        }

        // The header row of a server: the expand arrow, the activity light, the name and
        // the number of clients. Returns whether the server is expanded.
        bool DrawServerHeader (ServerRow row)
        {
            var expanded = row.Expanded;

            GUILayout.BeginHorizontal ();
            // Vertically center the expand/collapse arrow in the row. It is shorter than
            // the activity light and name, and would otherwise sit at the top. A fixed top
            // space keeps the column from grabbing the window's spare height and pushing
            // the arrow onto its own line
            GUILayout.BeginVertical (GUILayout.Width (20));
            GUILayout.Space (Mathf.Max (0f, (Style.lineHeight - 16f) / 2f));
            GUILayout.Label (expanded ? collapseContent : expandContent,
                expandStyle, GUILayout.MaxWidth (20), GUILayout.MaxHeight (20));
            GUILayout.EndVertical ();
            // An unavailable server shows the unlit lamp of a stopped one
            GUILayoutExtensions.Light (row.Status == ServerStatus.Running, lightStyle);
            if (!row.Editing)
                GUILayout.Label (row.Name, labelStyle);
            else
                EditForm (row).DrawName ();
            if (row.ClientsText != null) {
                GUILayout.FlexibleSpace ();
                GUILayout.Label (row.ClientsText, labelStyle);
            }
            GUILayout.EndHorizontal ();

            // Expand/collapse when the header row is clicked. Skipped while editing, where
            // the row holds the name text field.
            if (!row.Editing && Event.current.type == EventType.MouseDown &&
                GUILayoutUtility.GetLastRect ().Contains (Event.current.mousePosition)) {
                row.Expanded = !expanded;
                expanded = !expanded;
                Resized = true;
                Event.current.Use ();
            }
            return expanded;
        }

        void DrawDetails (ServerRow row)
        {
            var details = row.Details;
            for (var i = 0; i < details.Count; i++)
                DrawServerInfoRow (details [i].Key ?? string.Empty, details [i].Value);
            if (row.ListsClients)
                DrawClients (row);
        }

        internal void DrawError (string error)
        {
            GUILayout.Label (error, errorLabelStyle);
            rows++;
        }

        // Draw a name/value row with an aligned name column, for the server details
        // "table". Matches the style of the info window.
        void DrawServerInfoRow (string name, string value)
        {
            rows++;
            GUILayout.BeginHorizontal ();
            GUILayout.Label (name, labelStyle, GUILayout.Width (serverInfoLabelWidth * GameSettings.UI_SCALE));
            GUILayout.Label (value, stretchyLabelStyle);
            GUILayout.EndHorizontal ();
        }

        void DrawClients (ServerRow row)
        {
            if (row.Clients.Count == 0) {
                GUILayout.BeginHorizontal ();
                GUILayout.Label (row.NoClients, labelStyle);
                GUILayout.EndHorizontal ();
                return;
            }
            var clients = row.Clients;
            for (var i = 0; i < clients.Count; i++) {
                var client = clients [i];
                rows++;
                GUILayout.BeginHorizontal ();
                GUILayoutExtensions.Light (client.Active, lightStyle);
                GUILayout.Label (client.Description, stretchyLabelStyle);
                if (GUILayout.Button (disconnectClientContent,
                        buttonStyle, GUILayout.MaxWidth (20), GUILayout.MaxHeight (20)))
                    client.Disconnect ();
                GUILayout.EndHorizontal ();
            }
        }

        void DrawAdvancedSettings ()
        {
            var expanded = GUILayout.Toggle (Model.AdvancedExpanded, ServerWindow.AdvancedText, toggleStyle);
            if (expanded != Model.AdvancedExpanded) {
                Model.AdvancedExpanded = expanded;
                Resized = true;
            }
            if (!expanded)
                return;
            var settingRows = Model.Settings.Rows;
            for (var i = 0; i < settingRows.Count; i++) {
                var row = settingRows [i];
                GUI.enabled = row.Enabled;
                // A row of the advanced settings, indented under their toggle
                GUILayout.BeginHorizontal ();
                GUILayout.Space (scaledIndentWidth);
                switch (row.Kind) {
                case SettingsForm.Kind.Toggle:
                    row.Value = GUILayout.Toggle (row.Value, row.Label, toggleStyle);
                    break;
                case SettingsForm.Kind.Choice:
                    GUILayout.Label (row.Label, fixedLabelStyle);
                    var selected = row.Selected;
                    var chosen = GUILayoutExtensions.ComboBox (comboIds [row.Id], selected, row.Options,
                        buttonStyle, comboOptionsStyle, comboOptionStyle);
                    if (chosen != selected)
                        row.Selected = chosen;
                    break;
                default:
                    GUILayout.Label (row.Label, fixedLabelStyle);
                    row.Text = Utils.Text.Digits (GUILayoutExtensions.ValidatedTextField (
                        row.Text, row.MaxLength, longTextFieldStyle, row.ErrorText == null, errorColor));
                    GUILayout.Label (row.Unit, labelStyle);
                    break;
                }
                GUILayout.EndHorizontal ();
                GUI.enabled = true;
                if (row.ErrorText != null)
                    DrawError (row.ErrorText);
            }
        }

    }
}
