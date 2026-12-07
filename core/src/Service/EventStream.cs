using System;

namespace KRPC.Service
{
    sealed class EventStream : Stream {
        // An event carries whether it has fired, which is the type its result is encoded as
        static readonly TypeSpec BoolSpec = TypeSpec.Create (typeof(bool));

        Func<bool> continuation;
        // Whether an object that is not loaded, or a procedure not available in the scene, holds
        // the event in place of ending it
        readonly bool canBeHeld;
        bool shouldRemove;
        readonly FunctionCondition condition;
        System.Exception pendingError;

        public EventStream (Func<bool> eventContinuation, bool canBeHeld = true)
        {
            continuation = eventContinuation;
            this.canBeHeld = canBeHeld;
            // The first update sends whether the event has fired
            SetValue (false);
        }

        /// <summary>
        /// An event over a server side function, which ends on an object that is not loaded.
        /// </summary>
        public EventStream (FunctionCondition condition) : this (condition.Check, false)
        {
            this.condition = condition;
        }

        protected override bool Running {
            get { return condition != null && condition.Running; }
        }

        public override void Removed ()
        {
            if (condition != null)
                condition.Dispose ();
        }

        public override void UpdateInternal() {
            // An error is sent after the firing it came with
            if (pendingError != null) {
                if (!HasUnsentFiring)
                    SetError (pendingError);
                return;
            }
            // An event that is ending does not fire again, so the end is sent
            if (continuation != null && !shouldRemove) {
                try {
                    if (continuation ())
                        Trigger ();
                } catch (System.Exception e) {
                    if (canBeHeld && Services.IsHeld (e))
                        return;
                    if (HasUnsentFiring)
                        pendingError = e;
                    else
                        SetError (e);
                    return;
                }
            }
            // A firing and an error both reset the result, so the end waits for an update
            // with no firing to send
            if (shouldRemove && !HasUnsentFiring)
                SetError (new KRPC.StreamRemovedException ("The event has finished"));
        }

        bool HasUnsentFiring {
            get { return Changed && Fired; }
        }

        bool Fired {
            get { return Result.HasValue && (bool)Result.Value; }
        }

        public void Trigger () {
            SetValue (true);
        }

        // An error and a value are sent together, so setting the value clears the error
        void SetValue (bool value)
        {
            var result = Result;
            result.Reset ();
            result.Spec = BoolSpec;
            result.Value = value;
            Changed = true;
        }

        public void Remove () {
            shouldRemove = true;
        }

        public override void Sent () {
            base.Sent ();
            if (Fired)
                Result.Value = false;
        }
    }
}
