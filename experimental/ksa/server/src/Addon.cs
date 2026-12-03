using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Brutal.ImGuiApi;
using Brutal.Logging;
using HarmonyLib;
using KRPC.KSA.UI;
using KRPC.Mods;
using KRPC.Server;
using KRPC.Settings;
using KRPC.Service;
using KRPC.UI;
using KRPC.Utils;
using KSA;
using StarMap.API;
using StarMap.API.Services;
using Logger = KRPC.Utils.Logger;

namespace KRPC.KSA
{
    /// <summary>
    /// StarMap entry point for kRPC for KSA. Starts the server and runs it once per frame.
    /// All of the StarMap and game lifecycle code is in this file.
    /// </summary>
    [StarMapMod]
    public sealed class Addon
    {
        static readonly LogCategory log = LogCategory.Make ("kRPC");

        static Addon instance;

        readonly Harmony harmony = new Harmony ("kRPC");
        readonly string modDirectory;
        readonly IModMenuService menu;
        Core core;
        // Whether the server was updated before the solver step of the current frame
        bool updatedThisFrame;
        double unpausedSpeed = 1.0;

        /// <summary>
        /// Construct the addon. StarMap creates one instance, and passes its mod menu.
        /// </summary>
        public Addon (IModMenuService menu)
        {
            instance = this;
            this.menu = menu;
            modDirectory = Path.GetDirectoryName (typeof (Addon).Assembly.Location);
        }

        /// <summary>
        /// Start the server, once the game has loaded every mod.
        /// </summary>
        [StarMapAllModsLoaded]
        public void OnAllModsLoaded ()
        {
            InitLogger ();
            ResolveSerialPortsNative ();
            LoadServiceAssemblies ();

            // The kRPC item in StarMap's Mods menu, kept for the life of the game
            menu.AddModMenuItem ("kRPC", () => (MainWindow ?? (ConsoleWindow)ProblemsWindow)?.SetShown (true));
            ConsoleWindow.BindGame ();

            GameMod mod;
            try {
                mod = GameMod.Start (new GameModInfo {
                    Game = "KSA",
                    RunningVersion = GameCompatibility.Running.ToString (),
                    BuiltForVersion = GameCompatibility.BuiltFor.ToString (),
                    Assemblies = new AppDomainAssemblies (),
                    SettingsPath = TomlSettings.Path,
                    SettingsFormat = new TomlSettings (),
                    LogPath = LogDirectory,
                    Version = typeof (Addon).Assembly.InformationalVersion (),
                    Patch = Patch,
                    FailedPatches = GameCompatibility.PatchBreakages,
                    UnusableGameCode = GameCompatibility.UnusableCode
                });
            } catch (Exception exn) {
                Logger.WriteLine ("kRPC is disabled, as it failed to start: " + exn, Logger.Severity.Error);
                return;
            }
            Problems = mod.Problems;
            if (mod.Core == null)
                return;
            core = mod.Core;
            core.Prompts.View = new PromptPopup.View ();

            CallContext.GameScene = GameScene.None;
            CallContext.IsPaused = Universe.IsPaused;
            CallContext.Pause = Pause;
            CallContext.Unpause = Unpause;
        }

        // The patches the services need. A hook does nothing until the core is set
        void Patch ()
        {
            // The server runs on the main thread between the frame's vehicle solver results
            // being applied and the next solver step being queued. Vehicle state is settled
            // there, and control inputs written there feed the next step
            TryPatch ("Universe.ExecuteNextVehicleSolvers", "the server updates after each frame instead", () =>
                harmony.Patch (Required (typeof (Universe), nameof (Universe.ExecuteNextVehicleSolvers)),
                    prefix: Hook (nameof (BeforeVehicleSolvers))));

            // A save load replaces every vehicle, which the core counts as a new game state
            TryPatch ("Universe.DeserializeSave", new [] { "KRPC.GameStateLoads" }, () =>
                harmony.Patch (Required (typeof (Universe), nameof (Universe.DeserializeSave)),
                    postfix: Hook (nameof (AfterSaveLoaded))));

            TryPatch ("the tank transfer window checks", new [] { "KSA.Tank.TransferMode" }, PatchTankTransfers);

            // The game resets its gizmos at the start of each frame, and renders them after
            // its pre-render step. Text is drawn over the overlay, which needs no patch
            TryPatch ("Program.OnPreRender", new [] {
                "KSA.Drawing.AddLine", "KSA.Drawing.AddDirection", "KSA.Drawing.AddPolyline", "KSA.Drawing.AddCircle",
                "KSA.Drawing.AddArc", "KSA.Drawing.AddBox", "KSA.Drawing.AddSphere"
            }, () => harmony.Patch (Required (typeof (Program), "OnPreRender"), prefix: Hook (nameof (BeforePreRender))));
        }

