using KRPC.Server;
using KRPC.Utils;

namespace KRPC.UI
{
    sealed class ClientConnectingDialog : OptionDialog
    {
        ClientRequestingConnectionEventArgs args;

        protected override string Name {
            get { return "krpc-client-connecting"; }
        }

        protected override DialogGUIButton[] Options {
            get {
                return new [] {
                    new DialogGUIButton ("Allow", () => args.Request.Allow ()),
                    new DialogGUIButton ("Allow (don't ask again)", () => {
                        ConfigurationFile.Instance.Configuration.AutoAcceptConnections = true;
                        ConfigurationFile.Instance.Save ();
                        args.Request.Allow ();
                        Close ();
                    }),
                    new DialogGUIButton ("Deny", args.Request.Deny)
                };
            }
        }

        protected override void Opened ()
        {
            var clientName = args.Client.Name;
            var clientAddress = args.Client.Address;
            Message = (clientName.Length == 0 ? "A client" : "'" + clientName + "'") + " is attempting to connect from " + clientAddress;
        }

        protected override void Closed ()
        {
            args = null;
        }

        // A closed connection raises no further request events
        void Update ()
        {
            if (Visible && !args.Client.Connected) {
                Logger.WriteLine ("Client " + args.Client.Label () + " disconnected before the player allowed or denied it");
                Close ();
            }
        }

        public void OnClientRequestingConnection (object sender, ClientRequestingConnectionEventArgs eventArgs)
        {
            if (!Visible) {
                Logger.WriteLine ("Asking the player to allow the connection from client " + eventArgs.Client.Label () + " ('" + eventArgs.Client.Name + "')");
                args = eventArgs;
                Open ();
                return;
            }

            if (args.Client != eventArgs.Client)
                return;
            // Pass the player's decision on to the client's latest request
            if (!args.Request.StillPending) {
                if (args.Request.ShouldAllow)
                    eventArgs.Request.Allow ();
                else
                    eventArgs.Request.Deny ();
                Close ();
            }
        }
    }
}
