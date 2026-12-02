using KRPC.Utils;
using UnityEngine;

namespace KRPC
{
    /// <summary>
    /// Stops the servers and releases the state held for clients while no game is loaded.
    /// </summary>
    /// <remarks>
    /// The other addons exist only in the scenes a game is loaded in, so none of them
    /// updates the servers here. This addon is declared for the main menu, the one way out
    /// of a game other than quitting. The game loads a scene of its own between two game
    /// scenes, so an addon declared for every scene would also start there.
    /// </remarks>
    [KSPAddon (KSPAddon.Startup.MainMenu, false)]
    public sealed class NoGameAddon : MonoBehaviour
    {
        /// <summary>
        /// Whether the state kRPC holds is still waiting to be released.
        /// </summary>
        bool releasePending;

        /// <summary>
        /// Stop the servers as the main menu loads.
        /// </summary>
        public void Awake ()
        {
            if (!ServicesChecker.OK)
                return;
            Utils.Logger.WriteLine ("No game is loaded");
            Service.CallContext.GameScene = Service.GameScene.None;
            var core = Core.Instance;
            if (core.AnyRunning) {
                Utils.Logger.WriteLine ("Stopping the server, as no game is loaded");
                core.StopAll ();
            }
            releasePending = true;
        }

        /// <summary>
        /// Release the state kRPC holds on behalf of clients.
        /// </summary>
        /// <remarks>
        /// Not in Awake, as a destroy requested while a scene loads is deferred. See
        /// <see cref="ClientCleanupAddon" />.
        /// </remarks>
        public void Update ()
        {
            if (!releasePending)
                return;
            releasePending = false;
            Utils.Logger.WriteLine ("Releasing the state held for clients");
            ClientOwnedState.ReleaseAll ();
        }
    }
}
