using System;
using System.Diagnostics;

namespace KRPC.Utils
{
    static class StopwatchExtensions
    {
        static readonly double ticksToSeconds = 1d / Stopwatch.Frequency;
        static readonly double microsecondsToTicks = Stopwatch.Frequency / 1000000d;

        public static double ElapsedSeconds (this Stopwatch stopwatch)
        {
            return stopwatch.ElapsedTicks * ticksToSeconds;
        }

        // A clock in seconds since it was made
        public static Func<double> StartClock ()
        {
            var stopwatch = Stopwatch.StartNew ();
            return () => stopwatch.ElapsedSeconds ();
        }

        public static long MicrosecondsToTicks (long microseconds)
        {
            return (long)(microseconds * microsecondsToTicks);
        }
    }
}
