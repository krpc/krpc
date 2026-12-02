using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace KRPC.Utils
{
    /// <summary>
    /// A game's settings file. Reads its text, backs up a file that does not parse, and saves
    /// over it. A file that cannot be read, or that does not parse and cannot be backed up, is
    /// kept: the settings are not saved until a later read succeeds, or the player chooses the
    /// defaults in the server window. The game parses and writes the settings.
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
        /// The server window's text for a read that kept the file, or null. The window asks
        /// the player to retry the read or use the defaults.
        /// </summary>
        public string ReadError { get; private set; }

        /// <summary>
        /// Whether the player pressed Retry less than one second ago. The server window hides
        /// the read error meanwhile, so that a retry that fails again shows.
        /// </summary>
        public bool Retrying {
            get { return sinceRetry.IsRunning && sinceRetry.Elapsed < RetryInterval; }
        }

        readonly Stopwatch sinceRetry = new Stopwatch ();

        /// <summary>
        /// The server window's text for the last save, when it failed, or null.
        /// </summary>
        public string SaveError { get; private set; }

        /// <summary>
        /// The number of attempts of the first read, one second apart. A file sync client can
        /// hold the file open for a moment.
        /// </summary>
        public const int StartupAttempts = 3;

        static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds (1);

        /// <summary>
        /// The text of the file, or null when there is no file or it cannot be read. A file
        /// that cannot be read, such as while another program holds it open, is tried again,
        /// one second apart, up to the given number of attempts, then kept.
        /// </summary>
        public string Read (int attempts)
        {
            Kept = false;
            ReadError = null;
            if (!File.Exists (Path))
                return null;
            for (var attempt = 1; ; attempt++) {
                try {
                    return File.ReadAllText (Path);
                } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                    if (attempt >= attempts) {
                        Logger.WriteLine ("Failed to read settings from " + Path + ", keeping the file until the player retries or uses the defaults: " + e.Message, Logger.Severity.Warning);
                        Kept = true;
                        ReadError = "Failed to read the server settings from " + Path + ": " + e.Message;
                        return null;
                    }
                }
                Wait (RetryInterval);
            }
        }

        /// <summary>
        /// Read the file again, in one attempt, after the player pressed Retry.
        /// </summary>
        public string Retry ()
        {
            sinceRetry.Restart ();
            return Read (1);
        }

        /// <summary>
        /// Waits between the attempts of a read. Tests replace it.
        /// </summary>
        internal Action<TimeSpan> Wait { get; set; } = Thread.Sleep;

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
        /// Stop keeping a file that cannot be read, so that the defaults are saved over it.
        /// Copies it to a .bak file first, when it can.
        /// </summary>
        public void UseDefaults ()
        {
            try {
                File.Copy (Path, Path + ".bak", true);
                Logger.WriteLine ("Copied settings that could not be read from " + Path + " to " + Path + ".bak, replacing it with the defaults", Logger.Severity.Warning);
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                Logger.WriteLine ("Failed to copy settings that could not be read from " + Path + " to " + Path + ".bak, replacing it with the defaults without a backup: " + e.Message, Logger.Severity.Warning);
            }
            Kept = false;
            ReadError = null;
        }

        /// <summary>
        /// Save the settings, unless the file is kept. Creates the directory, then writes the
        /// file at <see cref="Path"/> with the given function. A failure to write is logged, and
        /// held in <see cref="SaveError"/> until a save succeeds.
        /// </summary>
        public void Save (Action<string> write)
        {
            if (Kept)
                return;
            try {
                Directory.CreateDirectory (System.IO.Path.GetDirectoryName (Path));
                write (Path);
                SaveError = null;
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                Logger.WriteLine ("Failed to save settings to " + Path + ": " + e.Message, Logger.Severity.Warning);
                SaveError = "Failed to save the server settings: " + e.Message;
            }
        }
    }
}
