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
        readonly IDictionary<string, string> settings;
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
        /// The name of the server.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The protocol of the server.
        /// </summary>
        public ProtocolDescriptor Protocol { get; set; }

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
        /// Set the value of a setting.
        /// </summary>
        public void SetValue (Setting setting, string value)
        {
            settings [setting.Key] = value;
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
        /// <param name="errors">The error text of each setting that is not valid.</param>
        public Configuration.Server Save (out IList<string> errors)
        {
            errors = Protocol.Errors (settings);
            if (errors.Count > 0)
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