        // The folder of the game's log files
        static string LogDirectory {
            get { return Path.Combine (global::KSA.Constants.DocumentsFolderPath, "logs"); }
        }

        /// <summary>
        /// The kRPC window, created on the first UI frame.
        /// </summary>
        MainWindow MainWindow { get; set; }

        /// <summary>
        /// The server statistics window, created on the first UI frame.
        /// </summary>
        internal InfoWindow InfoWindow { get; private set; }

        /// <summary>
        /// The server settings window, created on the first UI frame.
        /// </summary>
        internal SettingsWindow SettingsWindow { get; private set; }

        /// <summary>
        /// The problems found as kRPC loaded.
        /// </summary>
        internal ProblemsModel Problems { get; private set; }

        /// <summary>
        /// The problems window, created on the first UI frame. Shown then if there are problems
        /// the player has not hidden.
        /// </summary>
        internal ProblemsWindow ProblemsWindow { get; private set; }

        /// <summary>
        /// Draw the overlay of the drawing objects, the windows added by clients, and the kRPC
        /// windows, with the problems window in front.
        /// </summary>
        [StarMapBeforeGui]
        public void OnBeforeGui (double dt)
        {
            if (Problems == null)
                return;
            ProblemsWindow ??= new ProblemsWindow (Problems);
            if (core != null) {
                Utils.Drawables.DrawOverlay ();
                Utils.Windows.Draw ();
                DrawServerWindows ();
            }
            ProblemsWindow.Draw ();
        }

        // Create the server windows, which need the game's UI to be up, draw them, and save
        // their visibility, position and size when they change
        void DrawServerWindows ()
        {
            var c = core.Configuration;
            if (MainWindow == null) {
                InfoWindow = new InfoWindow (core.Info, c.InfoWindowVisible, c.InfoWindowPosition);
                SettingsWindow = new SettingsWindow (core.ServerWindow, c.SettingsWindowVisible, c.SettingsWindowPosition);
                MainWindow = new MainWindow (this, core, core.ServerWindow);
                InfoWindow.Beside = new ConsoleWindow [] { MainWindow, SettingsWindow };
                SettingsWindow.Beside = new ConsoleWindow [] { MainWindow, InfoWindow };
                // Open while the settings file cannot be read, to ask the player what to do
                if (core.Settings.ReadError != null)
                    MainWindow.SetShown (true);
            }
            MainWindow.Draw ();
            SettingsWindow.Draw ();
            InfoWindow.Draw ();
            // Window rectangles are saved once a move or resize has finished
            var moving = ImGui.IsMouseDown (ImGuiMouseButton.Left);
            if (MainWindow.IsShown != c.MainWindowVisible || InfoWindow.IsShown != c.InfoWindowVisible ||
                SettingsWindow.IsShown != c.SettingsWindowVisible ||
                (!moving && (!MainWindow.SavedRect.Equals (c.MainWindowPosition) ||
                    !InfoWindow.SavedRect.Equals (c.InfoWindowPosition) ||
                    !SettingsWindow.SavedRect.Equals (c.SettingsWindowPosition)))) {
                c.MainWindowVisible = MainWindow.IsShown;
                c.InfoWindowVisible = InfoWindow.IsShown;
                c.SettingsWindowVisible = SettingsWindow.IsShown;
                c.MainWindowPosition = MainWindow.SavedRect;
                c.InfoWindowPosition = InfoWindow.SavedRect;
                c.SettingsWindowPosition = SettingsWindow.SavedRect;
                core.Settings.Save ();
            }
        }

