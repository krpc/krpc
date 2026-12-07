using System;
using System.Collections.Generic;
using KRPC.Service;

namespace KRPC.KSA.Utils
{
    static class Waits
    {
        /// <summary>
        /// Wait until the condition holds, or for the given number of server updates.
        /// Changes queued through the game's input events apply at the start of the next
        /// frame, so a procedure that queues one waits for it with this.
        /// </summary>
        public static IEnumerable<Step> Until (Func<bool> condition, int updates = 10)
        {
            for (var i = 0; i < updates && !condition (); i++)
                yield return Step.Next;
        }

        /// <summary>
        /// Take the steps, then return the result.
        /// </summary>
        public static IEnumerable<Step> Returning<T> (IEnumerable<Step> steps, Func<T> result)
        {
            foreach (var step in steps)
                yield return step;
            yield return Step.Return (result ());
        }

        /// <summary>
        /// Take the step, then return the result.
        /// </summary>
        public static IEnumerable<Step> Returning<T> (Step step, Func<T> result)
        {
            return Returning (new [] { step }, result);
        }
    }
}
