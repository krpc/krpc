using System;

namespace KRPC.Service
{
    /// <summary>
    /// Stream for an event.
    /// </summary>
    public class Event
    {
        EventStream stream;

        /// <summary>
        /// Create an event stream.
        /// </summary>
        public Event () : this ((Func<bool>)null)
        {
        }

        /// <summary>
        /// Create an event stream, that calls a function when it updates to
        /// determine if the event is triggered.
        /// </summary>
        public Event (Func<Event, bool> func)
        {
            stream = new EventStream (() => func(this));
            Message = AddStream (stream);
        }

        /// <summary>
        /// Create an event stream, that calls a continuation when it updates to
        /// determine if the event is triggered.
        /// </summary>
        public Event (Func<bool> continuation)
        {
            stream = new EventStream (continuation);
            Message = AddStream (stream);
        }

        /// <summary>
        /// Add the stream of an event for the calling client, and return the message that
        /// names it.
        /// </summary>
        internal static Messages.Event AddStream (EventStream stream)
        {
            return new Messages.Event (new Messages.Stream (Core.Instance.AddStream (CallContext.Client, stream)));
        }

        /// <summary>
        /// Trigger the event. Call from the thread that updates the server.
        /// </summary>
        public void Trigger ()
        {
            stream.Trigger();
        }

        /// <summary>
        /// End the event, once its firings are sent.
        /// </summary>
        /// <remarks>
        /// The client receives a <see cref="KRPC.StreamRemovedException"/>.
        /// Call from the thread that updates the server.
        /// </remarks>
        public void Remove ()
        {
            stream.Remove ();
        }

        /// <summary>
        /// Event message for this event stream.
        /// </summary>
        public Messages.Event Message { get; private set; }
    }
}
