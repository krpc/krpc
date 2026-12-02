using System;
using System.Collections.Generic;
using System.Linq;

namespace KRPC.Server
{
    /// <summary>
    /// A kRPC server.
    /// </summary>
    public sealed class Server
    {
        /// <summary>
        /// Identifier of the server.
        /// </summary>
        public Guid Id { get; private set; }

        /// <summary>
        /// Protocol of the server.
        /// </summary>
        public string Protocol { get; private set; }

        /// <summary>
        /// Name of the server.
        /// </summary>
        public string Name { get; set; }

        internal IMessageServer InnerServer { get; private set; }

        /// <summary>
        /// Construct a server, from a message server instance.
        /// </summary>
        public Server (Guid id, string protocol, string name, IMessageServer innerServer)
        {
            Id = id;
            Protocol = protocol;
            Name = name;
            InnerServer = innerServer;
        }

        /// <summary>
        /// Start the server
        /// </summary>
        public void Start ()
        {
            InnerServer.Start ();
            ClearStats ();
        }

        /// <summary>
        /// Stop the server
        /// </summary>
        public void Stop ()
        {
            InnerServer.Stop ();
        }

        /// <summary>
        /// The server's address.
        /// </summary>
        public string Address {
            get { return InnerServer.Address; }
        }

        /// <summary>
        /// Information about the server.
        /// </summary>
        public string Info {
            get { return InnerServer.Info; }
        }

        /// <summary>
        /// Split a line of <see cref="Info"/> into a name and a value, on its first
        /// <c>" = "</c>, or else its first <c>": "</c>. The name is null for a line with
        /// neither.
        /// </summary>
        public static KeyValuePair<string, string> SplitInfoLine (string line)
        {
            var separator = line.IndexOf (" = ", StringComparison.Ordinal);
            var separatorLength = 3;
            if (separator < 0) {
                separator = line.IndexOf (": ", StringComparison.Ordinal);
                separatorLength = 2;
            }
            if (separator < 0)
                return new KeyValuePair<string, string> (null, line);
            return new KeyValuePair<string, string> (
                line.Substring (0, separator), line.Substring (separator + separatorLength));
        }

        /// <summary>
        /// Whether the server is running.
        /// </summary>
        public bool Running {
            get { return InnerServer.Running; }
        }

        /// <summary>
        /// Returns a list of clients the server knows about. Note that they might
        /// not be connected to the server.
        /// </summary>
        public IEnumerable<IClient> Clients {
            get { return InnerServer.Clients.Cast <IClient> (); }
        }

        /// <summary>
        /// Get the total number of bytes read from the network.
        /// </summary>
        public ulong BytesRead {
            get { return InnerServer.BytesRead; }
        }

        /// <summary>
        /// Get the total number of bytes written to the network.
        /// </summary>
        public ulong BytesWritten {
            get { return InnerServer.BytesWritten; }
        }

        /// <summary>
        /// Clear the server statistics.
        /// </summary>
        public void ClearStats ()
        {
            InnerServer.ClearStats ();
        }
    }
}
