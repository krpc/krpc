using System;
using System.IO;

namespace KRPC.Utils
{
    /// <summary>
    /// A game's settings file. Reads its text, backs up a file that does not parse, and saves
    /// over it. A file that cannot be read, or cannot be backed up, is kept: the settings are
    /// not saved until a later read succeeds. The game parses and writes the settings.
    /// </summary>
    public sealed class SettingsFile
    {
        /// <summary>
        /// A settings file at the given path.
        /// </summary>
        public SettingsFile (string path)
        {
            Path = path;
        }

        /// <summary>
        /// The path of the file.
        /// </summary>
        public string Path { get; private set; }

        /// <summary>
        /// Whether the last read kept the file, so that saving would replace the player's
        /// settings with the defaults.
        /// </summary>
        public bool Kept { get; private set; }

        /// <summary>
        /// The text of the file, or null when there is no file or it cannot be read. A file
        /// that cannot be read, such as while another program holds it open, is kept.
        /// </summary>
        public string Read ()
        {
            Kept = false;
            if (!File.Exists (Path))
                return null;
            try {
                return File.ReadAllText (Path);
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                Logger.WriteLine ("Failed to read settings from " + Path + ", using the defaults and keeping the file: " + e.Message, Logger.Severity.Warning);
                Kept = true;
                return null;
            }
        }

        /// <summary>
        /// Copy a file that does not parse to a .bak file, as the next save replaces it. A
        /// file that cannot be copied is kept.
        /// </summary>
        public void BackUp ()
        {
            try {
                File.Copy (Path, Path + ".bak", true);
                Logger.WriteLine ("Failed to parse settings from " + Path + ", copied it to " + Path + ".bak and replacing it with the defaults", Logger.Severity.Warning);
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                Logger.WriteLine ("Failed to parse settings from " + Path + ", using the defaults and keeping the file, as it could not be copied: " + e.Message, Logger.Severity.Warning);
                Kept = true;
            }
        }

        /// <summary>
        /// Save the settings, unless the file is kept. Creates the directory, then writes the
        /// file at <see cref="Path"/> with the given function. A failure to write is logged.
        /// </summary>
        public void Save (Action<string> write)
        {
            if (Kept)
                return;
            try {
                Directory.CreateDirectory (System.IO.Path.GetDirectoryName (Path));
                write (Path);
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                Logger.WriteLine ("Failed to save settings to " + Path + ": " + e.Message, Logger.Severity.Warning);
            }
        }
    }
}
