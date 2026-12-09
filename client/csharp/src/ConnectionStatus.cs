namespace KRPC.Client
{
    /// <summary>
    /// The status of the server's response to a connection request.
    /// </summary>
    // Note: the values are those of the protocol's ConnectionResponse.Status, which converts by a cast.
    public enum ConnectionStatus
    {
        /// <summary>
        /// The server accepted the connection.
        /// </summary>
        Ok = 0,
        /// <summary>
        /// The server failed to parse the connection request.
        /// </summary>
        MalformedMessage = 1,
        /// <summary>
        /// The connection request did not arrive in time.
        /// </summary>
        Timeout = 2,
        /// <summary>
        /// The server does not support the client's protocol version.
        /// </summary>
        WrongProtocolVersion = 4,
        /// <summary>
        /// The server denied the connection.
        /// </summary>
        Denied = 5
    }
}
