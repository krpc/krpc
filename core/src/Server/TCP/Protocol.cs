using System.Collections.Generic;

namespace KRPC.Server.TCP
{
    /// <summary>
    /// Protocol Buffer messages over a TCP/IP connection.
    /// </summary>
    public sealed class Protocol : PortProtocol
    {
        /// <summary>
        /// The id of the protocol.
        /// </summary>
        public const string ProtocolId = "ProtocolBuffersOverTCP";

        /// <summary>
        /// The protocol, on port 50000 by default.
        /// </summary>
        public Protocol () : base ("tcpip_", 50000)
        {
        }

        /// <inheritdoc/>
        public override string Id {
            get { return ProtocolId; }
        }

        /// <inheritdoc/>
        public override string DisplayName {
            get { return "Protobuf over TCP/IP"; }
        }

        /// <inheritdoc/>
        public override string Name {
            get { return "TCP/IP Server"; }
        }

        /// <inheritdoc/>
        public override IMessageServer Create (IDictionary<string, string> settings)
        {
            return new Delimited.Server (CreateTCPServer (settings));
        }
    }
}
