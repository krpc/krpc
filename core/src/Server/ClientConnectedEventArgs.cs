namespace KRPC.Server
{
    /// <summary>
    /// Arguments passed to a client connected event
    /// </summary>
    public sealed class ClientConnectedEventArgs : ClientEventArgs
    {
        internal ClientConnectedEventArgs (IClient client) : base (client)
        {
        }
    }

    /// <summary>
    /// Arguments passed to a client connected event
    /// </summary>
    public sealed class ClientConnectedEventArgs<TStream> : ClientEventArgs<TStream>
        where TStream : IStream
    {
        /// <summary>
        /// The event for the given client.
        /// </summary>
        public ClientConnectedEventArgs (IClient<TStream> client) : base (client)
        {
        }
    }
}
