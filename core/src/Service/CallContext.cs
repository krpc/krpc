using System;
using KRPC.Server;

namespace KRPC.Service
{
    /// <summary>
    /// Stores the context in which an RPC is executed.
    /// For example, used by an RPC to find out which client made the call.
    /// </summary>
    public static class CallContext
    {
        /// <summary>
        /// The current client
        /// </summary>
        public static IClient Client { get; private set; }

        /// <summary>
        /// The current game scene
        /// </summary>
        public static GameScene GameScene { get; set; }

        /// <summary>
        /// Delegate used to check whether the game is paused
        /// </summary>
        public static Func<bool> IsPaused { get; set; }

        /// <summary>
        /// Delegate used to pause the game
        /// </summary>
        public static Action Pause { get; set; }

        /// <summary>
        /// Delegate used to unpause the game
        /// </summary>
        public static Action Unpause { get; set; }

        /// <summary>
        /// Delegate used to switch the game to a different scene.
        /// Null if the server does not support scene switching.
        /// </summary>
        public static Action<global::KRPC.Service.KRPC.GameScene> LoadScene { get; set; }

        /// <summary>
        /// Whether an error carries the stack trace of its exception. True outside a call.
        /// </summary>
        internal static bool VerboseErrors { get; private set; } = true;

        internal static void Set (IClient client, bool verboseErrors = true)
        {
            Client = client;
            VerboseErrors = verboseErrors;
        }

        internal static void Clear ()
        {
            Client = null;
            VerboseErrors = true;
        }
    }
}
