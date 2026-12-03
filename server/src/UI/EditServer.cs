using System.Collections.Generic;
using KRPC.Server;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// The drawing of a server's edit form, from its model in core.
    /// </summary>
    sealed class EditServer
    {
        readonly MainWindow window;

        const float labelWidth = 90f;

        // Identifiers for the combo boxes, so that they do not collide with the combo boxes of
        // other servers being edited at the same time
        readonly object protocolComboId = new object ();
        readonly ComboIds comboIds = new ComboIds ();

        // How far each text field has been scrolled sideways, by setting key. The field is a
        // window onto its value that follows the caret
        readonly Dictionary<string, float> scrolls = new Dictionary<string, float> ();
        // The names of the text fields, by setting key
        readonly Dictionary<string, string> controlNames = new Dictionary<string, string> ();

        public EditServer (MainWindow mainWindow, ServerEdit edit)
        {
            window = mainWindow;
            Edit = edit;
        }

        /// <summary>
        /// The model of the form.
        /// </summary>
        public ServerEdit Edit { get; private set; }

        public void DrawName ()
        {
            Edit.Name = GUILayout.TextField (Edit.Name, ServerEdit.NameMaxLength, window.stretchyTextFieldStyle);
        }

        // A fixed-width field label, so every field in the form starts at the same
        // column and the (stretchy) fields all end up the same width.
        void DrawFieldLabel (string text)
        {
            GUILayout.Label (text, window.labelStyle, GUILayout.Width (labelWidth * GameSettings.UI_SCALE));
        }

        string ControlName (string key)
        {
            string controlName;
            if (!controlNames.TryGetValue (key, out controlName))
                controlNames [key] = controlName = key + " " + Edit.Id;
            return controlName;
        }

        public void Draw ()
        {
            GUILayout.BeginHorizontal ();
            DrawFieldLabel (ServerEdit.ProtocolLabel);
            Edit.SelectedProtocol = GUILayoutExtensions.ComboBox (protocolComboId, Edit.SelectedProtocol, Configuration.ProtocolNames,
                window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle);
            GUILayout.EndHorizontal ();

            var settings = Edit.Protocol.Settings;
            for (var i = 0; i < settings.Count; i++) {
                var setting = settings [i];
                GUILayout.BeginHorizontal ();
                DrawFieldLabel (setting.Label);
                DrawSetting (setting);
                GUILayout.EndHorizontal ();
                if (setting.Kind == SettingKind.Address && Edit.IsManual (setting)) {
                    GUILayout.BeginHorizontal ();
                    DrawFieldLabel (ServerEdit.ManualAddressLabel);
                    DrawTextField (setting);
                    GUILayout.EndHorizontal ();
                }
                var error = Edit.ErrorText (setting);
                if (error != null)
                    window.DrawError (error);
            }
        }

        void DrawSetting (Setting setting)
        {
            switch (setting.Kind) {
            case SettingKind.Address:
                Edit.SelectAddress (setting, GUILayoutExtensions.ComboBox (
                    comboIds [setting.Key], Edit.SelectedAddress (setting), Edit.AddressChoices.Names,
                    window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle));
                break;
            case SettingKind.Choice:
                Edit.SelectOption (setting, GUILayoutExtensions.ComboBox (
                    comboIds [setting.Key], Edit.SelectedOption (setting), setting.OptionNames,
                    window.buttonStyle, window.comboOptionsStyle, window.comboOptionStyle));
                break;
            default:
                DrawTextField (setting);
                break;
            }
        }

        void DrawTextField (Setting setting)
        {
            var value = Edit.Value (setting);
            float scroll;
            scrolls.TryGetValue (setting.Key, out scroll);
            value = GUILayoutExtensions.ValidatedScrollingTextField (
                ControlName (setting.Key), value, ref scroll, setting.MaxLength,
                window.stretchyTextFieldStyle, Edit.ErrorText (setting) == null, window.errorColor);
            scrolls [setting.Key] = scroll;
            if (setting.Kind == SettingKind.Integer)
                value = Utils.Text.Digits (value);
            Edit.SetValue (setting, value);
        }
    }
}
