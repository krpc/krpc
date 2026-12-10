namespace KRPC.Client
{
    /// <summary>
    /// The reason the server gave when it ended a connection.
    /// </summary>
    // Note: the values are those of the protocol's Disconnect.Reason, which converts by a cast.
    public enum DisconnectReason
    {
        /// <summary>
        /// The other end closed the connection.
        /// </summary>
        Closed = 0,
        /// <summary>
        /// The server stopped.
        /// </summary>
        ServerStopped = 1,
        /// <summary>
        /// The connection was removed from the server.
        /// </summary>
        Removed = 2,
        /// <summary>
        /// A message failed to parse.
        /// </summary>
        MalformedMessage = 3,
        /// <summary>
        /// A message broke the protocol.
        /// </summary>
        ProtocolError = 4,
        /// <summary>
        /// A message did not arrive in time.
        /// </summary>
        Timeout = 5
    }
}
