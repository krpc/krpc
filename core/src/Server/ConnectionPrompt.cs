using System;
using KRPC.Utils;

namespace KRPC.Server
{
    /// <summary>
    /// Asks the player whether to allow a client to connect, one client at a time, and passes
    /// the answer on to the client's request.
    /// </summary>
    /// <remarks>
    /// The core raises a request event for a pending client on every update until the request
    /// is answered. The player answers the stored request, and the answer is passed on at that
    /// client's next event. Other clients wait until the prompt closes.
    /// </remarks>
    public sealed class ConnectionPrompt
    {
        readonly Configuration configuration;
        readonly Action<IClient> open;
        readonly Action close;
        readonly Action save;
        ClientRequestingConnectionEventArgs stored;

        /// <summary>
        /// Create a prompt that opens and closes the game's prompt window, and saves the
        /// configuration once the player turns on auto-accept.
        /// </summary>
        public ConnectionPrompt (Configuration configuration, Action<IClient> open, Action close, Action save)
        {
            this.configuration = configuration;
            this.open = open;
            this.close = close;
            this.save = save;
        }

        /// <summary>
        /// Handle the core's requesting connection event.
        /// </summary>
        public void OnClientRequestingConnection (object sender, ClientRequestingConnectionEventArgs args)
        {
            if (stored == null) {
                Logger.WriteLine ("Asking the player to allow the connection from client " + args.Client.Label () + " ('" + args.Client.Name + "')");
                stored = args;
                open (args.Client);
                return;
            }
            if (stored.Client != args.Client)
                return;
            // Pass the player's decision on to the client's latest request
            if (!stored.Request.StillPending) {
                if (stored.Request.ShouldAllow)
                    args.Request.Allow ();
                else
                    args.Request.Deny ();
                Close ();
            }
        }

        /// <summary>
        /// Allow the client.
        /// </summary>
        public void Allow ()
        {
            stored.Request.Allow ();
        }

        /// <summary>
        /// Deny the client.
        /// </summary>
        public void Deny ()
        {
            stored.Request.Deny ();
        }

        /// <summary>
        /// Allow the client, and turn on auto-accept for later clients.
        /// </summary>
        public void AllowAlways ()
        {
            configuration.AutoAcceptConnections = true;
            save ();
            stored.Request.Allow ();
            // The core allows the client with no further event
            Close ();
        }

        /// <summary>
        /// Close the prompt once its client has disconnected. Called once per frame.
        /// </summary>
        public void Update ()
        {
            // A closed connection raises no further request events
            if (stored != null && !stored.Client.Connected) {
                Logger.WriteLine ("Client " + stored.Client.Label () + " disconnected before the player allowed or denied it");
                Close ();
            }
        }

        void Close ()
        {
            stored = null;
            close ();
        }
    }
}