        /// <summary>
        /// Update the server after a frame that did not reach the solver step.
        /// </summary>
        [StarMapAfterOnFrame]
        public void OnAfterFrame (double currentPlayerTime, double dtPlayer)
        {
            if (!updatedThisFrame)
                Update ();
            updatedThisFrame = false;
            // The frame's length runs from the end of the previous frame, as the server updates
            // at the solver step or here
            if (core != null) {
                // A game is loaded while the game has a system
                core.SetInGame (Universe.CurrentSystem != null);
                core.EndFrame ();
            }
            // Every frame, so that a disconnected client's objects go while the game is
            // paused or no server runs
            ClientOwnedState.Sweep ();
        }

        /// <summary>
        /// Stop the server, and close the connection prompt.
        /// </summary>
        [StarMapUnload]
        public void OnUnload ()
        {
            harmony.UnpatchAll (harmony.Id);
            if (core != null) {
                core.Dispose ();
            }
        }

        /// <summary>
        /// Apply a game patch that no RPC needs. A patch that does not fit the running game is
        /// listed in the kRPC Problems window, with what the player loses.
        /// </summary>
        static void TryPatch (string patch, string loss, Action apply)
        {
            try {
                apply ();
            } catch (Exception e) {
                GameCompatibility.CannotUse (patch, e.Message, loss);
            }
        }

        /// <summary>
        /// Apply a game patch that RPCs need. A patch that does not fit the running game reports
        /// the RPCs broken, in the kRPC Problems window.
        /// </summary>
        /// <remarks>
        /// The patch is applied in a method of its own, the delegate, so that a game member
        /// missing from the running game fails when that method is compiled, inside the try.
        /// </remarks>
        static void TryPatch (string patch, string [] rpcs, Action apply)
        {
            try {
                apply ();
            } catch (Exception e) {
                GameCompatibility.PatchFailed (patch, e.Message, rpcs);
            }
        }

        /// <summary>
        /// A game method that a patch needs, or throws if the running game lacks it.
        /// </summary>
        internal static MethodInfo Required (Type type, string name)
        {
            return AccessTools.Method (type, name) ?? throw new MissingMethodException (type.FullName, name);
        }

        static HarmonyMethod Hook (string name)
        {
            return new HarmonyMethod (typeof (Addon).GetMethod (name, BindingFlags.NonPublic | BindingFlags.Static));
        }

        /// <summary>
        /// The game runs a tank transfer only while the part window is open, and resets the
        /// transfer mode otherwise. We patch its window checks so that the modes clients set
        /// pass them.
        /// </summary>
        /// <remarks>
        /// A method patched before a failure keeps its patch, which only widens a check for
        /// tanks whose mode a client set.
        /// </remarks>
        void PatchTankTransfers ()
        {
            var transpiler = Hook (nameof (TankWindowCheckTranspiler));
            foreach (var name in new [] { "UpdateTransfers", "IsTransferBlockedOnPower", "IsTransferBlockedOnDisabledDonor" }) {
                windowChecksReplaced = 0;
                harmony.Patch (Required (typeof (global::KSA.Tank), name), transpiler: transpiler);
                if (windowChecksReplaced == 0)
                    throw new InvalidOperationException ("Tank." + name + " has no part window check");
            }
            Utils.TankTransfers.Patched = true;
        }

        static int windowChecksReplaced;

        static IEnumerable<CodeInstruction> TankWindowCheckTranspiler (IEnumerable<CodeInstruction> instructions)
        {
            var windowOpen = AccessTools.PropertyGetter (typeof (global::KSA.Part), nameof (global::KSA.Part.IsPartWindowOpen));
            var check = typeof (Utils.TankTransfers).GetMethod (nameof (Utils.TankTransfers.IsPartWindowOpen));
            var result = new List<CodeInstruction> (instructions);
            foreach (var instruction in result) {
                if (instruction.Calls (windowOpen)) {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = check;
                    windowChecksReplaced++;
                }
            }
            return result;
        }

        // The hooks below run inside game methods, so each catches its exceptions. An
        // exception escaping a hook would fail the game's method

        static void AfterSaveLoaded ()
        {
            try {
                GameState.Changed ();
                instance.core?.GameLoaded ();
            } catch (Exception e) {
                Logger.WriteLine ("Save load hook failed: " + e, Logger.Severity.Error);
            }
        }

