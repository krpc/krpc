using System;
using System.Globalization;

namespace KRPC
{
    /// <summary>
    /// The server statistics as text, in the current culture, as the info window model
    /// shows them.
    /// </summary>
    static class StatisticsText
    {
        static readonly string[] byteSuffixes = { "B", "KB", "MB", "GB", "TB", "PB", "EB" };

        /// <summary>
        /// A frame rate in frames per second, with the target frame rate under adaptive rate
        /// control.
        /// </summary>
        public static string FrameRate (float frameRate, Configuration config)
        {
            var rate = Count (frameRate) + " fps";
            if (!config.AdaptiveRateControl)
                return rate;
            return rate + " (target " + config.TargetFrameRate.ToString (CultureInfo.CurrentCulture) + ")";
        }

        /// <summary>
        /// A time in seconds, shown in milliseconds.
        /// </summary>
        public static string Milliseconds (float seconds)
        {
            return string.Format (CultureInfo.CurrentCulture, "{0:F2} ms", seconds * 1000);
        }

        /// <summary>
        /// A count, rounded to a whole number.
        /// </summary>
        public static string Count (double value)
        {
            return Math.Round (value).ToString ("N0", CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// A count per second, with the total count.
        /// </summary>
        public static string CountRate (double rate, double total)
        {
            return Count (rate) + "/s (" + Count (total) + ")";
        }

        /// <summary>
        /// A number of bytes per second, with the total number of bytes.
        /// </summary>
        public static string BytesRate (double rate, ulong total)
        {
            return BytesToString ((ulong)rate) + "/s (" + BytesToString (total) + ")";
        }

        /// <summary>
        /// A number of bytes, in the largest unit of 1024 bytes it fills.
        /// </summary>
        public static string BytesToString (ulong bytes)
        {
            if (bytes == 0)
                return "0 " + byteSuffixes [0];
            int place = Convert.ToInt32 (Math.Floor (Math.Log (bytes, 1024)));
            double num = Math.Round (bytes / Math.Pow (1024, place), 1);
            // Rounding can reach the next unit
            if (num >= 1024 && place < byteSuffixes.Length - 1) {
                place++;
                num = Math.Round (num / 1024, 1);
            }
            return num.ToString (CultureInfo.CurrentCulture) + " " + byteSuffixes [place];
        }
    }
}
