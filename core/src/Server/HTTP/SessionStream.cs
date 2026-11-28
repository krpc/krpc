using KRPC.Utils;

namespace KRPC.Server.HTTP
{
    /// <summary>
    /// The calls of an HTTP server's session, one request per HTTP request.
    /// </summary>
    sealed class SessionStream : CallQueue
    {
        readonly Server server;

        public SessionStream (Server httpServer)
        {
            server = httpServer;
        }

        protected override void Poll ()
        {
            server.ReadRequests ();
        }

        public override void Disconnect (DisconnectReason reason, string message)
        {
            Logger.WriteLine ("HTTP: " + message, Logger.Severity.Warning);
        }

        /// <summary>
        /// Does nothing. The session ends when the server stops.
        /// </summary>
        public override void Close ()
        {
        }
    }
}
