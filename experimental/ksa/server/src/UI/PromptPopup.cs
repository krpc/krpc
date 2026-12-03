using System.Collections.Generic;
using System.Linq;
using KRPC.UI;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// A prompt, drawn by the game as a modal popup with its other popups. Answering closes it.
    /// </summary>
    sealed class PromptPopup : Popup
    {
        readonly string message;
        readonly PopupButton<PromptPopup> [] buttons;

        /// <summary>
        /// Open the popup. The first answer is the primary one.
        /// </summary>
        PromptPopup (Prompt prompt)
        {
            message = prompt.Message;
            buttons = prompt.Answers.Select ((answer, i) => CreateButton<PromptPopup> (
                answer.Label, _ => answer.Choose (), i == 0 ? PopupButtonKind.Primary : PopupButtonKind.Neutral)).ToArray ();
        }

        protected override void OnDrawUi ()
        {
            if (!BeginConsoleModal (WindowId, "kRPC", DEFAULT_SIZE_UV))
                return;
            ConsoleStyle.BeginBody ();
            ConsoleStyle.PushWidgetStyle ();
            CenteredWrappedText (message);
            EndConsoleBody ();
            DrawConsoleButtonRow (this, buttons);
            EndConsoleModal ();
        }

        /// <summary>
        /// Shows each open prompt as a popup.
        /// </summary>
        internal sealed class View : IPromptView
        {
            readonly Dictionary<Prompt, PromptPopup> popups = new Dictionary<Prompt, PromptPopup> ();

            public void Open (Prompt prompt)
            {
                popups [prompt] = new PromptPopup (prompt);
            }

            public void Close (Prompt prompt)
            {
                PromptPopup popup;
                if (popups.TryGetValue (prompt, out popup)) {
                    popup.Active = false;
                    popups.Remove (prompt);
                }
            }
        }
    }
}
