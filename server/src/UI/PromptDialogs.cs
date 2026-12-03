using System.Collections.Generic;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// Shows each open prompt as a window in front of the other windows. The windows go with
    /// the scene, and the next scene's view shows the prompts that are still open.
    /// </summary>
    sealed class PromptDialogs : MonoBehaviour, IPromptView
    {
        readonly Dictionary<Prompt, PromptWindow> windows = new Dictionary<Prompt, PromptWindow> ();

        public void Open (Prompt prompt)
        {
            var window = gameObject.AddComponent<PromptWindow> ();
            window.Prompt = prompt;
            windows [prompt] = window;
        }

        public void Close (Prompt prompt)
        {
            PromptWindow window;
            if (!windows.TryGetValue (prompt, out window))
                return;
            windows.Remove (prompt);
            Destroy (window);
        }

        public void OnDestroy ()
        {
            foreach (var window in windows.Values)
                Destroy (window);
            windows.Clear ();
        }
    }

    /// <summary>
    /// A prompt's message, with a button for each answer. Answering closes it.
    /// </summary>
    sealed class PromptWindow : Window
    {
        // The widest the window gets, before the UI scale, past which the message wraps
        const float maxWidth = 30 * FontSize;

        GUIStyle messageStyle, buttonStyle;
        float width;

        public Prompt Prompt { private get; set; }

        protected override bool InFront {
            get { return true; }
        }

        // As wide as the message or the buttons, up to a limit
        protected override float Width {
            get {
                if (width == 0)
                    width = FitWidth ();
                return width;
            }
        }

        void CreateStyles ()
        {
            if (messageStyle != null)
                return;
            messageStyle = Skin.LabelStyle ();
            buttonStyle = Skin.DialogButtonStyle ();
        }

        float FitWidth ()
        {
            CreateStyles ();
            var buttons = 0f;
            var answers = Prompt.Answers;
            for (var i = 0; i < answers.Count; i++)
                buttons += buttonStyle.CalcSize (new GUIContent (answers [i].Label)).x + buttonStyle.margin.left;
            var message = messageStyle.CalcSize (new GUIContent (Prompt.Message)).x;
            return Mathf.Min (Mathf.Ceil (Mathf.Max (message, buttons)) + Style.padding.horizontal, maxWidth);
        }

        protected override void Build ()
        {
            Title = "kRPC";
            CreateStyles ();
            var wrapped = new GUIStyle (messageStyle);
            wrapped.wordWrap = true;
            Controls.Label (Content, Prompt.Message, wrapped);
            // At the right, as in the game's dialogs
            var buttons = Controls.Row (Content, "buttons").transform;
            Controls.FlexibleSpace (buttons);
            var answers = Prompt.Answers;
            for (var i = 0; i < answers.Count; i++) {
                var answer = answers [i];
                Controls.Button (buttons, answer.Label, buttonStyle, answer.Choose);
            }
        }
    }
}
