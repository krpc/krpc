using System;
using System.Runtime.CompilerServices;
using KRPC.Service;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Utils
{
    /// <summary>
    /// Removes service objects for game objects that no longer exist from the object store.
    /// </summary>
    public static class ObjectSweep
    {
        static int lastSignature;

        /// <summary>
        /// Sweep the object store if the vehicles or their parts have changed since the last
        /// call, or a save has loaded. Called by the server before each update.
        /// </summary>
        public static void Update ()
        {
            var signature = Signature ();
            if (signature == lastSignature && !GameState.SweepPending)
                return;
            lastSignature = signature;
            Sweep ();
        }

        /// <summary>
        /// Sweep the object store now, if a sweep is pending. Called after an RPC removes
        /// objects, so that the client's next call through one of them raises an object
        /// destroyed exception.
        /// </summary>
        /// <remarks>
        /// The service objects rely on the store to raise for a removed object, and a
        /// client's next call can come in the same server update.
        /// </remarks>
        internal static void Flush ()
        {
            if (GameState.SweepPending)
                Sweep ();
        }

        static void Sweep ()
        {
            GameState.Sweep ();
            // Then the client-owned entries for objects the game destroyed
            ClientOwnedState.RemoveDestroyed ();
        }

        // Changes when a vehicle is added or removed, a save replaces the vehicles, or a
        // vehicle gains or loses parts
        static int Signature ()
        {
            var system = Universe.CurrentSystem;
            if (system == null)
                return 0;
            var hash = new HashCode ();
            foreach (var astronomical in system.All.AsSpan ()) {
                if (astronomical is not global::KSA.Vehicle vehicle)
                    continue;
                hash.Add (RuntimeHelpers.GetHashCode (vehicle));
                hash.Add (vehicle.Parts.Count);
            }
            return hash.ToHashCode ();
        }
    }
}
