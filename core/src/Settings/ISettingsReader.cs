using System;
using System.Collections.Generic;

namespace KRPC.Settings
{
    /// <summary>
    /// The settings of a parsed file, or of one entry of a list of tables in it. Each getter
    /// throws a <see cref="FormatException"/> if the value does not convert.
    /// </summary>
    public interface ISettingsReader
    {
        /// <summary>
        /// Whether the file has the setting.
        /// </summary>
        bool Contains (string key);

        /// <summary>
        /// A true or false setting.
        /// </summary>
        bool GetBoolean (string key);

        /// <summary>
        /// A whole number setting. Throws an <see cref="OverflowException"/> if it is out of
        /// range.
        /// </summary>
        uint GetUInt (string key);

        /// <summary>
        /// A text setting.
        /// </summary>
        string GetString (string key);

        /// <summary>
        /// A list of text values.
        /// </summary>
        IList<string> GetStrings (string key);

        /// <summary>
        /// A window rectangle, as <c>(x, y, width, height)</c> in pixels.
        /// </summary>
        Tuple<float, float, float, float> GetRect (string key);

        /// <summary>
        /// A list of tables, such as the servers. An entry that is not a table is null.
        /// </summary>
        IList<ISettingsReader> GetTables (string key);

        /// <summary>
        /// Whether a protocol setting of a server's table is a number, in a format that types
        /// its values.
        /// </summary>
        bool IsNumber (string key);

        /// <summary>
        /// The protocol settings of a server's table, with a null value for one that is not
        /// valid. Repeated keys are given in order. <paramref name="serverKeys"/> are the keys
        /// of the table's other settings, for a format that keeps them together.
        /// </summary>
        IEnumerable<KeyValuePair<string, string>> ProtocolSettings (ICollection<string> serverKeys);
    }
}
