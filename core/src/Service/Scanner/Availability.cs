using KRPC.Mods;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// The game scenes a procedure is available in, and the mod integrations it requires.
    /// </summary>
    sealed class Availability
    {
        internal Availability (GameScene gameScene, ModRequirement requiredMods)
        {
            GameScene = gameScene;
            RequiredMods = requiredMods;
        }

        internal GameScene GameScene { get; private set; }

        /// <summary>
        /// The mod integrations required, or null if none.
        /// </summary>
        internal ModRequirement RequiredMods { get; private set; }
    }
}
