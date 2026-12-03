using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KRPC.UI
{
    /// <summary>
    /// What a part of a window reads from its model each frame: the text of its labels,
    /// whether its controls are enabled, and whether its parts are shown.
    /// </summary>
    sealed class Bindings
    {
        readonly List<Action> updates = new List<Action> ();

        /// <summary>
        /// Keep a label's text that of the model.
        /// </summary>
        public void Text (Text label, Func<string> value)
        {
            updates.Add (() => {
                var text = value () ?? string.Empty;
                if (label.text != text)
                    label.text = text;
            });
        }

        /// <summary>
        /// Keep a control enabled while the model allows it.
        /// </summary>
        public void Enabled (Selectable control, Func<bool> value)
        {
            updates.Add (() => Controls.SetEnabled (control, value ()));
        }

        /// <summary>
        /// Show a part of the window while the model has it.
        /// </summary>
        public void Shown (GameObject obj, Func<bool> value)
        {
            updates.Add (() => {
                var shown = value ();
                if (obj.activeSelf != shown)
                    obj.SetActive (shown);
            });
        }

        /// <summary>
        /// Run an update of the controls each frame.
        /// </summary>
        public void Add (Action update)
        {
            updates.Add (update);
        }

        /// <summary>
        /// Update the controls from the model.
        /// </summary>
        public void Update ()
        {
            for (var i = 0; i < updates.Count; i++)
                updates [i] ();
        }

        public void Clear ()
        {
            updates.Clear ();
        }
    }

    /// <summary>
    /// A part of a window built from its model, and built again when the model's structure
    /// changes, such as a server that expands or a client that connects. Between rebuilds,
    /// its bindings keep its controls up to date.
    /// </summary>
    sealed class Section
    {
        readonly Bindings bindings = new Bindings ();
        string key;

        public Section (Transform parent, string name)
        {
            Root = Controls.Column (parent, name);
        }

        /// <summary>
        /// The object holding the section's controls.
        /// </summary>
        public GameObject Root { get; private set; }

        /// <summary>
        /// Build the section if its key changed, then update its controls. The key names
        /// the structure the section was built for.
        /// </summary>
        public void Update (string key, Action<Transform, Bindings> build)
        {
            if (key != this.key) {
                this.key = key;
                bindings.Clear ();
                var children = Root.transform;
                for (var i = children.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy (children.GetChild (i).gameObject);
                // Destroyed at the end of the frame, so taken out of the layout now
                for (var i = children.childCount - 1; i >= 0; i--)
                    children.GetChild (i).SetParent (null, false);
                build (Root.transform, bindings);
            }
            bindings.Update ();
        }
    }
}
