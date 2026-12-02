using System.Collections.Generic;
using UnityEngine;

namespace KRPC.Utils
{
    /// <summary>
    /// Base class for addons that hold in-game state for clients. The addon detaches its
    /// collections as it is created in a scene, and <see cref="Sweep" /> releases the
    /// detached state and the state of disconnected clients.
    /// </summary>
    /// <remarks>
    /// A subclass calls Sweep before acting on its state: at the top of FixedUpdate if it
    /// affects physics, or in Update, which also runs while the game is paused. A subclass
    /// with its own Awake overrides this one and calls it. An addon that runs in some
    /// scenes only holds the state of the last one until it next sweeps. So a release
    /// action must handle a subject that the scene unload destroyed.
    /// </remarks>
    public abstract class ClientCleanupAddon : MonoBehaviour
    {
        /// <summary>
        /// The client-owned collections managed by this addon.
        /// </summary>
        protected abstract IEnumerable<IClientOwnedCollection> Collections { get; }

        /// <summary>
        /// Whether the state left over from the previous scene is still waiting to be
        /// released by the first sweep of this one.
        /// </summary>
        bool releasePending;

        /// <summary>
        /// Release state owned by disconnected clients, along with the state left over
        /// from the previous scene the first time this is called in the current one.
        /// </summary>
        protected void Sweep ()
        {
            if (releasePending) {
                releasePending = false;
                foreach (var collection in Collections)
                    collection.ReleaseDetached ();
            }
            foreach (var collection in Collections)
                collection.Sweep ();
        }

        /// <summary>
        /// Detach the state left over from the previous scene.
        /// </summary>
        /// <remarks>
        /// The first sweep releases the state. A destroy requested while a scene loads
        /// leaves a game object the game keeps across scenes, such as one on the stock UI
        /// canvas, in place until the next scene change. Requested from a running scene, it
        /// takes effect on the next frame.
        /// </remarks>
        protected virtual void Awake ()
        {
            foreach (var collection in Collections)
                collection.Detach ();
            releasePending = true;
        }
    }
}
