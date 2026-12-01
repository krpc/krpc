using System.Collections.Generic;
using KRPC.Server.TCP;

namespace KRPC.Server.HTTP
{
    /// <summary>
    /// Calls as HTTP requests with JSON bodies, all of them on one client that lasts while
    /// the server runs.
    /// </summary>
    public sealed class Protocol : PortProtocol
    {
        /// <summary>
        /// The prefix of the protocol's setting keys.
        /// </summary>
        internal const string SettingsPrefix = "http_";

        /// <summary>
        /// The id of the protocol.
        /// </summary>
        public const string ProtocolId = "JSONOverHTTP";

        /// <summary>
        /// The protocol, on port 50003 by default. It allows no other origins, as it allows
        /// the pages it serves itself.
        /// </summary>
        public Protocol () : base (SettingsPrefix, 50003, string.Empty)
        {
        }

        /// <inheritdoc/>
        public override string Id {
            get { return ProtocolId; }
        }

        /// <inheritdoc/>
        public override string DisplayName {
            get { return "JSON over HTTP"; }
        }

        /// <inheritdoc/>
        public override string Name {
            get { return "HTTP Server"; }
        }

        /// <summary>
        /// The requests share one internal client, so there are no clients to list.
        /// </summary>
        public override bool ListsClients {
            get { return false; }
        }

        /// <inheritdoc/>
        public override string NoOriginsText {
            get { return "Same origin only"; }
        }

        /// <inheritdoc/>
        public override IMessageServer Create (IDictionary<string, string> settings)
        {
            return new Server (CreateTCPServer (settings), AllowedOrigins (settings));
        }
    }
}
