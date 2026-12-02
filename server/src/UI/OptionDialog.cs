using UnityEngine;

namespace KRPC.UI
{
    abstract class OptionDialog : MonoBehaviour
    {
        PopupDialog popup;

        protected abstract string Name { get; }

        protected string Message { get; set; }

        public bool Visible { get; private set; }

        protected abstract void Opened ();

        protected abstract void Closed ();

        protected abstract DialogGUIButton[] Options { get; }

        public void Open ()
        {
            if (!Visible) {
                Visible = true;
                Opened ();
                var dialog = new MultiOptionDialog (Name, Message, "kRPC", HighLogic.UISkin, Options);
                popup = PopupDialog.SpawnPopupDialog (new Vector2 (0.5f, 0.5f), new Vector2 (0.5f, 0.5f), dialog, false, HighLogic.UISkin);
            }
        }

        public void Close ()
        {
            if (Visible) {
                // The popup may have already been destroyed by other UI logic (e.g. a
                // scene switch); Unity's lifetime check reports it as null in that case.
                if (popup != null)
                    Destroy (popup.gameObject);
                Visible = false;
                popup = null;
                Closed ();
            }
        }
    }
}
