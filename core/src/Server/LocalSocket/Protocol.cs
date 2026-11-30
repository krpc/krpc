using System.Collections.Generic;

namespace KRPC.Server.LocalSocket
{
    /// <summary>
    /// Protocol Buffer messages over a local socket, for clients on the same machine.
    /// </summary>
    public sealed class Protocol : ProtocolDescriptor
    {
        /// <summary>
        /// The id of the protocol.
        /// </summary>
        public const string ProtocolId = "ProtocolBuffersOverLocalSocket";

        const string PathKey = "localsocket_path";

        readonly IList<Setting> settings = new List<Setting> {
            // The limit is on the bytes the path takes in a socket address, not on the
            // characters it is written with
            Setting.Text (
                PathKey, "Socket", LocalSocketServer.DefaultPath (), LocalSocketServer.MaximumPathLength,
                value => value.Length > 0 && LocalSocketServer.PathLength (value) <= LocalSocketServer.MaximumPathLength,
                "Socket path must not be empty, and must take at most " + LocalSocketServer.MaximumPathLength + " bytes")
        };

        /// <inheritdoc/>
        public override string Id {
            get { return ProtocolId; }
        }

        /// <inheritdoc/>
        public override string DisplayName {
            get { return "Protobuf over local socket"; }
        }

        /// <inheritdoc/>
        public override string Name {
            get { return "Local Socket Server"; }
        }

        /// <inheritdoc/>
        public override IList<Setting> Settings {
            get { return settings; }
        }

        /// <inheritdoc/>
        public override IMessageServer Create (IDictionary<string, string> settings)
        {
            return new Delimited.Server (new LocalSocketServer (Value (settings, PathKey)));
        }
    }
}
