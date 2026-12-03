using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;

namespace KRPC.UI
{
    /// <summary>
    /// A question for the player, with a row of answers. Each game shows it as its own modal
    /// prompt, and calls <see cref="Answer.Choose"/> for the answer clicked.
    /// </summary>
    public sealed class Prompt
    {
        /// <summary>
        /// An answer to a prompt.
        /// </summary>
        public sealed class Answer
        {
            readonly Prompt prompt;
            readonly Action action;

            internal Answer (Prompt prompt, string label, Action action)
            {
                this.prompt = prompt;
                Label = label;
                this.action = action;
            }

            /// <summary>
            /// The text of the answer's button.
            /// </summary>
            public string Label { get; private set; }

            /// <summary>
            /// Answer the prompt, which closes it. Does nothing once the prompt is closed.
            /// </summary>
            public void Choose ()
            {
                if (!prompt.Open)
                    return;
                prompt.prompts.Close (prompt);
                action ();
            }
        }

        readonly Prompts prompts;

        internal Prompt (Prompts prompts, IClient client, string message, IEnumerable<KeyValuePair<string, Action>> answers)
        {
            this.prompts = prompts;
            Client = client;
            Message = message;
            Answers = answers.Select (x => new Answer (this, x.Key, x.Value)).ToList ().AsReadOnly ();
        }

        // The client the prompt is about, which closes it by leaving
        internal IClient Client { get; private set; }

        /// <summary>
        /// The question.
        /// </summary>
        public string Message { get; private set; }

        /// <summary>
        /// The answers, the primary one first.
        /// </summary>
        public IList<Answer> Answers { get; private set; }

        /// <summary>
        /// Whether the prompt is waiting for an answer.
        /// </summary>
        public bool Open { get; internal set; }
    }

    /// <summary>
    /// The game's drawing of the prompts.
    /// </summary>
    public interface IPromptView
    {
        /// <summary>
        /// Show a prompt.
        /// </summary>
        void Open (Prompt prompt);

        /// <summary>
        /// Stop showing a prompt, which is answered or no longer needed.
        /// </summary>
        void Close (Prompt prompt);
    }

    /// <summary>
    /// The open prompts, and the view that shows them.
    /// </summary>
    public sealed class Prompts
    {
        readonly List<Prompt> open = new List<Prompt> ();
        IPromptView view;

        /// <summary>
        /// The game's drawing of the prompts, or null for none. A new view shows the prompts
        /// that are open, such as when a game replaces its view at a scene change.
        /// </summary>
        public IPromptView View {
            get { return view; }
            set {
                view = value;
                if (view != null)
                    foreach (var prompt in open)
                        view.Open (prompt);
            }
        }

        /// <summary>
        /// Open a prompt about a client. It closes when the client leaves, which a server
        /// that stops makes them do.
        /// </summary>
        internal Prompt Open (IClient client, string message, IEnumerable<KeyValuePair<string, Action>> answers)
        {
            var prompt = new Prompt (this, client, message, answers) { Open = true };
            open.Add (prompt);
            if (view != null)
                view.Open (prompt);
            return prompt;
        }

        /// <summary>
        /// Close a prompt, if it is open.
        /// </summary>
        internal void Close (Prompt prompt)
        {
            if (prompt == null || !prompt.Open)
                return;
            prompt.Open = false;
            open.Remove (prompt);
            if (view != null)
                view.Close (prompt);
        }

        /// <summary>
        /// Close the prompts whose client has left. Called once per frame.
        /// </summary>
        internal void Update ()
        {
            for (var i = open.Count - 1; i >= 0; i--) {
                if (!open [i].Client.Connected)
                    Close (open [i]);
            }
        }

        /// <summary>
        /// Close every prompt.
        /// </summary>
        internal void CloseAll ()
        {
            foreach (var prompt in open.ToList ())
                Close (prompt);
        }
    }
}
