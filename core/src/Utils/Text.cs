using System.Text;

namespace KRPC.Utils
{
    static class Text
    {
        /// <summary>
        /// UTF-8 that throws on an invalid byte sequence, and writes no byte order mark.
        /// </summary>
        internal static readonly UTF8Encoding StrictUTF8 = new UTF8Encoding (false, true);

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
