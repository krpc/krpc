using KRPC.Utils;

namespace KRPC.Service
{
    /// <summary>
    /// The state of the game that service objects stand for, such as its vessels and parts.
    /// </summary>
    public static class GameState
    {
        /// <summary>
        /// The number of times the game has replaced its state since the server started.
        /// </summary>
        /// <remarks>
        /// A service object that caches a value from the game looks it up again once the
        /// generation moves on, as the game may have rebuilt the object the value refers to.
        /// </remarks>
        public static uint Generation { get; private set; }

        /// <summary>
        /// The number of game states that have finished loading, counted when
        /// <see cref="Settled" /> goes from false to true.
        /// </summary>
        public static uint Loads { get; private set; }

        /// <summary>
        /// Whether the object store is waiting to be swept.
        /// </summary>
        public static bool SweepPending { get; private set; }

        /// <summary>
        /// Whether the game has finished building the state it moved to.
        /// </summary>
        /// <remarks>
        /// False from a call to <see cref="Changed" /> until the sweep after it. An object
        /// missing from the game while this is false may be one the game has not built yet.
        /// </remarks>
        public static bool Settled { get; private set; } = true;

        /// <summary>
        /// Record that the game replaced its state, as on a load, a revert or a scene change.
        /// </summary>
        public static void Changed ()
        {
            Generation++;
            Settled = false;
            RequestSweep ();
        }

        /// <summary>
        /// Record that the object store needs a sweep, as when the game destroys a part.
        /// </summary>
        /// <remarks>
        /// The requests made before a sweep share it, so a vessel that breaks up costs one
        /// sweep.
        /// </remarks>
        public static void RequestSweep ()
        {
            SweepPending = true;
        }

        /// <summary>
        /// Remove objects the game no longer has from the object store, then the client-owned
        /// entries for objects the game has destroyed.
        /// </summary>
        /// <remarks>
        /// Call it once the game has built the new state, which marks the state settled.
        /// Until then the objects of the new state do not exist, so a sweep would remove
        /// every object in the store.
        /// </remarks>
        public static void Sweep ()
        {
            SweepPending = false;
            if (!Settled)
                Loads++;
            Settled = true;
            SweepObjects ();
            // After the store's sweep, so that objects are classified in a settled state. A
            // dropped entry requests one further sweep, which finds nothing
            ClientOwnedState.RemoveDestroyed ();
        }

        /// <summary>
        /// Remove objects the game no longer has from the object store, and leave the
        /// client-owned entries to the next <see cref="Sweep" />. For an RPC that removes
        /// objects, so that a call through one of them raises an object destroyed exception.
        /// </summary>
        public static void SweepObjects ()
        {
            var removed = ObjectStore.Instance.Sweep ();
            if (removed > 0)
                Logger.WriteLine ("Removed " + removed + " destroyed object(s) from the object store", Logger.Severity.Debug);
        }
    }
}
