using System.Text;
using KRPC.Server;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// The drawing of a server's edit form, from its model in core.
    /// </summary>
    static class EditServer
    {
        /// <summary>
        /// The structure of the form: its protocol, and which address settings are typed by
        /// hand. The form is built again when it changes.
        /// </summary>
        internal static string Key (ServerEdit edit)
        {
            var key = new StringBuilder ("edit ");
            key.Append (edit.SelectedProtocol);
            var settings = edit.Protocol.Settings;
            for (var i = 0; i < settings.Count; i++) {
                var setting = settings [i];
                if (setting.Kind == SettingKind.Address)
                    key.Append (edit.IsManual (setting) ? " manual" : " chosen");
            }
            return key.ToString ();
        }

        /// <summary>
        /// Build the form in a row of the given width.
        /// </summary>
        internal static void Build (Transform parent, Bindings bindings, Form form, ServerEdit edit, float rowWidth)
        {
            var settings = edit.Protocol.Settings;
            var widths = new FormWidths (form);
            widths.FitLabel (ServerEdit.NameLabel);
            widths.FitCombo (ServerEdit.ProtocolLabel, Configuration.ProtocolNames);
            for (var i = 0; i < settings.Count; i++) {
                var setting = settings [i];
                switch (setting.Kind) {
                case SettingKind.Address:
                    widths.FitCombo (setting.Label, edit.AddressChoices.Names);
                    if (edit.IsManual (setting))
                        widths.FitLabel (ServerEdit.ManualAddressLabel);
                    break;
                case SettingKind.Choice:
                    widths.FitCombo (setting.Label, setting.OptionNames);
                    break;
                case SettingKind.Integer:
                    widths.FitNumber (setting.Label, null);
                    break;
                default:
                    widths.FitLabel (setting.Label);
                    break;
                }
            }
            var width = widths.Control (rowWidth, 1);

            form.TextField (form.Row (parent, ServerEdit.NameLabel), width, bindings, ServerEdit.NameMaxLength, false,
                () => edit.Name, x => edit.Name = x, () => true);
            form.Combo (form.Row (parent, ServerEdit.ProtocolLabel), width, bindings,
                () => Configuration.ProtocolNames, () => edit.SelectedProtocol, x => edit.SelectedProtocol = x);

            for (var i = 0; i < settings.Count; i++) {
                var setting = settings [i];
                var row = form.Row (parent, setting.Label);
                switch (setting.Kind) {
                case SettingKind.Address:
                    form.Combo (row, width, bindings,
                        () => edit.AddressChoices.Names, () => edit.SelectedAddress (setting), x => edit.SelectAddress (setting, x));
                    if (edit.IsManual (setting))
                        TextField (form.Row (parent, ServerEdit.ManualAddressLabel), width, bindings, form, edit, setting);
                    break;
                case SettingKind.Choice:
                    form.Combo (row, width, bindings,
                        () => setting.OptionNames, () => edit.SelectedOption (setting), x => edit.SelectOption (setting, x));
                    break;
                default:
                    TextField (row, width, bindings, form, edit, setting);
                    break;
                }
                form.Error (parent, bindings, () => edit.ErrorText (setting));
            }
        }

        static void TextField (Transform row, float width, Bindings bindings, Form form, ServerEdit edit, Setting setting)
        {
            form.TextField (row, width, bindings, setting.MaxLength, setting.Kind == SettingKind.Integer,
                () => edit.Value (setting), x => edit.SetValue (setting, x), () => edit.ErrorText (setting) == null);
        }
    }
}
