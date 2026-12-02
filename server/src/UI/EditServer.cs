using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Server.TCP;
using UnityEngine;

namespace KRPC.UI
{
    sealed class EditServer
    {
        readonly MainWindow window;
        readonly Guid id;

        const int nameMaxLength = 30;
        const float labelWidth = 90f;
        const string protocolLabelText = "Protocol:";
        static readonly IList<ProtocolDescriptor> protocols = Configuration.Protocols;
        static readonly string[] protocolNames = protocols.Select (x => x.DisplayName).ToArray ();

        // Editable fields
        ProtocolDescriptor protocol;
        string name;
        readonly IDictionary<string, string> settings;
        // The keys of the address settings entered by hand
        readonly HashSet<string> manualAddresses = new HashSet<string> ();
        readonly AddressChoices addressChoices = new AddressChoices ();

        // Unique identifiers for the combo boxes, so that they do not collide with
        // the combo boxes of other servers being edited at the same time. These must
        // be stable across frames, so they cannot be constructed inline in Draw ().
        readonly object protocolComboId = new object ();
        readonly Dictionary<string, object> comboIds = new Dictionary<string, object> ();

        // How far each text field has been scrolled sideways, by setting key. The field is a
        // window onto its value that follows the caret
        readonly Dictionary<string, float> scrolls = new Dictionary<string, float> ();
        // The names of the text fields, by setting key
        readonly Dictionary<string, string> controlNames = new Dictionary<string, string> ();

        public EditServer (MainWindow mainWindow, Configuration.Server server)
        {
            window = mainWindow;
            id = server.Id;
            name = server.Name;
            protocol = server.Descriptor;
            settings = new Dictionary<string,string>(server.Settings);
        }

        public void DrawName ()
        {
            name = GUILayout.TextField (name, nameMaxLength, window.stretchyTextFieldStyle);
        }

        // A fixed-width field label, so every field in the form starts at the same
        // column and the (stretchy) fields all end up the same width.
        void DrawFieldLabel (string text)
        {
            GUILayout.Label (text, window.labelStyle, GUILayout.Width (labelWidth * GameSettings.UI_SCALE));
        }

        object ComboId (string key)
        {
            object comboId;
            if (!comboIds.TryGetValue (key, out comboId))
                comboIds [key] = comboId = new object ();
            return comboId;
        }

        string ControlName (string key)
        {
            string controlName;
            if (!controlNames.TryGetValue (key, out controlName))
                controlNames [key] = controlName = key + " " + id;
            return controlName;
        }

        public void Draw ()
        {
            GUILayout.BeginHorizontal ();
            DrawFieldLabel (protocolLabelText);
            protocol = protocols [GUILayoutExtensions.ComboBox (protocolComboId, protocols.IndexOf (protocol), protocolNames, window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle)];
            GUILayout.EndHorizontal ();

            foreach (var setting in protocol.Settings) {
                if (!settings.ContainsKey (setting.Key))
                    settings [setting.Key] = setting.Default;
                GUILayout.BeginHorizontal ();
                DrawFieldLabel (setting.Label + ":");
                settings [setting.Key] = DrawSetting (setting, settings [setting.Key]);
                GUILayout.EndHorizontal ();
            }
        }

        string DrawSetting (Setting setting, string value)
        {
            var valid = setting.IsValid (value);
            switch (setting.Kind) {
            case SettingKind.Address:
                return DrawAddress (setting, value, valid);
            case SettingKind.Integer:
                return GUILayoutExtensions.FilterDigits (GUILayoutExtensions.ValidatedTextField (
                    value, setting.MaxLength, window.stretchyTextFieldStyle, valid, window.errorColor));
            case SettingKind.Choice:
                return setting.Options [GUILayoutExtensions.ComboBox (
                    ComboId (setting.Key), Math.Max (0, setting.Options.IndexOf (value)), setting.OptionNames,
                    window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle)];
            default:
                float scroll;
                scrolls.TryGetValue (setting.Key, out scroll);
                value = GUILayoutExtensions.ValidatedScrollingTextField (
                    ControlName (setting.Key), value, ref scroll, setting.MaxLength,
                    window.stretchyTextFieldStyle, valid, window.errorColor);
                scrolls [setting.Key] = scroll;
                return value;
            }
        }

        string DrawAddress (Setting setting, string address, bool valid)
        {
            var selected = manualAddresses.Contains (setting.Key) ? addressChoices.Manual : addressChoices.IndexOf (address);
            selected = GUILayoutExtensions.ComboBox (ComboId (setting.Key), selected, addressChoices.Names, window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle);
            var listed = addressChoices.Address (selected);
            if (listed != null) {
                manualAddresses.Remove (setting.Key);
                return listed;
            }
            manualAddresses.Add (setting.Key);
            return GUILayoutExtensions.FilterDigitsAndPeriods (GUILayoutExtensions.ValidatedTextField (
                address, setting.MaxLength, window.stretchyTextFieldStyle, valid, window.errorColor));
        }

        public Configuration.Server Save ()
        {
            var errors = protocol.Errors (settings);
            if (errors.Count > 0) {
                window.Errors [id] = errors;
                return null;
            }
            window.Errors.Remove (id);
            return new Configuration.Server {
                Id = id,
                Protocol = protocol.Id,
                Name = name,
                Settings = protocol.Values (settings)
            };
        }
    }
}
