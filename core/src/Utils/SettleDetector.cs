using System;

namespace KRPC.Utils
{
    /// <summary>
    /// Tells when a count the game builds up over several frames has settled: it held its
    /// value from one update to the next. A count of zero holds for longer, in time and in
    /// updates, before it settles, as a save with no vessels counts zero.
    /// </summary>
    /// <remarks>
    /// KSP adds a scene's vessels over several frames, with no event at the end, and an
    /// editor rebuilds its vessel a part at a time. The object store's sweep waits for the
    /// count to settle.
    /// </remarks>
    public sealed class SettleDetector
    {
        // How long a count of zero holds before it settles, in time and in updates. A load
        // has not been seen to list zero vessels before its first one, so this is a margin.
        // The update count keeps a single long frame from settling it
        const double ZeroCountSettleSeconds = 1;
        const int ZeroCountSettleUpdates = 10;

        readonly Func<double> clock;
        // The count on the previous update, or -1 for none
        int lastCount = -1;
        double heldSince;
        int heldUpdates;

        /// <summary>
        /// A detector on the system clock.
        /// </summary>
        public SettleDetector () : this (StopwatchExtensions.StartClock ())
        {
        }

        /// <summary>
        /// A detector on a clock in seconds, for the tests.
        /// </summary>
        internal SettleDetector (Func<double> clock)
        {
            this.clock = clock;
        }

        /// <summary>
        /// Start counting again, as an old count can match a new one by chance.
        /// </summary>
        public void Reset ()
        {
            lastCount = -1;
        }

        /// <summary>
        /// Record the count for this update. Returns whether it has settled. A negative count
        /// means nothing to count yet, and starts counting again.
        /// </summary>
        public bool Update (int count)
        {
            if (count < 0) {
                Reset ();
                return false;
            }
            if (count != lastCount) {
                heldSince = clock ();
                heldUpdates = 0;
            }
            heldUpdates++;
            var settled = count == lastCount &&
                (count > 0 ||
                 (clock () - heldSince >= ZeroCountSettleSeconds &&
                  heldUpdates >= ZeroCountSettleUpdates));
            lastCount = count;
            return settled;
        }
    }
}
