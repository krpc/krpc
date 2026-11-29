using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace KRPC.Server.TCP
{
    /// <summary>
    /// The entries of a server window's address combo box: the loopback address, any
    /// address, the addresses of the network interfaces, and "Manual" for an address
    /// entered by hand.
    /// </summary>
    public sealed class AddressChoices
    {
        readonly List<string> addresses;

        /// <summary>
        /// The entries for the current network interfaces.
        /// </summary>
        public AddressChoices ()
        {
            var loopback = IPAddress.Loopback.ToString ();
            var any = IPAddress.Any.ToString ();
            addresses = new List<string> { loopback, any };
            addresses.AddRange (NetworkInformation.LocalIPAddresses.Select (x => x.ToString ())
                .Where (x => x != loopback && x != any));
            addresses.Add (null);
            var names = new List<string> { "localhost", "Any" };
            names.AddRange (addresses.Skip (2).Take (addresses.Count - 3));
            names.Add ("Manual");
            Names = names;
        }

        /// <summary>
        /// The text of each entry.
        /// </summary>
        public IList<string> Names { get; private set; }

        /// <summary>
        /// The index of the "Manual" entry.
        /// </summary>
        public int Manual {
            get { return addresses.Count - 1; }
        }

        /// <summary>
        /// The index of the entry for an address, or <see cref="Manual"/> for an address
        /// with no entry.
        /// </summary>
        public int IndexOf (string address)
        {
            var index = address == null ? -1 : addresses.IndexOf (address);
            return index < 0 ? Manual : index;
        }

        /// <summary>
        /// The address of an entry, or null for <see cref="Manual"/>.
        /// </summary>
        public string Address (int index)
        {
            return addresses [index];
        }
    }
}
