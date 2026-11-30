using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace KRPC.Server.TCP
{
    /// <summary>
    /// Utilities for getting information about the TCP/IP network.
    /// </summary>
    static class NetworkInformation
    {
        static IEnumerable<NetworkInterface> Interfaces {
            get {
                try {
                    return NetworkInterface.GetAllNetworkInterfaces ().ToList ();
                } catch (NetworkInformationException) {
                    return new List<NetworkInterface> ();
                }
            }
        }

        /// <summary>
        /// Returns the IPv4 address of all local network interfaces.
        /// </summary>
        public static IEnumerable<IPAddress> LocalIPAddresses {
            get { return IPv4Addresses.Select (x => x.Address); }
        }

        // The IPv4 addresses of the local network interfaces
        static IEnumerable<UnicastIPAddressInformation> IPv4Addresses {
            get {
                foreach (var adapter in Interfaces) {
                    foreach (var information in adapter.GetIPProperties ().UnicastAddresses) {
                        if (information.Address.AddressFamily == AddressFamily.InterNetwork)
                            yield return information;
                    }
                }
            }
        }

        /// <summary>
        /// Returns the IPv4 subnet mask of the network interface with the given IPv4 address.
        /// </summary>
        public static IPAddress GetSubnetMask (IPAddress address)
        {
            foreach (var information in IPv4Addresses) {
                if (address.Equals (information.Address))
                    return information.IPv4Mask;
            }
            throw new ArgumentException ("Network interface with IPv4 address " + address + " does not exist.");
        }
    }
}
