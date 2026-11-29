using KRPC.Service.Messages;

namespace KRPC.Server
{
    /// <summary>
    /// One call of a transport that takes each call on its own, such as an HTTP request,
    /// queued on a <see cref="CallQueue"/>.
    /// </summary>
    public abstract class Call
    {
        /// <summary>
        /// A call whose bytes arrived at the given <see cref="System.Diagnostics.Stopwatch"/>
        /// timestamp.
        /// </summary>
        protected Call (long arrived)
        {
            Arrived = arrived;
        }

        /// <summary>
        /// The <see cref="System.Diagnostics.Stopwatch"/> timestamp at which the call arrived.
        /// </summary>
        public long Arrived { get; private set; }

        /// <summary>
        /// The request for the call. Runs on the game thread, as the object store requires.
        /// An exception fails the call with an invalid argument error.
        /// </summary>
        public abstract Request Decode ();

        /// <summary>
        /// Send the response to the call. Runs on the game thread.
        /// </summary>
        public abstract void Complete (Response response);

        /// <summary>
        /// Fail the call, as its queue ended before the call completed. Runs on any thread.
        /// </summary>
        public abstract void Abort ();
    }
}
