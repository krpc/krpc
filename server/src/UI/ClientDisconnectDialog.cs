using KRPC.Server;

namespace KRPC.UI
{
    sealed class ClientDisconnectDialog : OptionDialog
    {
        IClient client;

        protected override void Init ()
        {
            Name = "krpc-client-disconnect";
            Title = "kRPC";
        }

        protected override DialogGUIButton[] Options {
            get {
                return new [] {
                    new DialogGUIButton ("Yes", () => {
                        client.Close ();
                        Close ();
                    }),
                    new DialogGUIButton ("Yes (don't ask again)", () => {
                        client.Close ();
                        Close ();
                        Addon.config.Configuration.ConfirmRemoveClient = false;
                        Addon.config.Save ();
                    }),
                    new DialogGUIButton ("No", Close)
                };
            }
        }

        protected override void Opened ()
        {
            var clientName = client.Name;
            Message = "Are you sure you want to disconnect " +
            (clientName.Length == 0 ? "the client" : "'" + clientName + "'") +
            " at address " + client.Address + "?";
        }

        protected override void Closed ()
        {
            client = null;
        }

        public void Show (IClient connectingClient)
        {
            if (!Visible) {
                client = connectingClient;
                Open ();
            }
        }
    }
}
