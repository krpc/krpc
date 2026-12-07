using System;

namespace KRPC.Service
{
    /// <summary>
    /// A step of an <see cref="Operation" />, which says when the operation resumes. A tick is
    /// a server update in which the game is not paused.
    /// </summary>
    public sealed class Step
    {
        internal enum StepKind
        {
            Next,
            Ticks,
            Until,
            Update,
            Return
        }

        Step (StepKind kind)
        {
            Kind = kind;
        }

        internal StepKind Kind { get; private set; }

        internal int Count { get; private set; }

        internal Func<bool> Condition { get; private set; }

        internal string TimeoutMessage { get; private set; }

        internal object Value { get; private set; }

        /// <summary>
        /// Resume in the next update.
        /// </summary>
        public static readonly Step Next = new Step (StepKind.Next);

        /// <summary>
        /// Resume after the given number of ticks. A paused update does not count.
        /// </summary>
        public static Step Ticks (int ticks)
        {
            if (ticks < 0)
                throw new ArgumentOutOfRangeException (nameof (ticks));
            return new Step (StepKind.Ticks) { Count = ticks };
        }

        /// <summary>
        /// Resume once the condition holds. The condition is checked at once, then in each
        /// update.
        /// </summary>
        public static Step Until (Func<bool> condition)
        {
            if (condition == null)
                throw new ArgumentNullException (nameof (condition));
            return new Step (StepKind.Until) { Condition = condition };
        }

        /// <summary>
        /// Resume once the condition holds, as for <see cref="Until(Func{bool})" />. The
        /// operation fails with a timeout error and the given message once the condition has
        /// not held for <paramref name="timeoutTicks" /> ticks.
        /// </summary>
        public static Step Until (Func<bool> condition, int timeoutTicks, string message)
        {
            if (timeoutTicks <= 0)
                throw new ArgumentOutOfRangeException (nameof (timeoutTicks));
            var step = Until (condition);
            step.Count = timeoutTicks;
            step.TimeoutMessage = message;
            return step;
        }

        /// <summary>
        /// Run the operation up to its next step in the game's frame update, where the game's
        /// own buttons load scenes and spawn kerbals. The step after it is taken in the update
        /// that follows.
        /// </summary>
        public static readonly Step Update = new Step (StepKind.Update);

        /// <summary>
        /// Complete the operation with the given value.
        /// </summary>
        public static Step Return (object value)
        {
            return new Step (StepKind.Return) { Value = value };
        }
    }
}
