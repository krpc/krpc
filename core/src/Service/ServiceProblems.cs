using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KRPC.Mods;
using KRPC.Service.Scanner;
using KRPC.Utils;

namespace KRPC.Service
{
    /// <summary>
    /// The problems found while loading the services, for a server to show the player.
    /// </summary>
    public static class ServiceProblems
    {
        static readonly List<ProblemCategory> added = new List<ProblemCategory> ();
        static IList<ProblemCategory> categories;
        static bool loaded;

        /// <summary>
        /// Bind the mod integrations, then scan the services and log their problems, once.
        /// Returns false if kRPC cannot run, as when the KRPC service is not available. A
        /// problem in any other service leaves out only the members it affects.
        /// </summary>
        internal static bool Load (IModAssemblies assemblies)
        {
            if (!loaded) {
                loaded = true;
                try {
                    ModAPI.LoadAll (assemblies);
                    Services.Init ();
                } catch (Exception exn) {
                    failure = exn;
                    categories = null;
                    Logger.WriteLine ("kRPC is disabled, as its services failed to load: " + exn, Logger.Severity.Error);
                }
            }
            return failure == null;
        }

        /// <summary>
        /// Why kRPC cannot run, or null if it can.
        /// </summary>
        static Exception failure;

        // Whether kRPC failed to start after its services loaded
        static bool startFailed;

        /// <summary>
        /// Whether kRPC cannot run, as its services failed to load or it failed to start.
        /// </summary>
        public static bool Disabled {
            get { return failure != null || startFailed; }
        }

        /// <summary>
        /// Record that kRPC failed to start after its services loaded, which disables it.
        /// </summary>
        internal static void StartFailed (Exception exn)
        {
            startFailed = true;
            Logger.WriteLine ("kRPC is disabled, as it failed to start: " + exn, Logger.Severity.Error);
            Add (new ProblemCategory ("kRPC is disabled, as it failed to start", new [] { exn.Message }));
        }

        /// <summary>
        /// Check the services against the running game, after <see cref="Load"/>, and add
        /// the problems found: a game version other than the one kRPC was built for, the RPCs
        /// that use a member missing from the game or a mod, and the game code kRPC cannot
        /// use. The game passes the RPCs that need a game patch that failed to apply, each with
        /// the patch, and the game code it cannot use that no RPC needs, each with what the
        /// player loses.
        /// </summary>
        /// <remarks>
        /// The check for missing members is best effort, so a game version other than the one
        /// kRPC was built and tested for is a problem even when it finds none.
        /// </remarks>
        internal static void CheckGame (string game, string running, string builtFor,
            IEnumerable<KeyValuePair<string, string>> failedPatches, IEnumerable<KeyValuePair<string, string>> unusableCode)
        {
            var version = GetVersionCategory (game, running, builtFor);
            if (version != null)
                AddAndLog (version, Logger.Severity.Warning);
            var missing = new List<KeyValuePair<string, string>> ();
            if (failure == null) {
                try {
                    var timer = Stopwatch.StartNew ();
                    missing.AddRange (BrokenProcedures.Find ());
                    Logger.WriteLine ("Checked the RPCs for missing members in " + timer.ElapsedMilliseconds + " ms", Logger.Severity.Debug);
                } catch (Exception exn) {
                    Logger.WriteLine ("Failed to check the RPCs for missing members: " + exn, Logger.Severity.Error);
                }
            }
            var broken = GetBrokenCategory (missing, failedPatches);
            if (broken != null)
                AddAndLog (broken, Logger.Severity.Error);
            var unusable = GetUnusableCodeCategory (unusableCode);
            if (unusable != null)
                AddAndLog (unusable, Logger.Severity.Error);
        }

        static void AddAndLog (ProblemCategory category, Logger.Severity severity)
        {
            Logger.WriteLine (category.Title + ":\n  " + string.Join ("\n  ", category.Lines.ToArray ()), severity);
            Add (category);
        }

        /// <summary>
        /// The category for a game version other than the one kRPC was built for, or null if
        /// it is that version, or either version is not known.
        /// </summary>
        internal static ProblemCategory GetVersionCategory (string game, string running, string builtFor)
        {
            if (running == null || builtFor == null || running == builtFor)
                return null;
            return new ProblemCategory ("Untested game version", new [] { "kRPC was built for " + game + " " + builtFor + ", and this is " + game + " " + running });
        }

        /// <summary>
        /// The category of broken RPCs, each once, sorted, as <c>RPC: reason</c>, or null if
        /// there are none. <paramref name="missing"/> gives each RPC with the member it is
        /// missing, and <paramref name="failedPatches"/> with the game patch it needs.
        /// </summary>
        internal static ProblemCategory GetBrokenCategory (
            IEnumerable<KeyValuePair<string, string>> missing, IEnumerable<KeyValuePair<string, string>> failedPatches)
        {
            var reasons = new SortedDictionary<string, string> (StringComparer.Ordinal);
            var broken = missing.Concat (failedPatches.Select (x => new KeyValuePair<string, string> (x.Key, "needs the patch of " + x.Value)));
            foreach (var rpc in broken) {
                if (!reasons.ContainsKey (rpc.Key))
                    reasons [rpc.Key] = rpc.Value;
            }
            if (reasons.Count == 0)
                return null;
            return new ProblemCategory ("Broken RPCs", reasons.Select (x => x.Key + ": " + x.Value).ToList ());
        }

