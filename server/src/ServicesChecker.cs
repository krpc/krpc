using System;
using System.IO;
using KRPC.UI;
using KRPC.Utils;
using UnityEngine;

namespace KRPC
{
    /// <summary>
    /// Starts kRPC once, which checks the services and creates the core when kRPC can run.
    /// The loading screen runs it as its last step, after each mod has set up and the parts
    /// have loaded.
    /// </summary>
    static class ServicesChecker
    {
        static GameMod mod;
        static bool started;

        /// <summary>
        /// The core, or null when kRPC cannot run. Starts kRPC if the loading screen has not.
        /// </summary>
        internal static Core Core {
            get {
                Run ();
                return mod == null ? null : mod.Core;
            }
        }

        /// <summary>
        /// The problems found as kRPC started, or null if the start failed. Starts kRPC if the
        /// loading screen has not.
        /// </summary>
        internal static ProblemsModel Problems {
            get {
                Run ();
                return mod == null ? null : mod.Problems;
            }
        }

        /// <summary>
        /// Start kRPC, if it has not started.
        /// </summary>
        internal static void Run ()
        {
            if (started)
                return;
            started = true;
            InitLogger ();
            string running, builtFor;
            GameVersions (out running, out builtFor);
            try {
                mod = GameMod.Start (new GameModInfo {
                    Game = "KSP",
                    RunningVersion = running,
                    BuiltForVersion = builtFor,
                    Assemblies = new Utils.GameModAssemblies (),
                    SettingsPath = ConfigNodeSettings.Path,
                    SettingsFormat = new ConfigNodeSettings (),
                    LogPath = Path.GetFullPath (KSPUtil.ApplicationRootPath + "KSP.log"),
                    Version = typeof (ServicesChecker).Assembly.InformationalVersion ()
                });
            } catch (Exception exn) {
                Utils.Logger.WriteLine ("kRPC is disabled, as it failed to start: " + exn, Utils.Logger.Severity.Error);
            }
        }

        // The version check is best effort, and kRPC runs without it
        static void GameVersions (out string running, out string builtFor)
        {
            running = null;
            builtFor = null;
            try {
                running = new Version (Versioning.version_major, Versioning.version_minor, Versioning.Revision).ToString ();
                var version = new Version (((AssemblyKSPVersionAttribute)typeof (ServicesChecker).Assembly
                    .GetCustomAttributes (typeof (AssemblyKSPVersionAttribute), false) [0]).Version);
                builtFor = new Version (version.Major, version.Minor, version.Build).ToString ();
            } catch (Exception exn) {
                Utils.Logger.WriteLine ("Failed to read the game version: " + exn, Utils.Logger.Severity.Error);
            }
        }

        static void InitLogger ()
        {
            Utils.Logger.Writer = (msg, severity) => {
                switch (severity) {
                    case Utils.Logger.Severity.Warning:
                        UnityEngine.Debug.LogWarning (msg);
                        break;
                    case Utils.Logger.Severity.Error:
                        UnityEngine.Debug.LogError (msg);
                        break;
                    default:
                        UnityEngine.Debug.Log (msg);
                        break;
                }
            };
        }
    }

    /// <summary>
    /// Shows the problems window at the first main menu of each launch, unless the player
    /// hid these problems.
    /// </summary>
    [KSPAddon (KSPAddon.Startup.MainMenu, true)]
    public sealed class ServicesProblemsAddon : MonoBehaviour
    {
        /// <summary>
        /// Show the window, if there are problems the player has not hidden.
        /// </summary>
        public void Start ()
        {
            var problems = ServicesChecker.Problems;
            if (problems == null || !problems.ShowAtStart)
                return;
            var window = gameObject.AddComponent<UI.ProblemsWindow> ();
            window.Closable = true;
            window.Visible = true;
        }
    }

    /// <summary>
    /// The loading screen step that runs <see cref="ServicesChecker"/>.
    /// </summary>
    sealed class ServicesCheckerLoadingStep : LoadingSystem
    {
        bool ready;

        public override bool IsReady ()
        {
            return ready;
        }

        public override string ProgressTitle ()
        {
            return "kRPC";
        }

        public override float ProgressFraction ()
        {
            return ready ? 1f : 0f;
        }

        public override void StartLoad ()
        {
            ServicesChecker.Run ();
            ready = true;
        }
    }

    /// <summary>
    /// Adds <see cref="ServicesCheckerLoadingStep"/> to the end of the loading screen's steps.
    /// </summary>
    [KSPAddon (KSPAddon.Startup.Instantly, true)]
    public sealed class ServicesCheckerAddon : MonoBehaviour
    {
        /// <summary>
        /// Add the step. Without a loading screen, the first read of
        /// <see cref="ServicesChecker.Core"/> starts kRPC.
        /// </summary>
        public void Awake ()
        {
            if (LoadingScreen.Instance != null)
                LoadingScreen.Instance.loaders.Add (gameObject.AddComponent<ServicesCheckerLoadingStep> ());
        }
    }
}
