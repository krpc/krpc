using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

namespace KRPC.Server.TCP
{
    /// <summary>
    /// A protocol that listens on a TCP/IP address and port, with setting keys that start
    /// with its prefix.
    /// </summary>
    public abstract class PortProtocol : ProtocolDescriptor
    {
        readonly string prefix;
        readonly string originsKey;
        readonly IList<Setting> settings;

        /// <summary>
        /// A protocol with the given setting key prefix and default port. A non-null
        /// <paramref name="defaultOrigins"/> adds the origins setting, with that default.
        /// </summary>
        protected PortProtocol (string settingsPrefix, ushort defaultPort, string defaultOrigins = null)
        {
            prefix = settingsPrefix;
            settings = new List<Setting> {
                Setting.Address (prefix + "address", IPAddress.Loopback.ToString ()),
                Setting.Port (prefix + "port", defaultPort)
            };
            if (defaultOrigins != null) {
                originsKey = OriginsKey (prefix);
                settings.Add (Setting.Text (
                    originsKey, "Origins", defaultOrigins, 1024, KRPC.Server.AllowedOrigins.IsValid,
                    "Origins must be \"*\", or a comma-separated list of \"localhost\" and origins such as \"http://example.com:8080\""));
            }
        }

        /// <summary>
        /// The key of the origins setting of a protocol with the given setting key prefix.
        /// </summary>
        internal static string OriginsKey (string settingsPrefix)
        {
            return settingsPrefix + "allowed_origins";
        }

        /// <summary>
        /// Append the origins setting of a protocol with the given setting key prefix to a
        /// settings log line.
        /// </summary>
        internal static void AppendOrigins (StringBuilder text, string settingsPrefix, AllowedOrigins origins)
        {
            text.Append (", ").Append (OriginsKey (settingsPrefix)).Append (" = ").Append (origins);
        }

        /// <inheritdoc/>
        public override IList<Setting> Settings {
            get { return settings; }
        }

        /// <inheritdoc/>
        public override string AllowedOriginsKey {
            get { return originsKey; }
        }

        /// <summary>
        /// The address the server listens on. An invalid setting is the loopback address.
        /// </summary>
        protected IPAddress Address (IDictionary<string, string> values)
        {
            IPAddress address;
            return IPAddress.TryParse (Value (values, prefix + "address"), out address) ? address : IPAddress.Loopback;
        }

        /// <summary>
        /// The port the server listens on. An invalid setting is zero, which picks a free port.
        /// </summary>
        protected ushort Port (IDictionary<string, string> values)
        {
            ushort port;
            ushort.TryParse (Value (values, prefix + "port"), NumberStyles.None, CultureInfo.InvariantCulture, out port);
            return port;
        }

        /// <summary>
        /// The TCP/IP server the protocol listens with.
        /// </summary>
        internal TCPServer CreateTCPServer (IDictionary<string, string> values)
        {
            return new TCPServer (Address (values), Port (values));
        }
    }
}
