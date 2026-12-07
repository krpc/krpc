using System;

namespace KRPC.Service
{
    /// <summary>
    /// The runs of a server side function that a stream or an event makes, one after another.
    /// A run of a function that waits spans several updates.
    /// </summary>
    sealed class FunctionRun : IDisposable
    {
        readonly global::KRPC.Service.KRPC.Expression function;
        readonly Action<object> setValue;
        Operation operation;
        object value;

        public FunctionRun (global::KRPC.Service.KRPC.Expression function)
        {
            this.function = function;
            setValue = x => value = x;
        }

        /// <summary>
        /// Whether a run is under way.
        /// </summary>
        public bool Running {
            get { return operation != null; }
        }

        /// <summary>
        /// Advance the run, and start one when none is under way. Returns whether the run
        /// ended, and gives its value. Throws the exception of a run that fails.
        /// </summary>
        public bool Advance (out object result)
        {
            if (!function.Waits) {
                result = function.Evaluate ();
                return true;
            }
            if (operation == null)
                operation = Operation.Of (function.Run (null, setValue));
            // A run that fails ends, as does one that completes
            var ended = true;
            try {
                ended = operation.Run ();
            } finally {
                if (ended)
                    Dispose ();
            }
            result = ended ? value : null;
            return ended;
        }

        /// <summary>
        /// Dispose the run under way, if any.
        /// </summary>
        public void Dispose ()
        {
            if (operation == null)
                return;
            operation.Dispose ();
            operation = null;
        }
    }
}
