using System;
using System.Collections.Generic;
using KRPC.UI;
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
    sealed class ConnectionPrompt
    {
        readonly Configuration configuration;
        readonly Prompts prompts;
        readonly Action save;
        ClientRequestingConnectionEventArgs stored;
        Prompt prompt;

        /// <summary>
        /// Create a prompt that opens in the given prompts, and saves the configuration once
        /// the player turns on auto-accept.
        /// </summary>
        internal ConnectionPrompt (Configuration configuration, Prompts prompts, Action save)
        {
            this.configuration = configuration;
            this.prompts = prompts;
            this.save = save;
        }

        /// <summary>
        /// Handle the core's requesting connection event.
        /// </summary>
        internal void OnClientRequestingConnection (object sender, ClientRequestingConnectionEventArgs args)
        {
            if (stored == null) {
                Logger.WriteLine ("Asking the player to allow the connection from client " + args.Client.Label () + " ('" + args.Client.Name + "')");
                stored = args;
                prompt = prompts.Open (args.Client,
                    args.Client.NameOr ("A client", true) + " is attempting to connect from " + args.Client.Address,
                    new [] {
                        new KeyValuePair<string, Action> ("Allow", Allow),
                        new KeyValuePair<string, Action> ("Allow (don't ask again)", AllowAlways),
                        new KeyValuePair<string, Action> ("Deny", Deny)
                    });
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
        internal void Allow ()
        {
            stored.Request.Allow ();
        }

        /// <summary>
        /// Deny the client.
        /// </summary>
        internal void Deny ()
        {
            stored.Request.Deny ();
        }

        /// <summary>
        /// Allow the client, and turn on auto-accept for later clients.
        /// </summary>
        internal void AllowAlways ()
        {
            configuration.AutoAcceptConnections = true;
            save ();
            stored.Request.Allow ();
            // The core allows the client with no further event
            Close ();
        }

        /// <summary>
        /// Drop the stored request once its client has disconnected, as a closed connection
        /// raises no further request events. Called once per frame, after the prompts close
        /// those of clients that left.
        /// </summary>
        internal void Update ()
        {
            if (stored != null && !stored.Client.Connected) {
                Logger.WriteLine ("Client " + stored.Client.Label () + " disconnected before the player allowed or denied it");
                Close ();
            }
        }

        // Drop the stored request, and close the prompt
        void Close ()
        {
            stored = null;
            prompts.Close (prompt);
            prompt = null;
        }
    }
}
