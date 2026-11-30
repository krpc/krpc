using System;
using KRPC.Mods;

namespace KRPC.Mods
{
    /// <summary>
    /// A type of a mod that kRPC requires is not in the installed version of the mod.
    /// </summary>
    public sealed class ModTypeMissingException : Exception
    {
        /// <summary>
        /// Create the exception for the type of the given mod.
        /// </summary>
        public ModTypeMissingException (string mod, string type)
        {
            Mod = mod;
            Type = type;
        }

        /// <summary>
        /// The message without the name of the mod.
        /// </summary>
        internal string Reason {
            get { return "type " + Type + " is not available in the installed version"; }
        }

        /// <summary>
        /// The name of the mod, then the reason.
        /// </summary>
        public override string Message {
            get { return Mod + ": " + Reason; }
        }

        /// <summary>
        /// The name of the mod.
        /// </summary>
        public string Mod { get; private set; }

        /// <summary>
        /// The name of the type.
        /// </summary>
        public string Type { get; private set; }
    }
}
