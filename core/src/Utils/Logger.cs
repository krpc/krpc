using System;
using System.Globalization;

namespace KRPC.Utils
{
    /// <summary>
    /// Logger that writes to the game logs.
    /// </summary>
    public static class Logger
    {
        /// <summary>
        /// Format string for log messages, given the time, the severity and the message. The
        /// default leaves out the time, which the game's log adds.
        /// </summary>
        public static string Format { get; set; } = "[kRPC] {1:G} - {2}";

        /// <summary>
        /// Whether logging is enabled.
        /// </summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>
        /// Severity of messages to output.
        /// </summary>
        public static Severity Level { get; set; } = Severity.Info;

        /// <summary>
        /// Log message severity.
        /// </summary>
        public enum Severity
        {
            /// <summary>
            /// Debug messages, for identifying bugs.
            /// </summary>
            Debug = 1,
            /// <summary>
            /// Informational messages, describing normal operation.
            /// </summary>
            Info = 2,
            /// <summary>
            /// Warning messages, describing non-critical issues.
            /// </summary>
            Warning = 3,
            /// <summary>
            /// Error messages, describing critical issues.
            /// </summary>
            Error = 4
        }

        /// <summary>
        /// Delegate that writes a formatted message to the log. Defaults to Console.WriteLine. A
        /// game's server replaces it to write to the game's log.
        /// </summary>
        public static Action<string, Severity> Writer { get; set; } =
            (msg, _) => Console.WriteLine (msg);

        /// <summary>
        /// Write a message to the log.
        /// </summary>
        public static void WriteLine (string message, Severity severity = Severity.Info)
        {
            if (ShouldLog (severity))
                Writer (string.Format (CultureInfo.InvariantCulture, Format, DateTime.Now, severity, message), severity);
        }

        /// <summary>
        /// Whether a message of the given severity is written, to skip building one that is not.
        /// </summary>
        public static bool ShouldLog (Severity severity)
        {
            return Enabled && severity >= Level;
        }
    }
}
