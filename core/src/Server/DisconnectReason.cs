namespace KRPC.Server
{
    /// <summary>
    /// The reason the server gives a client for ending its connection. The values are those
    /// of the reason in the protocol's disconnect message.
    /// </summary>
    public enum DisconnectReason
    {
        /// <summary>
        /// A normal close, or no more specific reason.
        /// </summary>
        Closed = 0,
        /// <summary>
        /// The server stopped.
        /// </summary>
        ServerStopped = 1,
        /// <summary>
        /// The player removed the client from the server window.
        /// </summary>
        Removed = 2,
        /// <summary>
        /// A message failed to parse, or a request failed to read.
        /// </summary>
        MalformedMessage = 3,
        /// <summary>
        /// A valid message the receiver did not expect.
        /// </summary>
        ProtocolError = 4,
        /// <summary>
        /// A partial message stalled.
        /// </summary>
        Timeout = 5
    }
}
