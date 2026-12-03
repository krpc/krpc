using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KRPC.Settings;

namespace KRPC.UI
{
    /// <summary>
    /// The server settings, of the settings window. Each change that is valid is applied and
    /// saved at once.
    /// </summary>
    public sealed class SettingsForm
    {
        /// <summary>
        /// The kind of control a setting is drawn with.
        /// </summary>
        public enum Kind
        {
            /// <summary>A checkbox, <see cref="Row.Value"/>.</summary>
            Toggle,
            /// <summary>A whole number field, <see cref="Row.Text"/>, with a unit after it.</summary>
            Number,
            /// <summary>A list, <see cref="Row.Options"/>.</summary>
            Choice
        }

        /// <summary>
        /// A setting.
        /// </summary>
        public sealed class Row
        {
            readonly SettingsForm form;
            readonly StoredSetting<bool> toggle;
            readonly NumberSetting number;
            readonly Func<Configuration, bool> enabled;
            readonly bool setByPreset;
            string text;

            // A toggle
            internal Row (SettingsForm form, StoredSetting<bool> setting, string label, bool setByPreset = false)
            {
                this.form = form;
                Kind = Kind.Toggle;
                Id = setting.Key;
                Label = label;
                toggle = setting;
                this.setByPreset = setByPreset;
            }

            // A whole number field
            internal Row (SettingsForm form, NumberSetting setting, string label, string unit, bool setByPreset = false,
                Func<Configuration, bool> enabled = null)
            {
                this.form = form;
                Kind = Kind.Number;
                Id = setting.Key;
                Label = label;
                Unit = unit;
                number = setting;
                MaxLength = setting.Max.ToString (CultureInfo.InvariantCulture).Length;
                this.setByPreset = setByPreset;
                this.enabled = enabled;
            }

            // The presets
            internal Row (SettingsForm form, string id, string label, IList<string> options)
            {
                this.form = form;
                Kind = Kind.Choice;
                Id = id;
                Label = label;
                Options = options;
            }

            /// <summary>
            /// The kind of control.
            /// </summary>
            public Kind Kind { get; private set; }

            /// <summary>
            /// An id for the control, unique in the form.
            /// </summary>
            public string Id { get; private set; }

            /// <summary>
            /// The label.
            /// </summary>
            public string Label { get; private set; }

            /// <summary>
            /// The unit of a number, drawn after its field.
            /// </summary>
            public string Unit { get; private set; }

            /// <summary>
            /// Whether the setting applies, and so can be changed. A setting a preset sets
            /// can be changed only while the custom entry of the presets is selected.
            /// </summary>
            public bool Enabled {
                get { return (!setByPreset || form.custom) && (enabled == null || enabled (form.Configuration)); }
            }

            /// <summary>
            /// The value of a toggle. A change is saved.
            /// </summary>
            public bool Value {
                get { return toggle.Get (form.Configuration); }
                set {
                    if (value == Value)
                        return;
                    toggle.Set (form.Configuration, value);
                    form.store.Save ();
                }
            }

            /// <summary>
            /// The text of a number field. A valid change is applied and saved.
            /// </summary>
            public string Text {
                get { return text; }
                set {
                    if (value == text)
                        return;
                    var truncated = Utils.Text.Truncate (value ?? string.Empty, MaxLength);
                    if (truncated == text)
                        return;
                    text = truncated;
                    uint parsed;
                    if (Parse (text, out parsed)) {
                        ErrorText = null;
                        number.Set (form.Configuration, parsed);
                        form.store.Save ();
                    } else {
                        ErrorText = Label + " must be a whole number" + (number.Max == uint.MaxValue ? string.Empty :
                            string.Format (CultureInfo.InvariantCulture, " from {0} to {1}", number.Min, number.Max));
                    }
                }
            }

            /// <summary>
            /// The longest text of a number field.
            /// </summary>
            public int MaxLength { get; private set; }

            /// <summary>
            /// Why the text of a number field is not valid, or null when it is.
            /// </summary>
            public string ErrorText { get; private set; }

            /// <summary>
            /// The entries of a list.
            /// </summary>
            public IList<string> Options { get; private set; }

            /// <summary>
            /// The selected entry of the presets: a preset, or the last entry, "Custom". The
            /// settings open on the preset they match, or on "Custom" when they match none.
            /// Selecting a preset applies it, and selecting "Custom" leaves the settings as
            /// they are for editing.
            /// </summary>
            public int Selected {
                get {
                    var current = form.Configuration.CurrentPreset;
                    return form.custom || current == null ? Options.Count - 1 : Configuration.Presets.IndexOf (current);
                }
                set {
                    if (value == Selected || value < 0 || value >= Options.Count)
                        return;
                    if (value == Options.Count - 1) {
                        form.custom = true;
                        return;
                    }
                    Configuration.Presets [value].Apply (form.Configuration);
                    form.store.Save ();
                    form.custom = false;
                    // The other fields keep their text, even text that is not valid
                    foreach (var row in form.Rows) {
                        if (row.setByPreset)
                            row.ShowValue ();
                    }
                }
            }

            internal void ShowValue ()
            {
                if (Kind != Kind.Number)
                    return;
                text = number.Get (form.Configuration).ToString (CultureInfo.InvariantCulture);
                ErrorText = null;
            }

            bool Parse (string value, out uint parsed)
            {
                return uint.TryParse (value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed) &&
                    parsed >= number.Min && parsed <= number.Max;
            }
        }

        const string MicrosecondsUnit = "us";
        const string FramesPerSecondUnit = "fps";

        readonly SettingsStore store;
        // Whether the custom entry of the presets is selected
        bool custom;

        internal SettingsForm (SettingsStore store)
        {
            this.store = store;
            // The presets' names, then the entry for settings that match none
            var presetNames = Configuration.Presets.Select (x => x.Name).Concat (new [] { "Custom" }).ToList ().AsReadOnly ();
            Rows = new List<Row> {
                new Row (this, StoredSettings.AutoStartServers, "Auto-start servers"),
                new Row (this, StoredSettings.AutoAcceptConnections, "Auto-accept new clients"),
                new Row (this, StoredSettings.ConfirmRemoveClient, "Confirm disconnecting a client"),
                new Row (this, StoredSettings.PauseServerWithGame, "Pause the server with the game"),
                new Row (this, StoredSettings.DebugLogging, "Debug logging"),
                new Row (this, StoredSettings.TickHoldTimeout, "Tick hold timeout", MicrosecondsUnit),
                // The rows below the preset are the settings a preset sets
                new Row (this, "preset", "Performance preset", presetNames),
                new Row (this, StoredSettings.AdaptiveRateControl, "Adaptive rate control", true),
                // The target applies only with adaptive rate control
                new Row (this, StoredSettings.TargetFrameRate, "Target frame rate", FramesPerSecondUnit, true, x => x.AdaptiveRateControl),
                new Row (this, StoredSettings.MaxTimePerFrame, "Max. time per frame", MicrosecondsUnit, true),
                new Row (this, StoredSettings.MaxCallWait, "Max. call wait", MicrosecondsUnit, true)
            }.AsReadOnly ();
            ShowLoadedSettings ();
        }

        Configuration Configuration {
            get { return store.Configuration; }
        }

        /// <summary>
        /// The settings, in order.
        /// </summary>
        public IList<Row> Rows { get; private set; }

        /// <summary>
        /// Set the text of the number fields from the settings, as loaded.
        /// </summary>
        internal void ShowLoadedSettings ()
        {
            custom = Configuration.CurrentPreset == null;
            foreach (var row in Rows)
                row.ShowValue ();
        }
    }
}
