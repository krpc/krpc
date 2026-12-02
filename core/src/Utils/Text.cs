using System.Text;

namespace KRPC.Utils
{
    /// <summary>
    /// Helpers for strings.
    /// </summary>
    public static class Text
    {
        /// <summary>
        /// UTF-8 that throws on an invalid byte sequence, and writes no byte order mark.
        /// </summary>
        internal static readonly UTF8Encoding StrictUTF8 = new UTF8Encoding (false, true);

        /// <summary>
        /// The value cut to at most the given number of characters.
        /// </summary>
        internal static string Truncate (string value, int maxLength)
        {
            return value != null && value.Length > maxLength ? value.Substring (0, maxLength) : value;
        }

        /// <summary>
        /// The digits of the value. Copies the value only when it has a character to strip.
        /// </summary>
        public static string Digits (string value)
        {
            StringBuilder result = null;
            for (var i = 0; i < value.Length; i++) {
                var c = value [i];
                if (c >= '0' && c <= '9') {
                    if (result != null)
                        result.Append (c);
                } else if (result == null) {
                    result = new StringBuilder (value, 0, i, value.Length);
                }
            }
            return result == null ? value : result.ToString ();
        }

        /// <summary>
        /// Returns true if the given data is a valid UTF8 string.
        /// </summary>
        public static bool IsValidUTF8 (byte[] data, int index, int count)
        {
            try {
                StrictUTF8.GetCharCount (data, index, count);
                return true;
            } catch (DecoderFallbackException) {
                return false;
            }
        }
    }
}
