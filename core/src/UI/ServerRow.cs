using System;
using System.Collections.Generic;
using System.Globalization;
using KRPC.Server;

namespace KRPC.UI
{
    /// <summary>
    /// The state of a server in the server window.
    /// </summary>
    public enum ServerStatus
    {
        /// <summary>The server is running.</summary>
        Running,
        /// <summary>The server is stopped.</summary>
        Stopped,
        /// <summary>The server cannot run, as its protocol is not available or creating it failed.</summary>
        Unavailable
    }

    /// <summary>
    /// A server in the server window: its header, details, clients, buttons, edit form and
    /// errors.
    /// </summary>
    public sealed class ServerRow
    {
        /// <summary>The text of the button that drops the edit form.</summary>
        public const string CancelText = "Cancel";
        /// <summary>The text of the button that removes the server.</summary>
        public const string RemoveText = "Remove";

        const string StartText = "Start";
        const string StopText = "Stop";
        const string EditText = "Edit";
        const string SaveText = "Save";
        const string AddressLabel = "Address";
        const string OriginsLabel = "Origins";
        const string UnknownClientName = "<unknown>";
        const string NoClientsText = "No clients connected";
        const string NotRunningText = "Server not running";

        readonly ServerWindow window;
        readonly List<KeyValuePair<string, string>> details = new List<KeyValuePair<string, string>> ();
        readonly List<ClientRow> clients = new List<ClientRow> ();
        Configuration.Server saved;
        Server.Server server;
        // Whether the server was added and has not been saved since, so a cancel removes it
        bool added;
        // The server and its running state the details were made for
        Server.Server detailsServer;
        bool detailsRunning;
        // The server and the core's count of client changes the client rows were made for
        Server.Server clientsServer;
        int clientsVersion;

        internal ServerRow (ServerWindow window, Guid id)
        {
            this.window = window;
            Id = id;
            Details = details.AsReadOnly ();
            Clients = clients.AsReadOnly ();
        }

        /// <summary>
        /// The id of the server.
        /// </summary>
        public Guid Id { get; private set; }

        /// <summary>
        /// The name of the server.
        /// </summary>
        public string Name {
            get { return saved.Name; }
        }

        /// <summary>
        /// Whether the server is running, stopped or unavailable.
        /// </summary>
        public ServerStatus Status {
            get {
                if (server == null)
                    return ServerStatus.Unavailable;
                return server.Running ? ServerStatus.Running : ServerStatus.Stopped;
            }
        }

        /// <summary>
        /// Why an unavailable server cannot run.
        /// </summary>
        public string UnavailableText {
            get { return saved.UnavailableText; }
        }

        /// <summary>
        /// The number of connected clients, as text, or null when there are none.
        /// </summary>
        public string ClientsText { get; private set; }

        /// <summary>
        /// Whether the row shows its details. A change is saved. The row stays expanded while
        /// it is being edited.
        /// </summary>
        public bool Expanded {
            get { return window.Store.Configuration.ExpandedServers.Contains (Id); }
            set {
                if (!value && Editing)
                    return;
                var expanded = window.Store.Configuration.ExpandedServers;
                if (value ? expanded.Add (Id) : expanded.Remove (Id))
                    window.Store.Save ();
            }
        }

        /// <summary>
        /// The details of the server, as label and value pairs. A detail with no label has a
        /// null one.
        /// </summary>
        public IList<KeyValuePair<string, string>> Details { get; private set; }

        /// <summary>
        /// Whether the protocol lists its clients.
        /// </summary>
        public bool ListsClients { get; private set; }

        /// <summary>
        /// The connected clients.
        /// </summary>
        public IList<ClientRow> Clients { get; private set; }

        /// <summary>
        /// The text in place of the clients when there are none.
        /// </summary>
        public string NoClients {
            get { return Status == ServerStatus.Running ? NoClientsText : NotRunningText; }
        }

        /// <summary>
        /// The edit form, or null while the server is not being edited.
        /// </summary>
        public ServerEdit Edit { get; private set; }

        /// <summary>
        /// Whether the server is being edited.
        /// </summary>
        public bool Editing {
            get { return Edit != null; }
        }

        /// <summary>
        /// The errors of the server's last start or stop, or of the last save of its settings.
        /// </summary>
        public IList<string> Errors {
            get { return window.Core.Errors [Id]; }
        }

        /// <summary>
        /// The text of the button that starts or stops the server.
        /// </summary>
        public string StartStopText {
            get { return Status == ServerStatus.Running ? StopText : StartText; }
        }

        /// <summary>
        /// Whether the server can be started or stopped: it is available and not being edited,
        /// and a stopped server starts only while a game is loaded.
        /// </summary>
        public bool StartStopEnabled {
            get {
                var status = Status;
                return status != ServerStatus.Unavailable && !Editing &&
                    (status == ServerStatus.Running || window.Core.InGame);
            }
        }

        /// <summary>
        /// Start the server if it is stopped, otherwise stop it.
        /// </summary>
        public void StartOrStop ()
        {
            if (Status == ServerStatus.Running)
                window.Core.Stop (server);
            else if (Status == ServerStatus.Stopped)
                window.Core.Start (server);
        }

