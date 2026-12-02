using System;

namespace KRPC.Settings
{
    /// <summary>
    /// A game's settings file format, such as KSP's config nodes or TOML. Keys are given as
    /// in the TOML file, such as <c>auto_start</c>, and a format with other names maps them.
    /// </summary>
    public interface ISettingsFormat
    {
        /// <summary>
        /// The settings in the text of a file. Throws a <see cref="System.FormatException"/>
        /// if the text does not parse, or holds no settings.
        /// </summary>
        ISettingsReader Parse (string text);

        /// <summary>
        /// Write a settings file at the path, holding the settings <paramref name="write"/>
        /// gives the writer. Throws an <see cref="System.IO.IOException"/> or an
        /// <see cref="UnauthorizedAccessException"/> if it cannot.
        /// </summary>
        void Save (string path, Action<ISettingsWriter> write);
    }
}
