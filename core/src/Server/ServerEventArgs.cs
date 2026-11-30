using System;

namespace KRPC.Server
{
    /// <summary>
    /// Arguments passed to a server event.
    /// </summary>
    public class ServerEventArgs : EventArgs
    {
        /// <summary>
        /// The event for the given server.
        /// </summary>
        public ServerEventArgs (Server server)
        {
            Server = server;
        }

        /// <summary>
        /// The server.
        /// </summary>
        public Server Server { get; }
    }
}
