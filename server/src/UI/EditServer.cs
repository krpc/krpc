using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using UnityEngine;

namespace KRPC.UI
{
    sealed class EditServer
    {
        readonly MainWindow window;
        readonly ServerEdit edit;

        const int nameMaxLength = 30;
        const float labelWidth = 90f;
        const string protocolLabelText = "Protocol:";
        static readonly IList<ProtocolDescriptor> protocols = Configuration.Protocols;
        static readonly string[] protocolNames = protocols.Select (x => x.DisplayName).ToArray ();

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
            edit = new ServerEdit (server);
        }

        public void DrawName ()
        {
            edit.Name = GUILayout.TextField (edit.Name, nameMaxLength, window.stretchyTextFieldStyle);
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
                controlNames [key] = controlName = key + " " + edit.Id;
            return controlName;
        }

        public void Draw ()
        {
            GUILayout.BeginHorizontal ();
            DrawFieldLabel (protocolLabelText);
            edit.Protocol = protocols [GUILayoutExtensions.ComboBox (protocolComboId, protocols.IndexOf (edit.Protocol), protocolNames, window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle)];
            GUILayout.EndHorizontal ();

            foreach (var setting in edit.Protocol.Settings) {
                GUILayout.BeginHorizontal ();
                DrawFieldLabel (setting.Label + ":");
                edit.SetValue (setting, DrawSetting (setting, edit.Value (setting)));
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
            var selected = GUILayoutExtensions.ComboBox (ComboId (setting.Key), edit.SelectedAddress (setting), edit.AddressChoices.Names, window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle);
            if (!edit.SelectAddress (setting, selected))
                return edit.Value (setting);
            return GUILayoutExtensions.FilterDigitsAndPeriods (GUILayoutExtensions.ValidatedTextField (
                address, setting.MaxLength, window.stretchyTextFieldStyle, valid, window.errorColor));
        }

        public Configuration.Server Save ()
        {
            IList<string> errors;
            var server = edit.Save (out errors);
            if (server == null)
                window.Errors [edit.Id] = errors;
            else
                window.Errors.Remove (edit.Id);
            return server;
        }
    }
}
