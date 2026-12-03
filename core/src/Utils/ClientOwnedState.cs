using System;
using System.Collections.Generic;

namespace KRPC.Utils
{
    /// <summary>
    /// Every collection of client-owned state, so that all of it can be released when no
    /// game is loaded.
    /// </summary>
    /// <remarks>
    /// The collections register here as they are created, as the addon that owns one
    /// exists only in the scenes it is declared for.
    /// </remarks>
    public static class ClientOwnedState
    {
        static readonly List<IClientOwnedCollection> collections =
            new List<IClientOwnedCollection> ();

        /// <summary>
        /// Add a collection, as it is created.
        /// </summary>
        public static void Register (IClientOwnedCollection collection)
        {
            collections.Add (collection);
        }

        /// <summary>
        /// Release the state of every collection, whoever owns it, including detached
        /// state that no sweep has released.
        /// </summary>
        /// <remarks>
        /// A failure in one collection is logged, and the rest are still released.
        /// </remarks>
        public static void ReleaseAll ()
        {
            foreach (var collection in collections) {
                Guarded (collection.Clear, "Failed to release client-owned state");
                Guarded (collection.ReleaseDetached, "Failed to release client-owned state");
            }
        }

        /// <summary>
        /// Release the state of the clients that have disconnected, from every collection.
        /// </summary>
        /// <remarks>
        /// For a game that sweeps every collection in one place. A failure in one collection
        /// is logged, and the rest are still swept.
        /// </remarks>
        public static void Sweep ()
        {
            // A loop with no delegate, as this runs every frame
            foreach (var collection in collections) {
                try {
                    collection.Sweep ();
                } catch (Exception exn) {
                    Logger.WriteLine ("Failed to release client-owned state; " + exn, Logger.Severity.Error);
                }
            }
        }

        /// <summary>
        /// Drop from every collection the entries for something the game has destroyed,
        /// after the object store's sweep.
        /// </summary>
        internal static void RemoveDestroyed ()
        {
            foreach (var collection in collections)
                Guarded (
                    collection.RemoveDestroyed,
                    "Failed to drop destroyed client-owned state");
        }

        static void Guarded (Action action, string failure)
        {
            try {
                action ();
            } catch (Exception exn) {
                // Catch everything: the action comes from a service and acts on state whose
                // game object may already be destroyed
                Logger.WriteLine (failure + "; " + exn, Logger.Severity.Error);
            }
        }
    }
}
