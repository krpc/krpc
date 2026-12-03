using System;
using System.Collections.Generic;
using KRPC.Mods;
using KRPC.Service;
using KRPC.Settings;
using KRPC.UI;

namespace KRPC
{
    /// <summary>
    /// The game's inputs to start kRPC: where it finds the services, its settings file, and
    /// what it checks itself.
    /// </summary>
    public sealed class GameModInfo
    {
        /// <summary>
        /// The game's name, such as "KSP".
        /// </summary>
        public string Game { get; set; }

        /// <summary>
        /// The version of the running game, or null if it is not known.
        /// </summary>
        public string RunningVersion { get; set; }

        /// <summary>
        /// The game version kRPC was built for, or null if it is not known.
        /// </summary>
        public string BuiltForVersion { get; set; }

        /// <summary>
        /// The assemblies the mod integrations bind to.
        /// </summary>
        public IModAssemblies Assemblies { get; set; }

        /// <summary>
        /// The path of the settings file.
        /// </summary>
        public string SettingsPath { get; set; }

        /// <summary>
        /// The format of the settings file.
        /// </summary>
        public ISettingsFormat SettingsFormat { get; set; }

        /// <summary>
        /// Where the game writes its log, for the problems window.
        /// </summary>
        public string LogPath { get; set; }

        /// <summary>
        /// The version of kRPC, for the clients.
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// Apply the game's patches, or null if it has none. Runs when kRPC can run, after the
        /// core is created and before the services are checked against the game.
        /// </summary>
        public Action Patch { get; set; }

        /// <summary>
        /// The RPCs that need a game patch that failed to apply, each with the patch. Read
        /// after <see cref="Patch"/>.
        /// </summary>
        public IEnumerable<KeyValuePair<string, string>> FailedPatches { get; set; } = new KeyValuePair<string, string> [0];

        /// <summary>
        /// The game code that kRPC cannot use and that no RPC needs, such as a game patch that
        /// failed to apply, each with what the player loses. Read after <see cref="Patch"/>.
        /// </summary>
        public IEnumerable<KeyValuePair<string, string>> UnusableGameCode { get; set; } = new KeyValuePair<string, string> [0];
    }

    /// <summary>
    /// kRPC in a game: the problems found as it started, and its core when it can run.
    /// </summary>
    public sealed class GameMod
    {
        GameMod (Core core, ProblemsModel problems)
        {
            Core = core;
            Problems = problems;
        }

        /// <summary>
        /// The core, or null when kRPC cannot run.
        /// </summary>
        public Core Core { get; private set; }

        /// <summary>
        /// The problems found as kRPC started.
        /// </summary>
        public ProblemsModel Problems { get; private set; }

        /// <summary>
        /// Start kRPC in a game, once. Binds the mod integrations and scans the services. When
        /// kRPC can run, registers the protocols, creates the core, which loads the settings,
        /// and patches the game. A failure there disables kRPC, as a problem. Then checks the
        /// services against the game.
        /// </summary>
        /// <remarks>
        /// With kRPC disabled, the problems cannot be hidden. With its services not loaded, the
        /// settings file is neither read nor created.
        /// </remarks>
        public static GameMod Start (GameModInfo info)
        {
            Core core = null;
            ModAssembly.Load (info.Assemblies);
            if (ServiceProblems.Load (info.Assemblies)) {
                try {
                    // The protocols give the default settings, so they come before the file
                    Configuration.RegisterProtocols ();
                    core = new Core (new SettingsStore (info.SettingsPath, info.SettingsFormat));
                    core.Version = info.Version;
                    if (info.Patch != null)
                        info.Patch ();
                } catch (Exception exn) {
                    if (core != null)
                        core.Dispose ();
                    core = null;
                    ServiceProblems.StartFailed (exn);
                }
            }
            ServiceProblems.CheckGame (info.Game, info.RunningVersion, info.BuiltForVersion, info.FailedPatches, info.UnusableGameCode);
            return new GameMod (core, new ProblemsModel (core == null ? null : core.Settings, info.LogPath));
        }
    }
}
