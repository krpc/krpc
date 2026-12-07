using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using KRPC.Server;
using KRPC.Utils;

namespace KRPC.Service
{
    /// <summary>
    /// A procedure that spans several ticks, returned by the method that implements it. The
    /// steps are an iterator of <see cref="Step" />, which the server runs. A call to the
    /// procedure completes once the iterator ends or returns a value.
    /// </summary>
    /// <remarks>
    /// The server disposes the iterator when the operation completes, fails, or is dropped as
    /// its client disconnects, which runs the iterator's <c>finally</c> blocks.
    /// </remarks>
    public class Operation : IDisposable
    {
        readonly IEnumerator<Step> steps;

        // The step being waited on, its tick count, and whether it completed the operation
        Step current;
        int ticks;
        bool complete;

        // A step run in the game's frame update: whether it has run, and its outcome
        IClient client;
        bool verboseErrors;
        bool updateRan;
        bool updateMoved;
        Exception updateError;
        Action runUpdate;
        bool disposed;

        internal Operation (IEnumerable<Step> steps)
        {
            if (steps == null)
                throw new ArgumentNullException (nameof (steps));
            this.steps = steps.GetEnumerator ();
        }

        /// <summary>
        /// An operation with no value.
        /// </summary>
        public static Operation Of (IEnumerable<Step> steps)
        {
            return new Operation (steps);
        }

        /// <summary>
        /// An operation whose steps end with <see cref="Step.Return" />.
        /// </summary>
        public static Operation<T> Of<T> (IEnumerable<Step> steps)
        {
            return new Operation<T> (steps);
        }

        /// <summary>
        /// An operation with no value, that takes the given steps.
        /// </summary>
        public static Operation Of (params Step[] steps)
        {
            return new Operation ((IEnumerable<Step>)steps);
        }

        /// <summary>
        /// An operation that returns the given value at once.
        /// </summary>
        public static Operation<T> Return<T> (T value)
        {
            return new Operation<T> (new [] { Step.Return (value) });
        }

        /// <summary>
        /// The value the operation returned.
        /// </summary>
        internal object Value { get; private set; }

        /// <summary>
        /// Whether the operation returned a value.
        /// </summary>
        internal bool HasValue { get; private set; }

        /// <summary>
        /// The operation the named procedure returned. Throws an exception if it is null.
        /// </summary>
        internal static Operation CheckStarted (Operation operation, string procedure)
        {
            if (operation == null)
                throw new RPCException (procedure + " returned a null operation");
            return operation;
        }

        /// <summary>
        /// Throws an exception if the completed operation of the named procedure returned a
        /// value where it has no return type, or none where it has one.
        /// </summary>
        internal void CheckReturned (string procedure, bool hasReturnType)
        {
            if (hasReturnType && !HasValue)
                throw new RPCException (procedure + " completed without returning a value");
            if (!hasReturnType && HasValue)
                throw new RPCException (procedure + " returned a value, but has no return type");
        }

        /// <summary>
        /// Count a tick toward a limit. A paused update does not count. Returns whether the
        /// limit is reached.
        /// </summary>
        internal static bool CountTick (ref int ticks, int limit)
        {
            if (CallContext.IsPaused == null || !CallContext.IsPaused ())
                ticks++;
            return ticks >= limit;
        }

        /// <summary>
        /// Run the operation's steps that are due in this update. Returns whether the
        /// operation is complete. Throws the exception of a step that fails.
        /// </summary>
        internal bool Run ()
        {
            if (complete)
                return true;
            if (current == null) {
                // The first run, in the call
                client = CallContext.Client;
                verboseErrors = CallContext.VerboseErrors;
            } else if (!Resume ()) {
                return false;
            }
            while (true) {
                if (!MoveNext ())
                    return true;
                if (!Start ())
                    return false;
            }
        }

        /// <summary>
        /// Advance to the next step, or complete. Returns whether there is a step to take.
        /// </summary>
        bool MoveNext ()
        {
            bool moved;
            if (current != null && current.Kind == Step.StepKind.Update) {
                // The frame update already moved the iterator
                if (updateError != null)
                    ExceptionDispatchInfo.Capture (updateError).Throw ();
                moved = updateMoved;
            } else {
                moved = steps.MoveNext ();
            }
            current = null;
            if (!moved) {
                complete = true;
                return false;
            }
            current = steps.Current;
            if (current == null)
                throw new InvalidOperationException ("An operation yielded null in place of a step");
            if (current.Kind == Step.StepKind.Return) {
                Value = current.Value;
                HasValue = true;
                complete = true;
                return false;
            }
            return true;
        }

        /// <summary>
        /// Start waiting on the current step. Returns whether it is already done.
        /// </summary>
        bool Start ()
        {
            switch (current.Kind) {
            case Step.StepKind.Next:
                return false;
            case Step.StepKind.Ticks:
                ticks = 0;
                return current.Count == 0;
            case Step.StepKind.Until:
                ticks = 0;
                return current.Condition ();
            case Step.StepKind.Update:
                updateRan = false;
                updateError = null;
                if (runUpdate == null)
                    runUpdate = RunUpdate;
                DeferredActions.Enqueue (runUpdate);
                return false;
            default:
                throw new InvalidOperationException ("Unknown step " + current.Kind);
            }
        }

        /// <summary>
        /// Resume the current step in a later update. Returns whether it is done.
        /// </summary>
        bool Resume ()
        {
            switch (current.Kind) {
            case Step.StepKind.Next:
                return true;
            case Step.StepKind.Ticks:
                return CountTick (ref ticks, current.Count);
            case Step.StepKind.Until:
                if (current.Condition ())
                    return true;
                if (current.Count > 0 && CountTick (ref ticks, current.Count))
                    throw new KRPC.TimeoutException (current.TimeoutMessage);
                return false;
            case Step.StepKind.Update:
                return updateRan;
            default:
                throw new InvalidOperationException ("Unknown step " + current.Kind);
            }
        }

        /// <summary>
        /// Move the iterator in the game's frame update, in the context of the call.
        /// </summary>
        void RunUpdate ()
        {
            if (disposed)
                return;
            CallContext.Set (client, verboseErrors);
            try {
                updateMoved = steps.MoveNext ();
            } catch (Exception e) {
                updateError = e;
            } finally {
                updateRan = true;
                CallContext.Clear ();
            }
        }

        /// <summary>
        /// Dispose the steps, running their pending <c>finally</c> blocks in the context of
        /// the call. A failure there is logged, as no call is left to report it to.
        /// </summary>
        public void Dispose ()
        {
            if (disposed)
                return;
            disposed = true;
            var outerClient = CallContext.Client;
            var outerVerboseErrors = CallContext.VerboseErrors;
            CallContext.Set (client, verboseErrors);
            try {
                steps.Dispose ();
            } catch (Exception e) {
                Logger.WriteLine ("Failed to clean up an operation: " + e, Logger.Severity.Error);
            } finally {
                CallContext.Set (outerClient, outerVerboseErrors);
            }
        }
    }

    /// <summary>
    /// An operation that completes with a value of type <typeparamref name="T" />. The
    /// procedure's return type is <typeparamref name="T" />.
    /// </summary>
    public sealed class Operation<T> : Operation
    {
        internal Operation (IEnumerable<Step> steps) : base (steps)
        {
        }
    }
}
