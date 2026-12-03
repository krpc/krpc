using System;
using System.Collections.Generic;

namespace KRPC.Settings
{
    /// <summary>
    /// Writes the settings of a file, or of one entry of a list of tables in it, in order.
    /// </summary>
    public interface ISettingsWriter
    {
        /// <summary>
        /// A comment on the settings that follow, in a format that has comments.
        /// </summary>
        void Comment (string text);

        /// <summary>
        /// A blank line between groups of settings, in a format that keeps them.
        /// </summary>
        void BlankLine ();

        /// <summary>
        /// A true or false setting.
        /// </summary>
        void Write (string key, bool value);

        /// <summary>
        /// A whole number setting.
        /// </summary>
        void Write (string key, uint value);

        /// <summary>
        /// A text setting.
        /// </summary>
        void Write (string key, string value);

        /// <summary>
        /// A list of text values.
        /// </summary>
        void Write (string key, IList<string> values);

        /// <summary>
        /// A window rectangle, as <c>(x, y, width, height)</c> in pixels.
        /// </summary>
        void Write (string key, Tuple<float, float, float, float> value);

        /// <summary>
        /// Add an entry to a list of tables, such as the servers, and return its writer.
        /// </summary>
        ISettingsWriter AddTable (string key);

        /// <summary>
        /// A whole number protocol setting of a server's table.
        /// </summary>
        void WriteProtocolSetting (string key, uint value);

        /// <summary>
        /// A text protocol setting of a server's table.
        /// </summary>
        void WriteProtocolSetting (string key, string value);
    }
}
