namespace KRPC.Server.SerialIO
{
    /// <summary>
    /// Server over a serial port. The port carries one client's session at a time. A stalled
    /// message is dropped after 3 seconds, so that a client that resets can get back in.
    /// </summary>
    sealed class Server : Message.Server
    {
        /// <summary>
        /// Construct a server from a byte server
        /// </summary>
        public Server (IServer<IByteStream> innerServer) : base(innerServer)
        {
            StallTimeout = 3;
        }

        internal override Message.Connection CreateConnection (IClient<IByteStream> client)
        {
            return new Connection (this, client);
        }
    }
}
