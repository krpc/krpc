using System;
using System.Collections.Generic;
using KRPC.Server.TCP;
using KRPC.Utils;

namespace KRPC.Server
{
    /// <summary>
    /// The model of a server window's form for editing a server.
    /// </summary>
    public sealed class ServerEdit
    {
        /// <summary>The label of the name field.</summary>
        public const string NameLabel = "Name";
        /// <summary>The longest name of a server.</summary>
        public const int NameMaxLength = 30;
        /// <summary>The label of the protocol list.</summary>
        public const string ProtocolLabel = "Protocol";
        /// <summary>The label of the field for an address entered by hand.</summary>
        public const string ManualAddressLabel = "Manual address";

        readonly IDictionary<string, string> settings;
        string name;
        // The keys of the address settings entered by hand
        readonly HashSet<string> manualAddresses = new HashSet<string> ();

        /// <summary>
        /// An edit of the given server, with a copy of its settings.
        /// </summary>
        public ServerEdit (Configuration.Server server)
        {
            Id = server.Id;
            Name = server.Name;
            Protocol = server.Descriptor;
            settings = new Dictionary<string, string> (server.Settings);
            AddressChoices = new AddressChoices ();
        }

        /// <summary>
        /// The id of the server.
        /// </summary>
        public Guid Id { get; private set; }

        /// <summary>
        /// The name of the server, at most <see cref="NameMaxLength"/> characters.
        /// </summary>
        public string Name {
            get { return name; }
            set { name = Text.Truncate (value, NameMaxLength); }
        }

        /// <summary>
        /// The protocol of the server.
        /// </summary>
        public ProtocolDescriptor Protocol { get; set; }

        /// <summary>
        /// The index of the protocol in <see cref="Configuration.ProtocolNames"/>. Setting it
        /// selects a protocol.
        /// </summary>
        public int SelectedProtocol {
            get { return Configuration.Protocols.IndexOf (Protocol); }
            set { Protocol = Configuration.Protocols [value]; }
        }

        /// <summary>
        /// The entries of the address combo boxes.
        /// </summary>
        public AddressChoices AddressChoices { get; private set; }

        /// <summary>
        /// The value of a setting, or its default when the server has none.
        /// </summary>
        public string Value (Setting setting)
        {
            return settings.GetValueOrDefault (setting.Key, setting.Default);
        }

        /// <summary>
        /// Set the value of a setting, at most its <see cref="Setting.MaxLength"/>
        /// characters.
        /// </summary>
        public void SetValue (Setting setting, string value)
        {
            // Drawn each frame, so an unchanged value returns before any allocation
            if (value == Value (setting))
                return;
            settings [setting.Key] = Text.Truncate (value, setting.MaxLength);
        }

        /// <summary>
        /// Why the value of a setting is not valid, or null when it is.
        /// </summary>
        public string ErrorText (Setting setting)
        {
            return setting.IsValid (Value (setting)) ? null : setting.ErrorText;
        }

        /// <summary>
        /// Whether the value of every setting is valid.
        /// </summary>
        public bool Valid {
            get {
                var all = Protocol.Settings;
                for (var i = 0; i < all.Count; i++) {
                    if (!all [i].IsValid (Value (all [i])))
                        return false;
                }
                return true;
            }
        }

        /// <summary>
        /// The index of the selected entry in a choice setting's <see cref="Setting.Options"/>,
        /// the first if the value is none of them.
        /// </summary>
        public int SelectedOption (Setting setting)
        {
            return Math.Max (0, setting.Options.IndexOf (Value (setting)));
        }

        /// <summary>
        /// Select an entry in a choice setting's <see cref="Setting.Options"/>.
        /// </summary>
        public void SelectOption (Setting setting, int index)
        {
            SetValue (setting, setting.Options [index]);
        }

        /// <summary>
        /// Whether an address setting is entered by hand, in the field labeled
        /// <see cref="ManualAddressLabel"/>.
        /// </summary>
        public bool IsManual (Setting setting)
        {
            return SelectedAddress (setting) == AddressChoices.Manual;
        }

        /// <summary>
        /// The index of the selected entry in <see cref="AddressChoices"/> for an address
        /// setting.
        /// </summary>
        public int SelectedAddress (Setting setting)
        {
            return manualAddresses.Contains (setting.Key) ? AddressChoices.Manual : AddressChoices.IndexOf (Value (setting));
        }

        /// <summary>
        /// Select an entry in <see cref="AddressChoices"/> for an address setting, and set
        /// the setting to its address.
        /// </summary>
        /// <returns>Whether the entry is for an address entered by hand.</returns>
        public bool SelectAddress (Setting setting, int index)
        {
            var listed = AddressChoices.Address (index);
            if (listed == null) {
                manualAddresses.Add (setting.Key);
                return true;
            }
            manualAddresses.Remove (setting.Key);
            SetValue (setting, listed);
            return false;
        }

        /// <summary>
        /// The edited server, or <c>null</c> if a setting is not valid.
        /// </summary>
        public Configuration.Server Save ()
        {
            if (!Valid)
                return null;
            return new Configuration.Server {
                Id = Id,
                Protocol = Protocol.Id,
                Name = Name,
                Settings = Protocol.Values (settings)
            };
        }
    }
}
