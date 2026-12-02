using System.Collections.Generic;
using System.Linq;

namespace KRPC.Mods
{
    /// <summary>
    /// The assemblies the game has loaded, found by name.
    /// </summary>
    public static class ModAssembly
    {
        static HashSet<string> names = new HashSet<string> ();

        /// <summary>
        /// Whether the game has loaded the assembly of the given name.
        /// </summary>
        public static bool IsLoaded (string name)
        {
            return names.Contains (name);
        }

        // The game loads every mod before kRPC starts
        internal static void Load (IModAssemblies assemblies)
        {
            names = new HashSet<string> (assemblies.Loaded.Select (x => x.Assembly.GetName ().Name));
        }
    }
}
