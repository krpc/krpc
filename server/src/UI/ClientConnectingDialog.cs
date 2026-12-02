using KRPC.Server;

namespace KRPC.UI
{
    sealed class ClientConnectingDialog : OptionDialog
    {
        /// <summary>
        /// The prompt the dialog shows. The dialog is destroyed at a scene change, and the
        /// next scene's dialog asks again at the client's next request.
        /// </summary>
        public ConnectionPrompt Prompt { get; private set; }

        void Awake ()
        {
            var settings = Core.Instance.Settings;
            Prompt = new ConnectionPrompt (settings.Configuration, Open, Close, settings.Save);
        }

        protected override string Name {
            get { return "krpc-client-connecting"; }
        }

        protected override DialogGUIButton[] Options {
            get {
                return new [] {
                    new DialogGUIButton ("Allow", Prompt.Allow),
                    new DialogGUIButton ("Allow (don't ask again)", Prompt.AllowAlways),
                    new DialogGUIButton ("Deny", Prompt.Deny)
                };
            }
        }

        void Open (IClient client)
        {
            var clientName = client.Name;
            Message = (clientName.Length == 0 ? "A client" : "'" + clientName + "'") + " is attempting to connect from " + client.Address;
            Open ();
        }

        protected override void Opened ()
        {
        }

        protected override void Closed ()
        {
        }

        void Update ()
        {
            Prompt.Update ();
        }
    }
}
