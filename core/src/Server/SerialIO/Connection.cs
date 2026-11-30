namespace KRPC.Server.SerialIO
{
    /// <summary>
    /// A connection over a serial port. A serial line has no connect or disconnect, so a
    /// session that ends leaves the connection waiting for a new connection request.
    /// </summary>
    sealed class Connection : Delimited.Connection
    {
        public Connection (Message.Server server, IClient<IByteStream> client) : base (server, client)
        {
        }

        protected override bool EndsByClosing {
            get { return false; }
        }
    }
}
