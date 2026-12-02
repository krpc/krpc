using KRPC.Server;

namespace KRPC.UI
{
    sealed class ClientDisconnectDialog : OptionDialog
    {
        IClient client;

        protected override string Name {
            get { return "krpc-client-disconnect"; }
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
                        var settings = Core.Instance.Settings;
                        settings.Configuration.ConfirmRemoveClient = false;
                        settings.Save ();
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

        public void Show (IClient client)
        {
            if (!Visible) {
                this.client = client;
                Open ();
            }
        }
    }
}
