using System;
using System.Collections.Generic;

namespace KRPC.Utils
{
    /// <summary>
    /// Actions an RPC defers to a later point in the frame, run on the main thread by the
    /// core when the game ends a frame. KSP ends a frame in its <c>Update</c>, where the
    /// game's own buttons load scenes and spawn kerbals. KSA ends a frame at the end of the
    /// frame, where its menus load saves.
    /// </summary>
    public static class DeferredActions
    {
        static readonly Queue<Action> actions = new Queue<Action> ();

        /// <summary>
        /// Run an action when the game next ends a frame.
        /// </summary>
        public static void Enqueue (Action action)
        {
            actions.Enqueue (action);
        }

        /// <summary>
        /// Run the queued actions, and those they queue, logging each failure.
        /// </summary>
        internal static void RunAll ()
        {
            while (actions.Count > 0) {
                try {
                    actions.Dequeue () ();
                } catch (Exception e) {
                    Logger.WriteLine ("Deferred action failed: " + e, Logger.Severity.Error);
                }
            }
        }
    }
}
