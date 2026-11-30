using System;
using KRPC.Mods;

namespace KRPC.Mods
{
    /// <summary>
    /// A member of a mod that kRPC binds to is not in the installed version of the mod.
    /// </summary>
    public sealed class ModMemberMissingException : MissingMemberException
    {
        /// <summary>
        /// Create the exception for the member of the given mod.
        /// </summary>
        public ModMemberMissingException (string mod, string member)
        {
            Mod = mod;
            Member = member;
        }

        /// <summary>
        /// The message without the name of the mod.
        /// </summary>
        internal string Reason {
            get { return Member + " is not available in the installed version"; }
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
        /// The member, qualified by the name of its type.
        /// </summary>
        public string Member { get; private set; }
    }
}
