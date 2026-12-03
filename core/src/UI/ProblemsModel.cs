using System;
using System.Collections.Generic;
using KRPC.Service;
using KRPC.Settings;

namespace KRPC.UI
{
    /// <summary>
    /// The problems window: the problems found as kRPC loaded, in categories that expand, and
    /// the player's choice not to be shown them again. The game draws it, and chooses when to
    /// show it.
    /// </summary>
    /// <remarks>
    /// The text is built once, so drawing it allocates nothing.
    /// </remarks>
    public sealed class ProblemsModel
    {
        /// <summary>
        /// The window title.
        /// </summary>
        public const string TitleText = "kRPC Problems";

        /// <summary>
        /// The label of the button that hides these problems until they change.
        /// </summary>
        public const string HideText = "Don't show again (until problems change)";

        /// <summary>
        /// The label of the button that closes the window.
        /// </summary>
        /// <remarks>
        /// The games draw it to the right of the hide button, where a player who clicks without
        /// reading clicks.
        /// </remarks>
        public const string CloseText = "Close";

        /// <summary>
        /// The label of the main window's toggle that shows the window.
        /// </summary>
        public const string ShowText = "Show problems";

        readonly Configuration config;
        readonly Action save;
        readonly Func<IList<ProblemCategory>> problems;
        readonly Func<bool> disabled;
        readonly List<Category> categories = new List<Category> ();
        IList<ProblemCategory> source;
        string digest;

        /// <summary>
        /// Create the model, which hides the problems in the settings, or with no settings
        /// when kRPC is disabled. <paramref name="log"/> is where the game writes its log.
        /// </summary>
        public ProblemsModel (SettingsStore settings, string log)
            : this (settings == null ? null : settings.Configuration, settings == null ? null : (Action)settings.Save, log,
                () => ServiceProblems.Categories, () => ServiceProblems.Disabled)
        {
        }

        internal ProblemsModel (Configuration config, Action save, string log, Func<IList<ProblemCategory>> problems, Func<bool> disabled)
        {
            this.config = config;
            this.save = save;
            this.problems = problems;
            this.disabled = disabled;
            LogText = "More detail in " + log;
        }

        /// <summary>
        /// The line that says where the log is.
        /// </summary>
        public string LogText { get; private set; }

        /// <summary>
        /// The categories of problems. A single category starts expanded.
        /// </summary>
        public IList<Category> Categories {
            get {
                Refresh ();
                return categories;
            }
        }

        // The problems are found as the game starts, and a game check can add to them
        void Refresh ()
        {
            var current = problems ();
            if (current == source)
                return;
            source = current;
            digest = ServiceProblems.GetDigest (current);
            categories.Clear ();
            foreach (var category in current)
                categories.Add (new Category (category));
            if (categories.Count == 1)
                categories [0].Expanded = true;
        }

        /// <summary>
        /// Whether there are problems, for the toggle in the main window.
        /// </summary>
        public bool Any {
            get {
                Refresh ();
                return digest != null;
            }
        }

        /// <summary>
        /// Whether the player can hide the problems. Those that disable kRPC cannot be hidden.
        /// </summary>
        public bool CanHide {
            get { return !disabled (); }
        }

        /// <summary>
        /// Whether the game shows the window as it starts: when there are problems the player
        /// has not hidden, or kRPC is disabled.
        /// </summary>
        public bool ShowAtStart {
            get {
                Refresh ();
                return digest != null && (disabled () || digest != config.HiddenProblems);
            }
        }

        /// <summary>
        /// Hide these problems until they change, and save the choice.
        /// </summary>
        public void Hide ()
        {
            Refresh ();
            if (!CanHide || digest == null)
                return;
            config.HiddenProblems = digest;
            save ();
        }

        /// <summary>
        /// A category of problems, expanded to show its lines.
        /// </summary>
        public sealed class Category
        {
            readonly string expandedLabel;
            readonly string collapsedLabel;

            internal Category (ProblemCategory category)
            {
                Heading = category.Title + " (" + category.Lines.Count + ")";
                Lines = category.Lines;
                expandedLabel = "- " + Heading;
                collapsedLabel = "+ " + Heading;
            }

            /// <summary>
            /// The title and the number of lines, such as "Broken RPCs (2)".
            /// </summary>
            public string Heading { get; private set; }

            /// <summary>
            /// The heading, marked "+ " when collapsed and "- " when expanded, for a button.
            /// </summary>
            public string Label {
                get { return Expanded ? expandedLabel : collapsedLabel; }
            }

            /// <summary>
            /// One line for each problem.
            /// </summary>
            public IList<string> Lines { get; private set; }

            /// <summary>
            /// Whether the lines are shown.
            /// </summary>
            public bool Expanded { get; set; }
        }
    }
}
