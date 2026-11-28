using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Server.TCP;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// The form for editing a server's settings, drawn in place of its details.
    /// </summary>
    sealed class EditServer
    {
        static readonly IList<ProtocolDescriptor> Protocols = Configuration.Protocols;
        static readonly string [] ProtocolNames = Protocols.Select (x => x.DisplayName).ToArray ();

        readonly Guid id;
        readonly AddressChoices addressChoices = new AddressChoices ();
        ProtocolDescriptor protocol;
        string name;
        // The keys of the address settings entered by hand
        readonly HashSet<string> manualAddresses = new HashSet<string> ();
        readonly Dictionary<string, string> settings;

        public EditServer (Configuration.Server server)
        {
            id = server.Id;
            name = server.Name;
            protocol = server.Descriptor;
            settings = new Dictionary<string, string> (server.Settings);
        }

        public void Draw ()
        {
            ConsoleWindow.DrawTextRow ("Name", "name", ref name, false, false);
            var selected = Protocols.IndexOf (protocol);
            if (ConsoleWindow.DrawComboRow ("Protocol", "protocol", ProtocolNames, ref selected))
                protocol = Protocols [selected];
            foreach (var setting in protocol.Settings) {
                var value = settings.GetValueOrDefault (setting.Key, setting.Default);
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
                settings [setting.Key] = value;
            }
        }

        string DrawAddress (Setting setting, string address)
        {
            var selected = manualAddresses.Contains (setting.Key) ? addressChoices.Manual : addressChoices.IndexOf (address);
            var changed = ConsoleWindow.DrawComboRow (setting.Label, setting.Key, addressChoices.Names, ref selected);
            var listed = addressChoices.Address (selected);
            if (listed == null) {
                manualAddresses.Add (setting.Key);
                ConsoleWindow.DrawTextRow ("Manual " + setting.Label.ToLowerInvariant (), "manual_" + setting.Key, ref address, !setting.IsValid (address), false);
            } else if (changed) {
                manualAddresses.Remove (setting.Key);
                address = listed;
            }
            return address;
        }

        /// <summary>
        /// The edited server, or <c>null</c> after adding its errors to <paramref name="errors"/>.
        /// </summary>
        public Configuration.Server Save (IList<string> errors)
        {
            errors.Clear ();
            foreach (var error in protocol.Errors (settings))
                errors.Add (error);
            if (errors.Count > 0)
                return null;
            return new Configuration.Server {
                Id = id,
                Protocol = protocol.Id,
                Name = name,
                Settings = protocol.Values (settings)
            };
        }
    }
}