        /// <summary>
        /// The category of game code that kRPC cannot use and that no RPC needs, as
        /// <c>code: loss</c>, or null if there is none.
        /// </summary>
        internal static ProblemCategory GetUnusableCodeCategory (IEnumerable<KeyValuePair<string, string>> unusableCode)
        {
            var lines = unusableCode.Select (x => x.Key + ": " + x.Value).OrderBy (x => x, StringComparer.Ordinal).ToList ();
            if (lines.Count == 0)
                return null;
            return new ProblemCategory ("Game code kRPC cannot use", lines);
        }

        /// <summary>
        /// The errors in the services. Each left out the members it names, and the members that
        /// use them.
        /// </summary>
        internal static IList<ScanError> Errors {
            get { return failure == null ? Services.Instance.Errors : new List<ScanError> ().AsReadOnly (); }
        }

        /// <summary>
        /// The warnings about the services, which left their members in.
        /// </summary>
        internal static IList<string> Warnings {
            get { return failure == null ? Services.Instance.Warnings : new List<string> ().AsReadOnly (); }
        }

        /// <summary>
        /// The mod integrations whose mod is installed, and that failed to load or bound a
        /// member as a stub.
        /// </summary>
        public static IList<ModAPI> Mods {
            get { return mods; }
            internal set {
                mods = value;
                categories = null;
            }
        }

        static IList<ModAPI> mods = new List<ModAPI> ().AsReadOnly ();

        /// <summary>
        /// Add a category of problems a server found itself. It is listed after the others.
        /// </summary>
        internal static void Add (ProblemCategory category)
        {
            added.Add (category);
            categories = null;
        }

        /// <summary>
        /// Every problem, in categories: the members left out of each service, the other
        /// errors, the warnings, the mod integrations that failed to load, then the categories
        /// a server added. The lines of each are sorted, so the digest does not depend on the
        /// order of the scan. Empty if there are none.
        /// </summary>
        public static IList<ProblemCategory> Categories {
            get {
                if (categories == null)
                    categories = GetCategories (failure, Errors, Warnings, Mods.Where (x => !x.IsAvailable).Select (x => x.Name + ": " + x.Reason), added);
                return categories;
            }
        }

        internal static IList<ProblemCategory> GetCategories (
            Exception failure, IEnumerable<ScanError> errors, IEnumerable<string> warnings,
            IEnumerable<string> mods, IEnumerable<ProblemCategory> others)
        {
            var result = new List<ProblemCategory> ();
            if (failure != null)
                result.Add (new ProblemCategory ("kRPC is disabled, as its services failed to load", new [] { failure.Message }));
            foreach (var service in errors.GroupBy (x => x.Service ?? string.Empty).OrderBy (x => x.Key.Length == 0).ThenBy (x => x.Key, StringComparer.Ordinal)) {
                var title = service.Key.Length > 0 ? "Disabled members of " + service.Key : "Other errors";
                result.Add (new ProblemCategory (title, service.Select (x => x.InService).OrderBy (x => x, StringComparer.Ordinal).ToList ()));
            }
            var warningLines = warnings.OrderBy (x => x, StringComparer.Ordinal).ToList ();
            if (warningLines.Count > 0)
                result.Add (new ProblemCategory ("Warnings", warningLines));
            var modLines = mods.OrderBy (x => x, StringComparer.Ordinal).ToList ();
            if (modLines.Count > 0)
                result.Add (new ProblemCategory ("Disabled mod support", modLines));
            result.AddRange (others.Where (x => x.Lines.Count > 0));
            return result.AsReadOnly ();
        }

        /// <summary>
        /// A SHA-256 digest of the problems, which changes when they do, or null if there are
        /// none. The player hides problems by their digest.
        /// </summary>
        internal static string GetDigest (IList<ProblemCategory> categories)
        {
            if (categories.Count == 0)
                return null;
            var text = string.Join ("\n", categories.SelectMany (x => new [] { x.Title }.Concat (x.Lines)).ToArray ());
            using (var sha = SHA256.Create ())
                return BitConverter.ToString (sha.ComputeHash (Encoding.UTF8.GetBytes (text))).Replace ("-", string.Empty);
        }
    }

    /// <summary>
    /// A category of problems, such as the members left out of one service.
    /// </summary>
    public sealed class ProblemCategory
    {
        /// <summary>
        /// Create a category with a title, such as "Disabled members of RemoteTech", and a line
        /// for each problem.
        /// </summary>
        internal ProblemCategory (string title, IList<string> lines)
        {
            Title = title;
            Lines = lines;
        }

        /// <summary>
        /// The title of the category.
        /// </summary>
        public string Title { get; private set; }

        /// <summary>
        /// One line for each problem.
        /// </summary>
        public IList<string> Lines { get; private set; }
    }
}
