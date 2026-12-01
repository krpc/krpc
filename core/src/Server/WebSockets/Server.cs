using System.Text;

namespace KRPC.Server.WebSockets
{
    /// <summary>
    /// Server over websockets, with one message per binary websockets message.
    /// </summary>
    sealed class Server : Message.Server
    {
        /// <summary>
        /// Create a websockets server.
        /// </summary>
        public Server (IServer<IByteStream> server, AllowedOrigins origins) : base (server)
        {
            AllowedOrigins = origins;
        }

        /// <summary>
        /// The origins whose web pages may connect. A client that is not a web page sends no
        /// origin, and may always connect.
        /// </summary>
        internal AllowedOrigins AllowedOrigins { get; private set; }

        /// <summary>
        /// Server address.
        /// </summary>
        public override string Address {
            get { return "ws://" + base.Address; }
        }

        /// <summary>
        /// Append the allowed origins.
        /// </summary>
        public override void AppendSettings (StringBuilder text)
        {
            TCP.PortProtocol.AppendOrigins (text, Protocol.SettingsPrefix, AllowedOrigins);
        }

        internal override Message.Connection CreateConnection (IClient<IByteStream> client)
        {
            return new Connection (this, client);
        }
    }
}
