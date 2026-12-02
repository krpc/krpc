using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// Shows each open prompt as the game's modal popup dialog. The game destroys the dialogs
    /// at a scene change, and the next scene's view shows the prompts that are still open.
    /// </summary>
    sealed class PromptDialogs : MonoBehaviour, IPromptView
    {
        readonly Dictionary<Prompt, PopupDialog> dialogs = new Dictionary<Prompt, PopupDialog> ();
        static int count;

        public void Open (Prompt prompt)
        {
            // Each button closes its dialog
            var buttons = prompt.Answers.Select (answer => new DialogGUIButton (answer.Label, answer.Choose)).ToArray ();
            var name = "krpc-prompt-" + (count++).ToString (CultureInfo.InvariantCulture);
            var dialog = new MultiOptionDialog (name, prompt.Message, "kRPC", HighLogic.UISkin, buttons);
            dialogs [prompt] = PopupDialog.SpawnPopupDialog (
                new Vector2 (0.5f, 0.5f), new Vector2 (0.5f, 0.5f), dialog, false, HighLogic.UISkin);
        }

        public void Close (Prompt prompt)
        {
            PopupDialog dialog;
            if (!dialogs.TryGetValue (prompt, out dialog))
                return;
            dialogs.Remove (prompt);
            // A dialog that closed itself, or that a scene change destroyed, reads as null
            if (dialog != null)
                Destroy (dialog.gameObject);
        }
    }
}
