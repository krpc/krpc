using System;

namespace KRPC.Service
{
    /// <summary>
    /// An event, which a procedure returns to the calling client.
    /// </summary>
    public class Event
    {
        readonly EventStream stream;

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
            stream = new EventStream (() => func (this));
            Stream = stream.AddForCaller ();
        }

        /// <summary>
        /// Create an event stream, that calls a continuation when it updates to
        /// determine if the event is triggered.
        /// </summary>
        public Event (Func<bool> continuation) : this (new EventStream (continuation))
        {
        }

        /// <summary>
        /// Create an event from its stream, and add the stream for the calling client.
        /// </summary>
        internal Event (EventStream stream) : this (stream, stream.AddForCaller ())
        {
        }

        /// <summary>
        /// Create an event from its stream and the message that names the stream.
        /// </summary>
        internal Event (EventStream stream, Messages.Stream message)
        {
            this.stream = stream;
            Stream = message;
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
        /// The message that names the event's stream on the wire.
        /// </summary>
        internal Messages.Stream Stream { get; private set; }
    }
}
