using System;

namespace KRPC.Service
{
    /// <summary>
    /// The condition of an event over a server side function. It holds on the run where the
    /// function becomes true.
    /// </summary>
    sealed class FunctionCondition : IDisposable
    {
        readonly FunctionRun run;
        bool wasTrue;

        public FunctionCondition (global::KRPC.Service.KRPC.Expression function)
        {
            run = new FunctionRun (function);
        }

        /// <summary>
        /// Whether a run is under way.
        /// </summary>
        public bool Running {
            get { return run.Running; }
        }

        /// <summary>
        /// Advance the run. Returns whether it ended with the function becoming true.
        /// </summary>
        public bool Check ()
        {
            object value;
            if (!run.Advance (out value))
                return false;
            if (ReferenceEquals (value, null))
                throw new KRPC.NullReferenceException (
                    "The function evaluated to null, which an event does not allow");
            var isTrue = (bool)value;
            var becameTrue = isTrue && !wasTrue;
            wasTrue = isTrue;
            return becameTrue;
        }

        public void Dispose ()
        {
            run.Dispose ();
        }
    }
}
