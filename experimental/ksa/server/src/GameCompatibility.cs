using System;
using System.Collections.Generic;
using System.Linq;
using KSA;
using Logger = KRPC.Utils.Logger;

namespace KRPC.KSA
{
    /// <summary>
    /// The game version the mod was built against, the running one, and the RPCs broken by a
    /// game patch that failed to apply.
    /// </summary>
    static class GameCompatibility
    {
        /// <summary>
        /// The KSA version the mod was built against.
        /// </summary>
        internal static Version BuiltFor {
            get { return typeof (GameCompatibility).Assembly.GetReferencedAssemblies ().First (x => x.Name == "KSA").Version; }
        }

        /// <summary>
        /// The version of the running game.
        /// </summary>
        internal static Version Running {
            get { return typeof (Universe).Assembly.GetName ().Version; }
        }

        static readonly List<KeyValuePair<string, string>> patchBreakages = new List<KeyValuePair<string, string>> ();

        /// <summary>
        /// The RPCs that need a game patch that failed to apply, as service, class and member
        /// names, each with the patch.
        /// </summary>
        internal static IList<KeyValuePair<string, string>> PatchBreakages {
            get { return patchBreakages; }
        }

        /// <summary>
        /// Record a game patch that failed to apply, and log the RPCs that need it.
        /// </summary>
        internal static void PatchFailed (string patch, string error, params string [] rpcs)
        {
            Logger.WriteLine ("Failed to patch " + patch + ", needed by " + string.Join (", ", rpcs) + ": " + error, Logger.Severity.Error);
            foreach (var rpc in rpcs)
                patchBreakages.Add (new KeyValuePair<string, string> (rpc, patch));
        }
    }
}
