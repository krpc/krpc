using System.Collections.Generic;
using KRPC.Server.TCP;

namespace KRPC.Server.WebSockets
{
    /// <summary>
    /// Protocol Buffer messages over a WebSockets connection.
    /// </summary>
    public sealed class Protocol : PortProtocol
    {
        /// <summary>
        /// The prefix of the protocol's setting keys.
        /// </summary>
        internal const string SettingsPrefix = "ws_";

        /// <summary>
        /// The id of the protocol.
        /// </summary>
        public const string ProtocolId = "ProtocolBuffersOverWebsockets";

        /// <summary>
        /// The protocol, on port 50001 by default, allowing pages served from a loopback
        /// address.
        /// </summary>
        public Protocol () : base (SettingsPrefix, 50001, "localhost")
        {
        }

        /// <inheritdoc/>
        public override string Id {
            get { return ProtocolId; }
        }

        /// <inheritdoc/>
        public override string DisplayName {
            get { return "Protobuf over WebSockets"; }
        }

        /// <inheritdoc/>
        public override string Name {
            get { return "WebSockets Server"; }
        }

        /// <inheritdoc/>
        public override string NoOriginsText {
            get { return "No web pages"; }
        }

        /// <inheritdoc/>
        public override IMessageServer Create (IDictionary<string, string> settings)
        {
            return new Server (CreateTCPServer (settings), AllowedOrigins (settings));
        }
    }
}
