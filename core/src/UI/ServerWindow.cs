using System;
using System.Collections.Generic;
using KRPC.Server;
using KRPC.Settings;
using KRPC.Utils;

namespace KRPC.UI
{
    /// <summary>
    /// The model of the server window: the servers, each with its details, clients, edit form
    /// and errors, and the advanced settings. A game draws it once per frame, after calling
    /// <see cref="Update"/>, and calls its methods on a click. The core owns it, so its state
    /// outlives a game's window.
    /// </summary>
    public sealed class ServerWindow
    {
        /// <summary>The text of the button that reads the settings file again.</summary>
        public const string RetryText = "Retry";
        /// <summary>The text in place of the read error while the settings file is read again.</summary>
        public const string RetryingText = "Reading settings...";
        /// <summary>The text of the button that replaces the settings file with the defaults.</summary>
        public const string UseDefaultsText = "Use defaults";
        /// <summary>The text of the button that adds a server.</summary>
        public const string AddServerText = "Add server";
        /// <summary>The heading of the advanced settings.</summary>
        public const string AdvancedText = "Advanced settings";
        /// <summary>The text of the button that shows or hides the settings window.</summary>
        public const string SettingsText = "Settings";
        /// <summary>The title of the settings window.</summary>
        public const string SettingsTitleText = "kRPC Server Settings";
        /// <summary>The text of the control that shows or hides the info window.</summary>
        public const string InfoText = "Info";

        const string StartAllServersText = "Start all servers";
        const string StopAllServersText = "Stop all servers";

        readonly List<ServerRow> rows = new List<ServerRow> ();
        Prompt disconnectPrompt;
        string title;

        internal ServerWindow (Core core)
        {
            Core = core;
            Settings = new SettingsForm (core.Settings);
            Rows = rows.AsReadOnly ();
        }

        internal Core Core { get; private set; }

        internal SettingsStore Store {
            get { return Core.Settings; }
        }

        /// <summary>
        /// The window title, with the version of kRPC.
        /// </summary>
        public string Title {
            // Made on first use, as the game sets the version after creating the core
            get { return title ?? (title = "kRPC v" + Core.Version); }
        }

        /// <summary>
        /// The settings file, with its read and save errors.
        /// </summary>
        public SettingsFile File {
            get { return Store.SettingsFile; }
        }

        /// <summary>
        /// Read the settings file again, after a read that failed.
        /// </summary>
        public void Retry ()
        {
            Core.RetrySettings ();
            Settings.ShowLoadedSettings ();
        }

        /// <summary>
        /// Replace a settings file that cannot be read with the defaults.
        /// </summary>
        public void UseDefaults ()
        {
            Core.UseDefaultSettings ();
            Settings.ShowLoadedSettings ();
        }

        /// <summary>
        /// Whether any server is running.
        /// </summary>
        public bool AnyRunning {
            get { return Core.AnyRunning; }
        }

        /// <summary>
        /// The text of the button that starts or stops every server.
        /// </summary>
        public string StartAllText {
            get { return Core.AnyRunning ? StopAllServersText : StartAllServersText; }
        }

        /// <summary>
        /// Whether the button that starts or stops every server is enabled: while there are
        /// servers and none is being edited, and to start them, while a game is loaded.
        /// </summary>
        public bool StartAllEnabled {
            get {
                if (Core.Servers.Count == 0)
                    return false;
                for (var i = 0; i < rows.Count; i++) {
                    if (rows [i].Editing)
                        return false;
                }
                return Core.AnyRunning || Core.InGame;
            }
        }

        /// <summary>
        /// Stop every server if any is running, otherwise start every server.
        /// </summary>
        public void StartOrStopAll ()
        {
            if (Core.AnyRunning)
                Core.StopAll ();
            else
                Core.StartAll ();
        }

        /// <summary>
        /// The servers, in the order of the settings, which list the unavailable ones too.
        /// </summary>
        public IList<ServerRow> Rows { get; private set; }

        /// <summary>
        /// Bring the rows up to date with the settings and the servers. Called once per frame,
        /// before drawing.
        /// </summary>
        public void Update ()
        {
            var saved = Store.Configuration.Servers;
            var same = saved.Count == rows.Count;
            for (var i = 0; same && i < saved.Count; i++)
                same = rows [i].Id == saved [i].Id;
            if (!same) {
                var old = new Dictionary<Guid, ServerRow> ();
                foreach (var row in rows)
                    old [row.Id] = row;
                rows.Clear ();
                foreach (var server in saved) {
                    ServerRow row;
                    if (!old.TryGetValue (server.Id, out row))
                        row = new ServerRow (this, server.Id);
                    rows.Add (row);
                }
            }
            for (var i = 0; i < rows.Count; i++)
                rows [i].Update (saved [i]);
        }

        /// <summary>
        /// Add a server with the first protocol, its row expanded with the edit form open.
        /// Cancelling the form removes the server.
        /// </summary>
        public void AddServer ()
        {
            var configuration = Store.Configuration;
            var server = configuration.NewServer (Configuration.Protocols [0]);
            configuration.Servers.Add (server);
            Store.Save ();
            Core.Add (server.Create ());
            Update ();
            rows [rows.Count - 1].EditAdded ();
        }

        /// <summary>
        /// Move the server at one row to another, and save the new order.
        /// </summary>
        public void MoveServer (int from, int to)
        {
            if (from == to)
                return;
            var servers = Store.Configuration.Servers;
            var server = servers [from];
            servers.RemoveAt (from);
            servers.Insert (to, server);
            Store.Save ();
            Update ();
        }

        /// <summary>
        /// Whether the advanced settings are shown.
        /// </summary>
        public bool AdvancedExpanded { get; set; }

        /// <summary>
        /// The advanced settings.
        /// </summary>
        public SettingsForm Settings { get; private set; }

        /// <summary>
        /// Disconnect a client, first asking the player if the settings say so. One question
        /// is asked at a time.
        /// </summary>
        internal void Disconnect (IClient client)
        {
            if (!Store.Configuration.ConfirmRemoveClient) {
                client.Close ();
                return;
            }
            if (disconnectPrompt != null && disconnectPrompt.Open)
                return;
            disconnectPrompt = Core.Prompts.Open (client,
                "Are you sure you want to disconnect " + client.NameOr ("the client", true) +
                " at address " + client.Address + "?",
                new [] {
                    new KeyValuePair<string, Action> ("Yes", client.Close),
                    new KeyValuePair<string, Action> ("Yes (don't ask again)", () => {
                        client.Close ();
                        Store.Configuration.ConfirmRemoveClient = false;
                        Store.Save ();
                    }),
                    new KeyValuePair<string, Action> ("No", () => { })
                });
        }
    }
}
