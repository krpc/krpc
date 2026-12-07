using System;

namespace KRPC.Client
{
    /// <summary>
    /// Waits for a server side function. The function compiler recognizes these methods, and
    /// each compiles to a wait the server makes while it runs the function. Called in any
    /// other code, they throw an exception.
    /// </summary>
    public static class Function
    {
        /// <summary>
        /// Wait for the given number of ticks, in a server side function.
        /// </summary>
        public static void WaitTicks (int ticks)
        {
            throw new InvalidOperationException (
                "Function.WaitTicks can only be called in a server side function");
        }

        /// <summary>
        /// Wait until a condition holds, in a server side function. The server evaluates the
        /// condition in each tick.
        /// </summary>
        public static void WaitUntil (Func<bool> condition)
        {
            WaitUntil (condition, 0);
        }

        /// <summary>
        /// Wait until a condition holds, in a server side function, for at most the given
        /// number of ticks. A timeout of 0 waits for as long as it takes, and a function that
        /// times out fails.
        /// </summary>
        public static void WaitUntil (Func<bool> condition, int timeoutTicks)
        {
            throw new InvalidOperationException (
                "Function.WaitUntil can only be called in a server side function");
        }
    }
}
