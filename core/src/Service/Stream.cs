using System;
using System.Diagnostics;
using Google.Protobuf;
using KRPC.Service.Messages;

namespace KRPC.Service
{
    /// <summary>
    /// A stream.
    /// </summary>
    abstract class Stream
    {
        internal StreamResult StreamResult { get; private set; }

        internal ulong Id {
            get { return StreamResult.Id; }
            set { StreamResult.Id = value; }
        }

        static readonly Stopwatch clock = Stopwatch.StartNew ();

        // How far a rate limited stream may fall behind its schedule, in milliseconds
        const double MaxLag = 100;

        float rate;
        float delay;
        double due;
        bool updated;
        bool ranWithNoValue;

        /// <summary>
        /// The value of the stream.
        /// </summary>
        public ProcedureResult Result {
            get { return StreamResult.Result; }
        }

        /// <summary>
        /// Encode the value of a result, and store the encoding on it. Null for a null value.
        /// A stream compares encodings to find a change, as a collection changed in place is
        /// the same object, and 0.0 and -0.0 are equal values with different encodings.
        /// </summary>
        internal static ByteString Encode (ProcedureResult result)
        {
            if (ReferenceEquals (result.Value, null))
                return null;
            result.EncodedValue = Server.ProtocolBuffers.Encoder.Encode (result.Value, result.Spec);
            return result.EncodedValue;
        }

        /// <summary>
        /// Add the stream for the calling client, and return the message that names it.
        /// </summary>
        internal Messages.Stream AddForCaller ()
        {
            return new Messages.Stream (Core.Instance.AddStream (CallContext.Client, this));
        }

        /// <summary>
        /// Construct a stream.
        /// </summary>
        protected Stream ()
        {
            StreamResult = new StreamResult ();
            Now = () => clock.Elapsed.TotalMilliseconds;
        }

        /// <summary>
        /// The time, in milliseconds, that rate limiting keeps to.
        /// </summary>
        internal Func<double> Now { get; set; }

        /// <summary>
        /// The update rate of the stream in Hz.
        /// </summary>
        public float Rate {
          set {
              var newDelay = value == 0 ? 0 : 1000.0f / value;
              // Count the new period from the last run, so a new rate applies at once
              due += newDelay - delay;
              rate = value;
              delay = newDelay;
          }
        }

        /// <summary>
        /// Called when the stream value should be updated.
        /// Rate limiting is applied by this method.
        /// </summary>
        public void Update() {
            var now = Now ();
            // A run in progress advances in every update, as its steps count ticks
            if (Running) {
                UpdateInternal ();
                return;
            }
            // The first update is never rate limited, so a new stream sends its value at once
            if (updated && rate != 0) {
                if (now < due)
                    return;
                due = Math.Max (due, now - MaxLag) + delay;
            } else {
                due = now + delay;
            }
            updated = true;
            UpdateInternal();
        }

        /// <summary>
        /// Implements the actual stream update.
        /// </summary>
        public abstract void UpdateInternal();

        /// <summary>
        /// Whether the stream is part way through a run that spans several updates.
        /// </summary>
        protected virtual bool Running {
            get { return false; }
        }

        /// <summary>
        /// Called when the stream is removed from the server.
        /// </summary>
        public virtual void Removed() {
        }

        /// <summary>
        /// Set the result to an error, which ends the stream once it is sent.
        /// </summary>
        internal void SetError (System.Exception exn)
        {
            var result = StreamResult.Result;
            result.Reset ();
            result.Error = Services.Instance.HandleException (exn);
            Changed = true;
        }

        /// <summary>
        /// Record a run with no value. A result with no value changes once, from no result to
        /// the first.
        /// </summary>
        internal void RanWithNoValue ()
        {
            Changed |= !ranWithNoValue;
            ranWithNoValue = true;
        }

        /// <summary>
        /// Called when the stream value has been sent to the client.
        /// </summary>
        public virtual void Sent() {
            Changed = false;
        }

        /// <summary>
        /// Returns whether the stream value has changed.
        /// </summary>
        public bool Changed { get; set; }
    }
}
