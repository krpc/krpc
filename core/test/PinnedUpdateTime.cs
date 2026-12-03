namespace KRPC.Test
{
    /// <summary>
    /// Pins the time an update may spend executing calls, for a test that counts the updates its
    /// calls take. Adaptive rate control otherwise lowers the budget after slow frames, so
    /// on a loaded machine a call can be left to the next update.
    /// </summary>
    static class PinnedUpdateTime
    {
        public static void Pin (Configuration config)
        {
            config.AdaptiveRateControl = false;
            // In microseconds, the most allowed
            config.MaxTimePerFrame = 1000000;
        }
    }
}
