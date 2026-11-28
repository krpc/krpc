using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KRPC.Server;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The kRPC window: starts and stops the servers, edits them, lists their clients, and
    /// holds the server settings.
    /// </summary>
    sealed class MainWindow : ConsoleWindow
    {
        const string UnknownClientNameText = "<unknown>";
        const string MicrosecondsUnitText = "us";
        const string FramesPerSecondUnitText = "fps";
        // The presets' names, then the entry for settings that match none
        static readonly string[] PresetNames =
            Configuration.Presets.Select (x => x.Name).Concat (new [] { "Custom" }).ToArray ();
        // Milliseconds a client stays marked active after it sends or receives
        const long ActivityInterval = 100;

        readonly Core core;
        readonly ConfigurationFile config;
        readonly Addon addon;
        readonly Dictionary<Guid, EditServer> editServers = new Dictionary<Guid, EditServer> ();
        readonly Dictionary<IClient, long> lastClientActivity = new Dictionary<IClient, long> ();
        string targetFrameRate;
        string maxTimePerFrame;
        string maxCallWait;
        string tickHoldTimeout;

        public MainWindow (Addon addon, Core core, ConfigurationFile config)
            : base ("kRPC", "KRPC-SRV", new float2 (400, 520), config.Configuration.MainWindowVisible,
                config.Configuration.MainWindowPosition)
        {
            this.addon = addon;
            this.core = core;
            this.config = config;
            ShowRateSettings ();
            tickHoldTimeout = config.Configuration.TickHoldTimeout.ToString (CultureInfo.InvariantCulture);
            core.OnClientActivity += (s, e) => lastClientActivity [e.Client] = Environment.TickCount64;
            core.OnClientDisconnected += (s, e) => lastClientActivity.Remove (e.Client);
        }

        protected override void DrawWindow (IViewport viewport)
        {
            DrawStartServer ();
            ConsoleWidgets.Rule ();
            // The servers in the order of the configuration, which lists the unavailable ones too
            var servers = core.Servers.ToDictionary (x => x.Id);
            foreach (var saved in config.Configuration.Servers.ToList ()) {
                if (servers.TryGetValue (saved.Id, out var server))
                    DrawServer (server);
                else
                    DrawUnavailableServer (saved);
                ConsoleWidgets.Rule ();
            }
            if (ConsoleWidgets.Button ("Add server")) {
                var server = config.Configuration.NewServer (Configuration.Protocols [0]);
                config.Configuration.Servers.Add (server);
                config.Configuration.ExpandedServers.Add (server.Id);
                config.Save ();
                core.Add (server.Create ());
            }
            ConsoleWidgets.Rule ();
            DrawSettings ();
        }

        protected override void DrawConsoleFooter ()
        {
            var clients = core.Clients.Count ();
            var status = (core.AnyRunning ? "ONLINE" : "OFFLINE") + "  " +
                clients.ToString (CultureInfo.InvariantCulture) + (clients == 1 ? " CLIENT" : " CLIENTS");
            ConsoleStyle.FooterStatus (status, false);
        }

        void DrawStartServer ()
        {
            var running = core.AnyRunning;
            var label = (running ? "Stop server" : "Start server") + (core.Servers.Count > 1 ? "s" : string.Empty);
            ImGui.BeginDisabled (editServers.Count > 0);
            if (running ? ConsoleWidgets.DangerButton (label) : ConsoleWidgets.PositiveButton (label)) {
                addon.Errors.Clear ();
                foreach (var server in core.Servers) {
                    if (server.Running == running) {
                        if (running)
                            addon.StopServer (server);
                        else
                            addon.StartServer (server);
                    }
                }
            }
            ImGui.EndDisabled ();
        }

        void DrawServer (Server.Server server)
        {
            var running = server.Running;
            editServers.TryGetValue (server.Id, out var edit);
            ImGui.PushID (server.Id.ToString ());

            var protocol = Configuration.GetProtocol (server.Protocol);
            var clients = protocol.ListsClients ? server.Clients.Count () : 0;
            var expanded = running ?
                DrawServerHeader (server.Id, server.Name, "ONLINE", ConsoleStyle.Positive, clients) :
                DrawServerHeader (server.Id, server.Name, "OFFLINE", ConsoleStyle.TextMuted, clients);
            var expandedServers = config.Configuration.ExpandedServers;

            if (edit != null) {
                edit.Draw ();
            } else if (expanded) {
                ConsoleWidgets.Readout ("Protocol", protocol.DisplayName);
                DrawServerInfoLines (server.Address);
                if (protocol.AllowedOriginsKey != null)
                    ConsoleWidgets.Readout ("Origins", protocol.AllowedOriginsText (config.Configuration.GetServer (server.Id).Settings));
                DrawServerInfoLines (server.Info);
                if (protocol.ListsClients)
                    DrawClients (server);
            }

            ImGui.BeginDisabled (edit != null);
            if (ConsoleWidgets.Button (running ? "Stop" : "Start")) {
                addon.Errors.Remove (server.Id);
                if (running)
                    addon.StopServer (server);
                else
                    addon.StartServer (server);
            }
            ImGui.EndDisabled ();
            ImGui.SameLine ();
            ImGui.BeginDisabled (running);
            if (ConsoleWidgets.Button (edit != null ? "Save" : "Edit")) {
                if (edit != null) {
                    var newServer = edit.Save (addon.ServerErrors (server.Id));
                    if (newServer != null) {
                        try {
                            core.Replace (newServer.Create ());
                            editServers.Remove (server.Id);
                            config.Configuration.ReplaceServer (newServer);
                            config.Save ();
                        } catch (Exception e) {
                            addon.ServerErrors (server.Id).Add (e.Message);
                        }
                    }
                } else {
                    addon.Errors.Remove (server.Id);
                    editServers [server.Id] = new EditServer (config.Configuration.GetServer (server.Id));
                    if (expandedServers.Add (server.Id))
                        config.Save ();
                }
            }
            ImGui.EndDisabled ();
            if (edit != null) {
                ImGui.SameLine ();
                if (ConsoleWidgets.Button ("Cancel")) {
                    addon.Errors.Remove (server.Id);
                    editServers.Remove (server.Id);
                }
            }
            ImGui.SameLine ();
            ImGui.BeginDisabled (edit != null || running);
            if (ConsoleWidgets.DangerButton ("Remove")) {
                config.Configuration.RemoveServer (server.Id);
                config.Save ();
                core.Remove (server.Id);
                addon.Errors.Remove (server.Id);
            }
            ImGui.EndDisabled ();
            if (addon.Errors.TryGetValue (server.Id, out var errors))
                foreach (var error in errors)
                    ImGui.TextColored (ConsoleStyle.Danger, error);
            ImGui.PopID ();
        }

        // The collapsing header of a server, with its status and number of clients at the
        // right. Returns whether the server is expanded.
        bool DrawServerHeader (Guid id, string name, string status, float4 statusColor, int clients)
        {
            var expandedServers = config.Configuration.ExpandedServers;
            var wasExpanded = expandedServers.Contains (id);
            ImGui.SetNextItemOpen (wasExpanded);
            var expanded = ImGui.CollapsingHeader ((name ?? string.Empty) + "###header");
            if (expanded != wasExpanded) {
                if (expanded)
                    expandedServers.Add (id);
                else
                    expandedServers.Remove (id);
                config.Save ();
            }
            var statusWidth = ImGui.CalcTextSize ("OFFLINE").X;
            if (clients > 0) {
                var text = clients.ToString (CultureInfo.InvariantCulture) + (clients == 1 ? " client" : " clients");
                ImGui.SameLine (ImGui.GetContentRegionAvail ().X - statusWidth - ImGui.CalcTextSize (text + "  ").X);
                ImGui.TextColored (ConsoleStyle.TextMuted, text);
            }
            ImGui.SameLine (ImGui.GetContentRegionAvail ().X - statusWidth);
            ImGui.TextColored (statusColor, status);
            return expanded;
        }

        // A server with no running server, as its protocol is not available or creating it
        // failed. Its status is ERROR, and it can only be removed.
        void DrawUnavailableServer (Configuration.Server server)
        {
            ImGui.PushID (server.Id.ToString ());
            if (DrawServerHeader (server.Id, server.Name, "ERROR", ConsoleStyle.Danger, 0))
                ConsoleWidgets.Readout ("Protocol", server.ProtocolText);
            ImGui.BeginDisabled (true);
            ConsoleWidgets.Button ("Start");
            ImGui.SameLine ();
            ConsoleWidgets.Button ("Edit");
            ImGui.EndDisabled ();
            ImGui.SameLine ();
            if (ConsoleWidgets.DangerButton ("Remove")) {
                config.Configuration.RemoveServer (server.Id);
                config.Save ();
            }
            ImGui.TextColored (ConsoleStyle.Danger, server.UnavailableText);
            ImGui.PopID ();
        }

        // Split a multi-line server detail, such as Server.Address or Server.Info, into
        // readout rows on each line's "name = value" or "name: value" separator
        static void DrawServerInfoLines (string text)
        {
            foreach (var line in text.Split ('\n')) {
                var trimmed = line.Trim ();
                if (trimmed.Length == 0)
                    continue;
                var separator = trimmed.IndexOf (" = ", StringComparison.Ordinal);
                var separatorLength = 3;
                if (separator < 0) {
                    separator = trimmed.IndexOf (": ", StringComparison.Ordinal);
                    separatorLength = 2;
                }
                if (separator >= 0)
                    ConsoleWidgets.Readout (trimmed.Substring (0, separator), trimmed.Substring (separator + separatorLength));
                else
                    ConsoleWidgets.ValueText (trimmed);
            }
        }

        void DrawClients (Server.Server server)
        {
            var descriptions = new List<KeyValuePair<IClient, string>> ();
            foreach (var client in server.Clients) {
                try {
                    var name = client.Name;
                    descriptions.Add (new KeyValuePair<IClient, string> (
                        client, (name.Length == 0 ? UnknownClientNameText : name) + " @ " + client.Address));
                } catch (ClientDisconnectedException) {
                }
            }
            if (descriptions.Count == 0) {
                ImGui.TextDisabled (server.Running ? "No clients connected" : "Server not running");
                return;
            }
            foreach (var entry in descriptions) {
                var client = entry.Key;
                ImGui.PushID (client.Guid.ToString ());
                ImGui.AlignTextToFramePadding ();
                if (IsClientActive (client))
                    ImGui.TextColored (ConsoleStyle.Positive, entry.Value);
                else
                    ImGui.TextColored (ConsoleStyle.TextPrimary, entry.Value);
                ImGui.SameLine (ImGui.GetContentRegionAvail ().X - ConsoleWidgets.ButtonWidth ("Disconnect") + ImGui.GetCursorPosX ());
                if (ConsoleWidgets.DangerButton ("Disconnect")) {
                    if (config.Configuration.ConfirmRemoveClient)
                        addon.ConfirmDisconnect (client);
                    else
                        client.Close ();
                }
                ImGui.PopID ();
            }
        }

        bool IsClientActive (IClient client)
        {
            return lastClientActivity.TryGetValue (client, out var lastActivity) &&
                Environment.TickCount64 - lastActivity < ActivityInterval;
        }

        void DrawSettings ()
        {
            if (!ImGui.CollapsingHeader ("Advanced settings"))
                return;
            var c = config.Configuration;
            var changed = false;
            changed |= DrawCheckboxRow ("Auto-start server", "auto_start", c.AutoStartServers, v => c.AutoStartServers = v);
            changed |= DrawCheckboxRow ("Auto-accept new clients", "auto_accept", c.AutoAcceptConnections, v => c.AutoAcceptConnections = v);
            changed |= DrawCheckboxRow ("Confirm disconnecting a client", "confirm_remove", c.ConfirmRemoveClient, v => c.ConfirmRemoveClient = v);
            changed |= DrawCheckboxRow ("Pause the server with the game", "pause", c.PauseServerWithGame, v => c.PauseServerWithGame = v);
            changed |= DrawCheckboxRow ("Debug logging", "debug_logging", c.DebugLogging, v => c.DebugLogging = v);
            changed |= DrawNumberRow ("Tick hold timeout", MicrosecondsUnitText, "tick_hold", ref tickHoldTimeout,
                0, uint.MaxValue, v => c.TickHoldTimeout = v);
            // The rows below the preset are the settings a preset sets
            changed |= DrawPreset ();
            changed |= DrawCheckboxRow ("Adaptive rate control", "adaptive", c.AdaptiveRateControl, v => c.AdaptiveRateControl = v);
            // The target applies only with adaptive rate control
            ImGui.BeginDisabled (!c.AdaptiveRateControl);
            changed |= DrawNumberRow ("Target frame rate", FramesPerSecondUnitText, "target_frame_rate", ref targetFrameRate,
                Configuration.TargetFrameRateMin, Configuration.TargetFrameRateMax, v => c.TargetFrameRate = v);
            ImGui.EndDisabled ();
            changed |= DrawNumberRow ("Max. time per frame", MicrosecondsUnitText, "max_time_per_frame", ref maxTimePerFrame,
                Configuration.MaxTimePerFrameMin, Configuration.MaxTimePerFrameMax, v => c.MaxTimePerFrame = v);
            changed |= DrawNumberRow ("Max. call wait", MicrosecondsUnitText, "max_call_wait", ref maxCallWait,
                0, uint.MaxValue, v => c.MaxCallWait = v);
            if (changed)
                config.Save ();
            DrawCheckboxRow ("Show info", "show_info", addon.InfoWindow.IsShown, addon.InfoWindow.SetShown);
        }

        static bool DrawCheckboxRow (string label, string id, bool value, Action<bool> set)
        {
            ConsoleWidgets.BeginRow (label);
            var changed = ConsoleWidgets.Checkbox (id, ref value, false);
            ConsoleWidgets.EndRow ();
            if (changed)
                set (value);
            return changed;
        }

        bool DrawPreset ()
        {
            var c = config.Configuration;
            var current = c.CurrentPreset;
            var selected = current == null ? PresetNames.Length - 1 : Configuration.Presets.IndexOf (current);
            // Choosing the custom entry leaves the settings as they are
            if (!DrawComboRow ("Preset", "preset", PresetNames, ref selected) || selected >= Configuration.Presets.Count)
                return false;
            Configuration.Presets [selected].Apply (c);
            ShowRateSettings ();
            return true;
        }

        // Set the text of the rate settings' fields from the configuration
        void ShowRateSettings ()
        {
            var c = config.Configuration;
            targetFrameRate = c.TargetFrameRate.ToString (CultureInfo.InvariantCulture);
            maxTimePerFrame = c.MaxTimePerFrame.ToString (CultureInfo.InvariantCulture);
            maxCallWait = c.MaxCallWait.ToString (CultureInfo.InvariantCulture);
        }

        // A whole number from min to max, applied whenever the text holds a valid value
        static bool DrawNumberRow (string label, string unit, string id, ref string text, uint min, uint max, Action<uint> set)
        {
            var changed = DrawTextRow (label + " (" + unit + ")", id, ref text, !Valid (text, min, max), true);
            if (!Valid (text, min, max)) {
                var range = max == uint.MaxValue ? string.Empty :
                    string.Format (CultureInfo.InvariantCulture, " from {0} to {1}", min, max);
                ImGui.TextColored (ConsoleStyle.Danger, label + " must be a whole number" + range);
                return false;
            }
            if (changed)
                set (uint.Parse (text, NumberStyles.None, CultureInfo.InvariantCulture));
            return changed;
        }

        static bool Valid (string text, uint min, uint max)
        {
            return uint.TryParse (text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) &&
                value >= min && value <= max;
        }
    }
}
