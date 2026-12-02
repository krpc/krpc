using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The form for editing a server's settings, drawn in place of its details.
    /// </summary>
    sealed class EditServer
    {
        static readonly IList<ProtocolDescriptor> Protocols = Configuration.Protocols;
        static readonly string [] ProtocolNames = Protocols.Select (x => x.DisplayName).ToArray ();

        readonly ServerEdit edit;

        public EditServer (Configuration.Server server)
        {
            edit = new ServerEdit (server);
        }

        public void Draw ()
        {
            var name = edit.Name;
            ConsoleWindow.DrawTextRow ("Name", "name", ref name, false, false);
            edit.Name = name;
            var selected = Protocols.IndexOf (edit.Protocol);
            if (ConsoleWindow.DrawComboRow ("Protocol", "protocol", ProtocolNames, ref selected))
                edit.Protocol = Protocols [selected];
            foreach (var setting in edit.Protocol.Settings) {
                var value = edit.Value (setting);
                switch (setting.Kind) {
                case SettingKind.Address:
                    value = DrawAddress (setting, value);
                    break;
                case SettingKind.Choice:
                    var option = Math.Max (0, setting.Options.IndexOf (value));
                    ConsoleWindow.DrawComboRow (setting.Label, setting.Key, setting.OptionNames, ref option);
                    value = setting.Options [option];
                    break;
                default:
                    ConsoleWindow.DrawTextRow (setting.Label, setting.Key, ref value, !setting.IsValid (value), setting.Kind == SettingKind.Integer);
                    break;
                }
                edit.SetValue (setting, value);
            }
        }

        string DrawAddress (Setting setting, string address)
        {
            var selected = edit.SelectedAddress (setting);
            ConsoleWindow.DrawComboRow (setting.Label, setting.Key, edit.AddressChoices.Names, ref selected);
            if (!edit.SelectAddress (setting, selected))
                return edit.Value (setting);
            ConsoleWindow.DrawTextRow ("Manual " + setting.Label.ToLowerInvariant (), "manual_" + setting.Key, ref address, !setting.IsValid (address), false);
            return address;
        }

        /// <summary>
        /// The edited server, or <c>null</c> after adding its errors to <paramref name="errors"/>.
        /// </summary>
        public Configuration.Server Save (IList<string> errors)
        {
            var server = edit.Save (out var settingErrors);
            errors.Clear ();
            foreach (var error in settingErrors)
                errors.Add (error);
            return server;
        }
    }
}
