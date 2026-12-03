using System;
using System.Globalization;
using System.Linq;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KRPC.Server;
using KRPC.UI;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The kRPC window, drawn from its model in core: starts and stops the servers, edits
    /// them, lists their clients, and holds the server settings.
    /// </summary>
    sealed class MainWindow : ConsoleWindow
    {
        readonly ServerWindow model;
        readonly Core core;
        readonly Addon addon;
        string footerStatus;
        bool footerRunning;
        int footerClientsVersion;

        public MainWindow (Addon addon, Core core, ServerWindow model)
            : base (model.Title, "KRPC-SRV", new float2 (400, 520), core.Configuration.MainWindowVisible,
                core.Configuration.MainWindowPosition)
        {
            this.addon = addon;
            this.core = core;
            this.model = model;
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
            DrawStartServer ();
            ConsoleWidgets.Rule ();
            var rows = model.Rows;
            for (var i = 0; i < rows.Count; i++) {
                DrawServer (rows [i], i);
                ConsoleWidgets.Rule ();
            }
            if (ConsoleWidgets.Button (ServerWindow.AddServerText))
                model.AddServer ();
            ConsoleWidgets.Rule ();
            DrawCheckboxRow (ServerWindow.ShowInfoText, "show_info", addon.InfoWindow, addon.InfoWindow.IsShown, (x, v) => x.SetShown (v));
            if (addon.Problems.Any)
                DrawCheckboxRow (ProblemsModel.ShowText, "show_problems", addon.ProblemsWindow, addon.ProblemsWindow.IsShown, (x, v) => x.SetShown (v));
            DrawSettings ();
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

        static void DrawError (string text)
        {
            ImGui.PushStyleColor (ImGuiCol.Text, ErrorColor);
            ImGui.TextWrapped (text);
            ImGui.PopStyleColor ();
        }

        protected override void DrawConsoleFooter ()
        {
            // Made again only when the state or the clients change
            var running = core.AnyRunning;
            var clientsVersion = core.ClientsVersion;
            if (footerStatus == null || running != footerRunning || clientsVersion != footerClientsVersion) {
                footerRunning = running;
                footerClientsVersion = clientsVersion;
                var clients = core.Clients.Count ();
                footerStatus = (running ? "ONLINE" : "OFFLINE") + "  " +
                    clients.ToString (CultureInfo.InvariantCulture) + (clients == 1 ? " CLIENT" : " CLIENTS");
            }
            ConsoleStyle.FooterStatus (footerStatus, false);
        }

        void DrawStartServer ()
        {
            var label = model.StartAllText;
            ImGui.BeginDisabled (!model.StartAllEnabled);
            if (model.AnyRunning ? ConsoleWidgets.DangerButton (label) : ConsoleWidgets.PositiveButton (label))
                model.StartOrStopAll ();
            ImGui.EndDisabled ();
        }

        static void DrawServer (ServerRow row, int index)
        {
            ImGui.PushID (index);
            if (DrawServerHeader (row)) {
                if (row.Editing)
                    DrawEdit (row.Edit);
                else
                    DrawDetails (row);
            }

            ImGui.BeginDisabled (!row.StartStopEnabled);
            if (ConsoleWidgets.Button (row.StartStopText))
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
            if (row.Status == ServerStatus.Unavailable)
                ImGui.TextColored (ErrorColor, row.UnavailableText);
            var errors = row.Errors;
            for (var i = 0; i < errors.Count; i++)
                ImGui.TextColored (ErrorColor, errors [i]);
            ImGui.PopID ();
        }

        // The collapsing header of a server, with its status and number of clients at the
        // right. Returns whether the server is expanded.
        static bool DrawServerHeader (ServerRow row)
        {
            ImGui.SetNextItemOpen (row.Expanded);
            // The model sets the open state each frame, so a header renamed by a save keeps it
            row.Expanded = ImGui.CollapsingHeader (row.Name ?? string.Empty);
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
                ImGui.SameLine (ImGui.GetContentRegionAvail ().X - ConsoleWidgets.ButtonWidth (ClientRow.DisconnectText) + ImGui.GetCursorPosX ());
                if (ConsoleWidgets.DangerButton (ClientRow.DisconnectText))
                    client.Disconnect ();
                ImGui.PopID ();
            }
        }

        // The edit form, in place of the details
        static void DrawEdit (ServerEdit edit)
        {
            var name = edit.Name;
            if (DrawTextRow (ServerEdit.NameLabel, "name", ref name, false, ServerEdit.NameMaxLength))
                edit.Name = name;
            var selected = edit.SelectedProtocol;
            if (DrawComboRow (ServerEdit.ProtocolLabel, "protocol", Configuration.ProtocolNames, ref selected))
                edit.SelectedProtocol = selected;
            var settings = edit.Protocol.Settings;
            for (var i = 0; i < settings.Count; i++) {
                var setting = settings [i];
                var value = edit.Value (setting);
                switch (setting.Kind) {
                case SettingKind.Address:
                    var address = edit.SelectedAddress (setting);
                    if (DrawComboRow (setting.Label, setting.Key, edit.AddressChoices.Names, ref address))
                        edit.SelectAddress (setting, address);
                    if (edit.IsManual (setting)) {
                        ImGui.PushID ("manual");
                        if (DrawTextRow (ServerEdit.ManualAddressLabel, setting.Key, ref value, edit.ErrorText (setting) != null, setting.MaxLength))
                            edit.SetValue (setting, value);
                        ImGui.PopID ();
                    }
                    break;
                case SettingKind.Choice:
                    var option = edit.SelectedOption (setting);
                    if (DrawComboRow (setting.Label, setting.Key, setting.OptionNames, ref option))
                        edit.SelectOption (setting, option);
                    break;
                default:
                    if (DrawTextRow (setting.Label, setting.Key, ref value, edit.ErrorText (setting) != null, setting.MaxLength,
                            setting.Kind == SettingKind.Integer))
                        edit.SetValue (setting, value);
                    break;
                }
                var error = edit.ErrorText (setting);
                if (error != null)
                    ImGui.TextColored (ErrorColor, error);
            }
        }

        void DrawSettings ()
        {
            ImGui.SetNextItemOpen (model.AdvancedExpanded);
            model.AdvancedExpanded = ImGui.CollapsingHeader (ServerWindow.AdvancedText);
            if (!model.AdvancedExpanded)
                return;
            var settingRows = model.Settings.Rows;
            for (var i = 0; i < settingRows.Count; i++) {
                var row = settingRows [i];
                ImGui.BeginDisabled (!row.Enabled);
                switch (row.Kind) {
                case SettingsForm.Kind.Toggle:
                    DrawCheckboxRow (row.Label, row.Id, row, row.Value, (x, v) => x.Value = v);
                    break;
                case SettingsForm.Kind.Choice:
                    var selected = row.Selected;
                    if (DrawComboRow (row.Label, row.Id, row.Options, ref selected))
                        row.Selected = selected;
                    break;
                default:
                    var text = row.Text;
                    if (DrawTextRow (row.Label, row.Id, ref text, row.ErrorText != null, row.MaxLength, true, row.Unit))
                        row.Text = text;
                    if (row.ErrorText != null)
                        ImGui.TextColored (ErrorColor, row.ErrorText);
                    break;
                }
                ImGui.EndDisabled ();
            }
        }

        // The setter is passed the target, so that it captures nothing
        static void DrawCheckboxRow<T> (string label, string id, T target, bool value, Action<T, bool> set)
        {
            ConsoleWidgets.BeginRow (label);
            var changed = ConsoleWidgets.Checkbox (id, ref value, false);
            ConsoleWidgets.EndRow ();
            if (changed)
                set (target, value);
        }
    }
}
