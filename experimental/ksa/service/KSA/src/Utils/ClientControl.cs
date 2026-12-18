using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using KRPC.Server;
using KRPC.Service;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Utils
{
    /// <summary>
    /// The vehicles whose controls a client set, for each connected client. The game holds
    /// the controls of a probe without signal, shutting its engines off and its auto-pilot
    /// down each update. The server skips that hold for these vehicles, so clients control
    /// them without signal.
    /// </summary>
    public static class ClientControl
    {
        static readonly Dictionary<Guid, ConditionalWeakTable<Vehicle, object>> clients =
            new Dictionary<Guid, ConditionalWeakTable<Vehicle, object>> ();
        static readonly object marked = new object ();

        /// <summary>
        /// Record that the calling client set the vehicle's controls.
        /// </summary>
        public static void Set (Vehicle vehicle)
        {
            clients.GetOrAdd (CallContext.Client.Guid, _ => new ConditionalWeakTable<Vehicle, object> ())
                .AddOrUpdate (vehicle, marked);
        }

        /// <summary>
        /// Whether a connected client set the vehicle's controls.
        /// </summary>
        public static bool IsSet (Vehicle vehicle)
        {
            foreach (var vehicles in clients.Values) {
                if (vehicles.TryGetValue (vehicle, out _))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Forget the vehicles a client set the controls of, once it disconnects.
        /// </summary>
        public static void Release (IClient client)
        {
            clients.Remove (client.Guid);
        }
    }
}