        /// <summary>
        /// The text of the button that opens or saves the edit form.
        /// </summary>
        public string EditSaveText {
            get { return Editing ? SaveText : EditText; }
        }

        /// <summary>
        /// Whether the server can be edited or saved: it is stopped, and every setting in the
        /// edit form is valid.
        /// </summary>
        public bool EditSaveEnabled {
            get { return Status == ServerStatus.Stopped && (Edit == null || Edit.Valid); }
        }

        /// <summary>
        /// Open the edit form, clearing the errors and expanding the row, or save it.
        /// </summary>
        public void EditOrSave ()
        {
            var core = window.Core;
            if (!Editing) {
                core.Errors.Clear (Id);
                Edit = new ServerEdit (saved);
                Expanded = true;
                return;
            }
            var newServer = Edit.Save ();
            if (newServer == null)
                return;
            core.Errors.Clear (Id);
            // Create the server first, so that a failure leaves the settings as they were
            try {
                core.Replace (newServer.Create ());
            } catch (Exception e) {
                core.Errors.Set (Id, new [] { e.Message });
                return;
            }
            Edit = null;
            added = false;
            window.Store.Configuration.ReplaceServer (newServer);
            window.Store.Save ();
        }

        /// <summary>
        /// Open the edit form of a server just added.
        /// </summary>
        internal void EditAdded ()
        {
            EditOrSave ();
            added = true;
        }

        /// <summary>
        /// Drop the edit form, and clear the errors. A server added and not yet saved is
        /// removed.
        /// </summary>
        public void Cancel ()
        {
            window.Core.Errors.Clear (Id);
            Edit = null;
            if (added) {
                added = false;
                Remove ();
            }
        }

        /// <summary>
        /// Whether the server can be removed: it is not running or being edited.
        /// </summary>
        public bool RemoveEnabled {
            get { return Status != ServerStatus.Running && !Editing; }
        }

        /// <summary>
        /// Remove the server.
        /// </summary>
        public void Remove ()
        {
            window.Store.Configuration.RemoveServer (Id);
            window.Store.Save ();
            if (server != null)
                window.Core.Remove (Id);
        }

        internal void Update (Configuration.Server saved)
        {
            this.saved = saved;
            server = window.Core.GetServer (Id);
            UpdateDetails ();
            UpdateClients ();
        }

        // The details change with the server object, which a save replaces, and with its
        // running state, which sets its port
        void UpdateDetails ()
        {
            var running = server != null && server.Running;
            if (server == detailsServer && running == detailsRunning && details.Count > 0)
                return;
            detailsServer = server;
            detailsRunning = running;
            details.Clear ();
            if (server == null) {
                details.Add (new KeyValuePair<string, string> (ServerEdit.ProtocolLabel, saved.ProtocolText));
                ListsClients = false;
                return;
            }
            var protocol = Configuration.GetProtocol (server.Protocol);
            ListsClients = protocol.ListsClients;
            details.Add (new KeyValuePair<string, string> (ServerEdit.ProtocolLabel, protocol.DisplayName));
            details.Add (new KeyValuePair<string, string> (AddressLabel, server.Address));
            if (protocol.AllowedOriginsKey != null)
                details.Add (new KeyValuePair<string, string> (OriginsLabel, protocol.AllowedOriginsText (saved.Settings)));
            foreach (var line in server.Info.Split ('\n')) {
                var trimmed = line.Trim ();
                if (trimmed.Length > 0)
                    details.Add (Server.Server.SplitInfoLine (trimmed));
            }
        }

        // The client rows change only when the clients do
        void UpdateClients ()
        {
            var version = window.Core.ClientsVersion;
            if (server == clientsServer && version == clientsVersion && clientsServer != null)
                return;
            clientsServer = server;
            clientsVersion = version;
            clients.Clear ();
            if (server != null && ListsClients) {
                foreach (var client in server.Clients) {
                    try {
                        clients.Add (new ClientRow (window, client,
                            client.NameOr (UnknownClientName, false) + " @ " + client.Address));
                    } catch (ClientDisconnectedException) {
                    }
                }
            }
            var count = clients.Count;
            ClientsText = count == 0 ? null :
                count.ToString (CultureInfo.InvariantCulture) + (count == 1 ? " client" : " clients");
        }
    }

    /// <summary>
    /// A client of a server in the server window.
    /// </summary>
    public sealed class ClientRow
    {
        /// <summary>The tooltip or text of the button that disconnects the client.</summary>
        public const string DisconnectText = "Disconnect";

        readonly ServerWindow window;

        internal ClientRow (ServerWindow window, IClient client, string description)
        {
            this.window = window;
            Client = client;
            Description = description;
        }

        internal IClient Client { get; private set; }

        /// <summary>
        /// The client's name and address.
        /// </summary>
        public string Description { get; private set; }

        /// <summary>
        /// Whether the client made a call recently.
        /// </summary>
        public bool Active {
            get { return window.Core.IsClientActive (Client); }
        }

        /// <summary>
        /// Disconnect the client, first asking the player if the settings say so.
        /// </summary>
        public void Disconnect ()
        {
            window.Disconnect (Client);
        }
    }
}
