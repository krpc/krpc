using System.Collections.Generic;
using KRPC.Server;

namespace KRPC.Utils
{
    /// <summary>
    /// Connectivity checks for clients, cached per frame so that many collections
    /// sweeping many entries do not repeatedly poll the same socket.
    /// </summary>
    /// <remarks>
    /// The frame ends at <see cref="Core.EndFrame()" />, or at each server update for a
    /// host that never calls it.
    /// </remarks>
    public static class ClientConnections
    {
        static readonly IDictionary<IClient, bool> cache = new Dictionary<IClient, bool> ();

        /// <summary>
        /// Whether the given client has disconnected. A null client (for state set
        /// from in-game code rather than by an RPC) is never considered disconnected.
        /// </summary>
        public static bool Disconnected (IClient client)
        {
            if (client == null)
                return false;
            bool connected;
            if (!cache.TryGetValue (client, out connected)) {
                connected = client.Connected;
                cache [client] = connected;
            }
            return !connected;
        }

        /// <summary>
        /// Forget the answers cached in the frame that has ended.
        /// </summary>
        internal static void EndFrame ()
        {
            cache.Clear ();
        }
    }
}
