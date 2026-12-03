using System;
using System.Collections.Generic;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KRPC.Server;
using KRPC.UI;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The kRPC window, drawn from its model in core: starts and stops the servers, edits
    /// them, lists their clients, and opens the other kRPC windows.
    /// </summary>
    sealed class MainWindow : ConsoleWindow
    {
        // The default layout of the game's Altitude gauge, in Content/Core/Gauges.xml. The
        // anchor is a fraction of the screen, and the offset and size fractions of its height
        static readonly float2 AltitudeAnchor = new float2 (0.5f, 0.01f);
        static readonly float2 AltitudePivot = new float2 (0.5f, 0);
        static readonly float2 AltitudeOffset = new float2 (0, 0.017778f);
        static readonly float2 AltitudeSize = new float2 (0.177778f, 0.028444f);

        readonly ServerWindow model;
        readonly Addon addon;

        // A server is reordered by dragging its header. The row pressed, and whether the mouse
        // has moved far enough since to drag it
        int pressed = -1;
        bool dragging;
        // The offset of the mouse from the top of the header it pressed
        float grabOffset;
        // The slot the dragged server drops in
        int dropAt;
        // The top and bottom of each server's rows, the height of its header, and the top and
        // bottom of the list, in screen coordinates, when last drawn
        readonly List<float2> blocks = new List<float2> ();
        readonly List<float> headers = new List<float> ();
        float2 list;

        public MainWindow (Addon addon, Core core, ServerWindow model)
            : base (model.Title, new float2 (DefaultWidth, 520), core.Configuration.MainWindowVisible,
                core.Configuration.MainWindowPosition)
        {
            this.addon = addon;
            this.model = model;
        }

        // Right of the Altitude gauge where the game places it by default, whose size follows
        // the HUD scale. The gap is the margin of the HUD from the top of the screen
        protected override float2? DefaultPosition (float2 size)
        {
            var viewport = ImGui.GetMainViewport ();
            var screen = viewport.Size;
            var altitude = AltitudeSize * screen.Y * GameSettings.GetGaugeScale ();
            var min = AltitudeAnchor * screen + AltitudeOffset * screen.Y - AltitudePivot * altitude;
            return viewport.Pos + new float2 (min.X + altitude.X + AltitudeOffset.Y * screen.Y, min.Y);
        }

        protected override void DrawWindow (IViewport viewport)
        {
            model.Update ();
            var file = model.File;
            if (file.SaveError != null)
                DrawError (file.SaveError);
            if (file.ReadError != null) {
                DrawUnreadSettings ();
                return;
            }
            DrawServerList ();
            // Sets the window's buttons apart from those of an expanded last server
            if (LastExpanded ())
                ImGui.Dummy (new float2 (0, ImGui.GetTextLineHeight () / 2));
            if (ConsoleWidgets.Button (ServerWindow.AddServerText))
                model.AddServer ();
            ImGui.SameLine ();
            DrawStartServer ();
            if (ConsoleWidgets.Button (ServerWindow.SettingsText))
                addon.SettingsWindow.Toggle ();
            ImGui.SameLine ();
            if (ConsoleWidgets.Button (ServerWindow.InfoText))
                addon.InfoWindow.Toggle ();
            if (addon.Problems.Any) {
                ImGui.SameLine ();
                if (ConsoleWidgets.Button (ProblemsModel.ToggleText))
                    addon.ProblemsWindow.Toggle ();
            }
        }

        // In place of the servers while the settings file cannot be read
        void DrawUnreadSettings ()
        {
            var file = model.File;
            var retrying = file.Retrying;
            if (retrying)
                ImGui.TextWrapped (ServerWindow.RetryingText);
            else
                DrawError (file.ReadError);
            ImGui.BeginDisabled (retrying);
            var retry = ConsoleWidgets.Button (ServerWindow.RetryText);
            ImGui.SameLine ();
            var useDefaults = ConsoleWidgets.Button (ServerWindow.UseDefaultsText);
            ImGui.EndDisabled ();
            if (retry)
                model.Retry ();
            else if (useDefaults)
                model.UseDefaults ();
        }

        void DrawStartServer ()
        {
            var label = model.StartAllText;
            ImGui.BeginDisabled (!model.StartAllEnabled);
            if (model.AnyRunning ? ConsoleWidgets.DangerButton (label) : ConsoleWidgets.PositiveButton (label))
                model.StartOrStopAll ();
            ImGui.EndDisabled ();
        }

        // The servers. A dragged server leaves a gap where it would drop, and its header
        // follows the mouse
        void DrawServerList ()
        {
            var rows = model.Rows;
            while (blocks.Count < rows.Count) {
                blocks.Add (new float2 ());
                headers.Add (0);
            }
            UpdateDrag ();
            var top = ImGui.GetCursorScreenPos ().Y;
            for (var slot = 0; slot < rows.Count; slot++) {
                var i = RowAt (slot);
                if (dragging && i == pressed) {
                    ImGui.Dummy (new float2 (ImGui.GetContentRegionAvail ().X, headers [i]));
                } else {
                    var blockTop = ImGui.GetCursorScreenPos ().Y;
                    DrawServer (rows [i], i);
                    blocks [i] = new float2 (blockTop, ImGui.GetCursorScreenPos ().Y);
                }
            }
            list = new float2 (top, ImGui.GetCursorScreenPos ().Y);
            if (dragging)
                DrawDragged (rows [pressed]);
        }

        void UpdateDrag ()
        {
            if (pressed < 0)
                return;
            if (pressed >= model.Rows.Count) {
                pressed = -1;
                dragging = false;
                return;
            }
            if (!ImGui.IsMouseDown (ImGuiMouseButton.Left)) {
                if (dragging)
                    model.MoveServer (pressed, dropAt);
                pressed = -1;
                dragging = false;
                return;
            }
            if (!dragging && ImGui.IsMouseDragging (ImGuiMouseButton.Left)) {
                dragging = true;
                dropAt = pressed;
            }
            if (dragging)
                dropAt = DropAt ();
        }

        // Whether the last server in the list is expanded, and not being dragged
        bool LastExpanded ()
        {
            var rows = model.Rows;
            if (rows.Count == 0)
                return false;
            var last = RowAt (rows.Count - 1);
            return rows [last].Expanded && !(dragging && last == pressed);
        }

        // The row drawn in a slot of the list, which moves the dragged row to where it drops
        int RowAt (int slot)
        {
            if (!dragging)
                return slot;
            if (slot == dropAt)
                return pressed;
            var other = slot < dropAt ? slot : slot - 1;
            return other < pressed ? other : other + 1;
        }

        // The top of the dragged header, kept in the list
        float DraggedTop ()
        {
            var y = ImGui.GetMousePos ().Y - grabOffset;
            return Math.Clamp (y, list.X, Math.Max (list.X, list.Y - headers [pressed]));
        }

        // The slot of the dragged row: after each other row whose middle is above the middle
        // of the dragged header
        int DropAt ()
        {
            var middle = DraggedTop () + headers [pressed] / 2;
            var slot = 0;
            for (var i = 0; i < model.Rows.Count; i++) {
                if (i != pressed && (blocks [i].X + blocks [i].Y) / 2 < middle)
                    slot++;
            }
            return slot;
        }

        // The dragged header, over the list. A header takes a click only when pressed, so this
        // one ignores the mouse that is down from the press that started the drag
        void DrawDragged (ServerRow row)
        {
            var cursor = ImGui.GetCursorScreenPos ();
            var min = new float2 (cursor.X, DraggedTop ());
            var max = min + new float2 (ImGui.GetContentRegionAvail ().X, headers [pressed]);
            var drawList = ImGui.GetWindowDrawList ();
            drawList.AddRectFilled (min, max, ConsoleStyle.ApplyAlpha (ConsoleStyle.PanelU32));
            ImGui.SetCursorScreenPos (min);
            ImGui.PushID ("dragged");
            DrawServerHeader (row, -1);
            ImGui.PopID ();
            drawList.AddRect (min, max, ConsoleStyle.ApplyAlpha (ConsoleStyle.FrameU32), 0, ImDrawFlags.None,
                ConsoleStyle.WindowBorderThicknessPx);
            ImGui.SetCursorScreenPos (cursor);
        }

        void DrawServer (ServerRow row, int index)
        {
            ImGui.PushID (index);
            if (DrawServerHeader (row, index)) {
                // Half the width of the header's arrow
                var indent = ImGui.GetFontSize () / 2;
                ImGui.Indent (indent);
                if (row.Editing)
                    DrawEdit (row.Edit);
                else
                    DrawDetails (row);
                DrawServerButtons (row);
                ImGui.Unindent (indent);
            }
            if (row.Status == ServerStatus.Unavailable)
                DrawError (row.UnavailableText);
            var errors = row.Errors;
            for (var i = 0; i < errors.Count; i++)
                DrawError (errors [i]);
            ImGui.PopID ();
        }

        static void DrawServerButtons (ServerRow row)
        {
            ImGui.BeginDisabled (!row.StartStopEnabled);
            var label = row.StartStopText;
            if (row.Status == ServerStatus.Running ? ConsoleWidgets.DangerButton (label) : ConsoleWidgets.PositiveButton (label))
                row.StartOrStop ();
            ImGui.EndDisabled ();
            ImGui.SameLine ();
            ImGui.BeginDisabled (!row.EditSaveEnabled);
            if (ConsoleWidgets.Button (row.EditSaveText))
                row.EditOrSave ();
            ImGui.EndDisabled ();
            if (row.Editing) {
                ImGui.SameLine ();
                if (ConsoleWidgets.Button (ServerRow.CancelText))
                    row.Cancel ();
            }
            ImGui.SameLine ();
            ImGui.BeginDisabled (!row.RemoveEnabled);
            if (ConsoleWidgets.DangerButton (ServerRow.RemoveText))
                row.Remove ();
            ImGui.EndDisabled ();
        }

        // The header colors of the game's sequence rows: a raised panel, washed with 6% white
        // under the mouse
        static readonly float4 headerHovered = ConsoleStyle.PanelRaised + (new float4 (1) - ConsoleStyle.PanelRaised) * 0.06f;

        // The collapsing header of a server, with its status and number of clients at the
        // right. A press on it may start a drag, for a row index other than -1. Returns
        // whether the server is expanded.
        bool DrawServerHeader (ServerRow row, int index)
        {
            ImGui.SetNextItemOpen (row.Expanded);
            // The model sets the open state each frame, so a header renamed by a save keeps it
            ImGui.PushStyleColor (ImGuiCol.Header, ConsoleStyle.PanelRaised);
            ImGui.PushStyleColor (ImGuiCol.HeaderHovered, headerHovered);
            ImGui.PushStyleColor (ImGuiCol.HeaderActive, headerHovered);
            var expanded = ImGui.CollapsingHeader (row.Name ?? string.Empty);
            ImGui.PopStyleColor (3);
            if (index >= 0) {
                row.Expanded = expanded;
                headers [index] = ImGui.GetItemRectSize ().Y;
                if (ImGui.IsItemActivated ()) {
                    pressed = index;
                    grabOffset = ImGui.GetMousePos ().Y - ImGui.GetItemRectMin ().Y;
                }
            }
            string status;
            float4 color;
            switch (row.Status) {
            case ServerStatus.Running:
                status = "ONLINE";
                color = ConsoleStyle.Positive;
                break;
            case ServerStatus.Stopped:
                status = "OFFLINE";
                color = ConsoleStyle.TextMuted;
                break;
            default:
                status = "ERROR";
                color = ErrorColor;
                break;
            }
            var statusWidth = ImGui.CalcTextSize ("OFFLINE").X;
            if (row.ClientsText != null) {
                ImGui.SameLine (ImGui.GetContentRegionAvail ().X - statusWidth - ImGui.CalcTextSize (row.ClientsText).X -
                    ImGui.CalcTextSize ("  ").X);
                ImGui.TextColored (ConsoleStyle.TextMuted, row.ClientsText);
            }
            ImGui.SameLine (ImGui.GetContentRegionAvail ().X - statusWidth);
            ImGui.TextColored (color, status);
            return row.Expanded;
        }

        static void DrawDetails (ServerRow row)
        {
            var details = row.Details;
            for (var i = 0; i < details.Count; i++) {
                var detail = details [i];
                if (detail.Key != null)
                    ConsoleWidgets.Readout (detail.Key, detail.Value);
                else
                    ConsoleWidgets.ValueText (detail.Value);
            }
            if (!row.ListsClients)
                return;
            if (row.Clients.Count == 0) {
                ImGui.TextDisabled (row.NoClients);
                return;
            }
            var clients = row.Clients;
            for (var i = 0; i < clients.Count; i++) {
                var client = clients [i];
                ImGui.PushID (i);
                ImGui.AlignTextToFramePadding ();
                ImGui.TextColored (client.Active ? ConsoleStyle.Positive : ConsoleStyle.TextPrimary, client.Description);
                ImGui.SameLine (ImGui.GetContentRegionAvail ().X - ConsoleStyle.CloseButtonSizePx + ImGui.GetCursorPosX ());
                if (DisconnectButton ())
                    client.Disconnect ();
                ImGui.PopID ();
            }
        }

        // A button drawn as the game's close button, whose border and cross turn red when
        // hovered. Centered on the row
        static bool DisconnectButton ()
        {
            var size = ConsoleStyle.CloseButtonSizePx;
            var cursor = ImGui.GetCursorScreenPos ();
            var min = new float2 (cursor.X, cursor.Y + (ConsoleStyle.FrameHeightPx - size) * 0.5f);
            var max = min + new float2 (size, size);
            ImGui.SetCursorScreenPos (min);
            var clicked = ImGui.InvisibleButton ("##disconnect", new float2 (size, size));
            var hovered = ImGui.IsItemHovered ();
            var drawList = ImGui.GetWindowDrawList ();
            drawList.AddRect (min, max, ConsoleStyle.ApplyAlpha (hovered ? ConsoleStyle.DangerU32 : ConsoleStyle.FrameU32),
                ConsoleStyle.FrameRoundingPx, ImDrawFlags.None, ConsoleStyle.WindowBorderThicknessPx);
            ConsoleStyle.PushLabelFont ();
            var cross = ImGui.CalcTextSize ("X");
            drawList.AddText (min + (new float2 (size, size) - cross) * 0.5f,
                ConsoleStyle.ApplyAlpha (hovered ? ConsoleStyle.DangerU32 : ConsoleStyle.TextMutedU32), "X");
            ConsoleStyle.PopFont ();
            ConsoleWidgets.ItemTooltip (ClientRow.DisconnectText);
            return clicked;
        }

        // The edit form, in place of the details
        static void DrawEdit (ServerEdit edit)
        {
            var settings = edit.Protocol.Settings;
            var widths = new FormWidths ();
            widths.FitLabel (ServerEdit.NameLabel);
            widths.FitCombo (ServerEdit.ProtocolLabel, Configuration.ProtocolNames);
            for (var i = 0; i < settings.Count; i++) {
                var setting = settings [i];
                switch (setting.Kind) {
                case SettingKind.Address:
                    widths.FitCombo (setting.Label, edit.AddressChoices.Names);
                    if (edit.IsManual (setting))
                        widths.FitLabel (ServerEdit.ManualAddressLabel);
                    break;
                case SettingKind.Choice:
                    widths.FitCombo (setting.Label, setting.OptionNames);
                    break;
                case SettingKind.Integer:
                    widths.FitNumber (setting.Label);
                    break;
                default:
                    widths.FitLabel (setting.Label);
                    break;
                }
            }
            var name = edit.Name;
            if (DrawTextRow (ServerEdit.NameLabel, "name", ref name, false, ServerEdit.NameMaxLength, widths))
                edit.Name = name;
            var selected = edit.SelectedProtocol;
            if (DrawComboRow (ServerEdit.ProtocolLabel, "protocol", Configuration.ProtocolNames, ref selected, widths))
                edit.SelectedProtocol = selected;
            for (var i = 0; i < settings.Count; i++) {
                var setting = settings [i];
                var value = edit.Value (setting);
                switch (setting.Kind) {
                case SettingKind.Address:
                    var address = edit.SelectedAddress (setting);
                    if (DrawComboRow (setting.Label, setting.Key, edit.AddressChoices.Names, ref address, widths))
                        edit.SelectAddress (setting, address);
                    if (edit.IsManual (setting)) {
                        ImGui.PushID ("manual");
                        if (DrawTextRow (ServerEdit.ManualAddressLabel, setting.Key, ref value, edit.ErrorText (setting) != null, setting.MaxLength, widths))
                            edit.SetValue (setting, value);
                        ImGui.PopID ();
                    }
                    break;
                case SettingKind.Choice:
                    var option = edit.SelectedOption (setting);
                    if (DrawComboRow (setting.Label, setting.Key, setting.OptionNames, ref option, widths))
                        edit.SelectOption (setting, option);
                    break;
                default:
                    if (DrawTextRow (setting.Label, setting.Key, ref value, edit.ErrorText (setting) != null, setting.MaxLength,
                            widths, setting.Kind == SettingKind.Integer))
                        edit.SetValue (setting, value);
                    break;
                }
                var error = edit.ErrorText (setting);
                if (error != null)
                    DrawError (error);
            }
        }
    }
}