        static void BeforePreRender ()
        {
            try {
                Utils.Drawables.DrawGizmos ();
            } catch (Exception e) {
                Logger.WriteLine ("Drawing failed: " + e, Logger.Severity.Error);
            }
        }

        static void BeforeVehicleSolvers ()
        {
            instance.updatedThisFrame = true;
            instance.Update ();
        }

        void Update ()
        {
            if (core == null || !core.AnyRunning)
                return;
            try {
                if (core.Configuration.PauseServerWithGame && Universe.IsPaused ())
                    return;
                // Flight covers a loaded system with no vehicle under control, e.g. after the
                // controlled vehicle is destroyed
                CallContext.GameScene = Universe.CurrentSystem != null ? GameScene.Flight : GameScene.None;
                Utils.ObjectSweep.Update ();
                core.Update ();
            } catch (Exception e) {
                Logger.WriteLine ("Server update failed: " + e, Logger.Severity.Error);
            }
        }

        void Pause ()
        {
            if (!Universe.IsPaused ())
                unpausedSpeed = Universe.SimulationSpeed;
            Universe.SetSimulationSpeed (0.0, alert: false);
        }

        void Unpause ()
        {
            Universe.SetSimulationSpeed (unpausedSpeed);
        }

        /// <summary>
        /// Load the native library of System.IO.Ports from the mod's runtimes folder. StarMap
        /// resolves the mod's managed assemblies through its deps.json, but not its native
        /// libraries.
        /// </summary>
        void ResolveSerialPortsNative ()
        {
            // System.IO.Ports calls the Windows API directly
            if (OperatingSystem.IsWindows ())
                return;
            var rid = RuntimeFolder ();
            if (rid == null)
                return;
            var extension = OperatingSystem.IsMacOS () ? ".dylib" : ".so";
            // A platform the mod carries no library for has no folder, and falls through to the
            // default probing
            var context = AssemblyLoadContext.GetLoadContext (typeof (System.IO.Ports.SerialPort).Assembly);
            context.ResolvingUnmanagedDll += (assembly, name) => {
                if (name != "libSystem.IO.Ports.Native")
                    return IntPtr.Zero;
                var path = Path.Combine (modDirectory, "runtimes", rid, "native", name + extension);
                return NativeLibrary.TryLoad (path, out var handle) ? handle : IntPtr.Zero;
            };
        }

        /// <summary>
        /// The name of the mod's folders for the running platform, as <c>os-arch</c>, or null
        /// for an operating system the mod has no builds for.
        /// </summary>
        internal static string RuntimeFolder ()
        {
            string os;
            if (OperatingSystem.IsWindows ())
                os = "win";
            else if (OperatingSystem.IsLinux ())
                os = "linux";
            else if (OperatingSystem.IsMacOS ())
                os = "osx";
            else
                return null;
            return os + "-" + RuntimeInformation.ProcessArchitecture.ToString ().ToLowerInvariant ();
        }

        static void InitLogger ()
        {
            Logger.Writer = (message, severity) => {
                switch (severity) {
                case Logger.Severity.Error:
                    log.Error ($"{message}");
                    break;
                case Logger.Severity.Warning:
                    log.Warning ($"{message}");
                    break;
                case Logger.Severity.Debug:
                    log.Debug ($"{message}");
                    break;
                default:
                    log.Info ($"{message}");
                    break;
                }
            };
        }

        /// <summary>
        /// Load the service assemblies in the mod folder, so that the service scan finds them.
        /// </summary>
        /// <remarks>
        /// StarMap loads only the entry assembly. The services are loaded into its load
        /// context, which also resolves their dependencies from the mod folder.
        /// </remarks>
        void LoadServiceAssemblies ()
        {
            var context = AssemblyLoadContext.GetLoadContext (typeof (Addon).Assembly);
            context.Resolving += (ctx, name) => {
                var path = Path.Combine (modDirectory, name.Name + ".dll");
                return File.Exists (path) ? ctx.LoadFromAssemblyPath (path) : null;
            };
            foreach (var path in Directory.GetFiles (modDirectory, "KRPC.KSA.*.dll")) {
                var assembly = context.LoadFromAssemblyPath (path);
                Logger.WriteLine ("Loaded " + assembly.GetName ().Name);
            }
        }
    }
}
