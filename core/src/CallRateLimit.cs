namespace KRPC
{
    /// <summary>
    /// The cause that holds the server's call rate down, from those the server performance
    /// guide lists.
    /// </summary>
    public enum CallRateLimit
    {
        /// <summary>
        /// Under one call per second, too few to tell.
        /// </summary>
        None,

        /// <summary>
        /// The game runs below its target frame rate with the budget at its floor.
        /// </summary>
        SlowGame,

        /// <summary>
        /// The budget per frame stops the server in most frames.
        /// </summary>
        Budget,

        /// <summary>
        /// The clients take longer than the max call wait to send their next calls.
        /// </summary>
        MaxCallWait,

        /// <summary>
        /// The clients, which send their calls no faster.
        /// </summary>
        Client
    }
}
