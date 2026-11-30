
namespace KRPC.Server
{
    /// <summary>
    /// Arguments passed to a client requesting connection event
    /// </summary>
    public sealed class ClientRequestingConnectionEventArgs : ClientEventArgs
    {
        /// <summary>
        /// The request.
        /// </summary>
        public ClientConnectionRequest Request { get; private set; }

        internal ClientRequestingConnectionEventArgs (IClient client, ClientConnectionRequest request) : base (client)
        {
            Request = request;
        }
    }

    /// <summary>
    /// Arguments passed to a client requesting connection event
    /// </summary>
    public sealed class ClientRequestingConnectionEventArgs<TStream> : ClientEventArgs<TStream>
        where TStream : IStream
    {
        /// <summary>
        /// The request.
        /// </summary>
        public ClientConnectionRequest Request { get; private set; }

        /// <summary>
        /// The event for the given client.
        /// </summary>
        public ClientRequestingConnectionEventArgs (IClient<TStream> client) : base (client)
        {
            Request = new ClientConnectionRequest ();
        }
    }
}
