using System;
using System.Collections.Generic;
using System.Linq;

namespace KRPC.Mods
{
    /// <summary>
    /// Every assembly loaded from a file, for a game with no list of its mods' assemblies.
    /// </summary>
    public sealed class AppDomainAssemblies : IModAssemblies
    {
        /// <summary>
        /// The loaded assemblies, each with the path of its file.
        /// </summary>
        public IEnumerable<LoadedAssembly> Loaded {
            get {
                return AppDomain.CurrentDomain.GetAssemblies ()
                    .Where (x => !x.IsDynamic && x.Location.Length > 0)
                    .Select (x => new LoadedAssembly (x, x.Location));
            }
        }
    }
}
