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
        SettingsStore config;
        ConnectionPrompt connectionPrompt;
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

            // Before the services load, as the problems window of a failed load needs it too
            TryPatch ("ImGuiWindow.OnDrawUiConsole", "kRPC windows open at the game's size", () => ConsoleWindow.Patch (harmony));

            if (!ServiceProblems.Load (new AppDomainAssemblies ())) {
                Problems = new ProblemsModel (Configuration.Instance, () => { }, LogDirectory);
                CheckGame ();
                return;
            }

            core = Core.Instance;
            // Before anything that can throw, as the frame hooks update it once core is set
            connectionPrompt = new ConnectionPrompt (OpenConnectionPrompt, CloseConnectionPrompt, () => config.Save ());
            core.Version = typeof (Addon).Assembly.InformationalVersion ();
            Configuration.RegisterProtocols ();
            config = new SettingsStore (TomlSettings.Path, new TomlSettings (), Configuration.Instance);
            config.Load ();
            Problems = new ProblemsModel (config.Configuration, config.Save, LogDirectory);
            core.LoadServers ();
            core.OnClientRequestingConnection += connectionPrompt.OnClientRequestingConnection;

            CallContext.GameScene = GameScene.None;
            CallContext.IsPaused = Universe.IsPaused;
            CallContext.Pause = Pause;
            CallContext.Unpause = Unpause;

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

            AutoStartServers ();
            CheckGame ();
        }

        // After the patches, as the RPCs that need a patch that failed are broken
        static void CheckGame ()
        {
            ServiceProblems.CheckGame ("KSA", GameCompatibility.Running.ToString (), GameCompatibility.BuiltFor.ToString (),
                GameCompatibility.PatchBreakages);
        }

        // The folder of the game's log files
        static string LogDirectory {
            get { return Path.Combine (global::KSA.Constants.DocumentsFolderPath, "logs"); }
        }

        void AutoStartServers ()
        {
            // A settings file that cannot be read gives no servers
            if (config.Configuration.AutoStartServers && core.Servers.Count > 0) {
                Logger.WriteLine ("Auto-starting server");
                StartAllServers ();
            }
        }

        /// <summary>
        /// Add the servers, as at startup, once the player's answer to a settings file that
        /// cannot be read loads the settings.
        /// </summary>
        internal void OnSettingsLoaded ()
        {
            core.LoadServers ();
            AutoStartServers ();
        }

        /// <summary>
        /// The kRPC window, created on the first UI frame.
        /// </summary>
        MainWindow MainWindow { get; set; }

        /// <summary>
        /// Errors from the last start of each server or save of its settings, by server id.
        /// </summary>
        internal Dictionary<Guid, List<string>> Errors { get; } = new Dictionary<Guid, List<string>> ();

        /// <summary>
        /// The errors of a server, added to <see cref="Errors"/> when it has none.
        /// </summary>
        internal List<string> ServerErrors (Guid id)
        {
            return Errors.GetOrAdd (id, _ => new List<string> ());
        }


        /// <summary>
        /// The server statistics window, created on the first UI frame.
        /// </summary>
        internal InfoWindow InfoWindow { get; private set; }

        /// <summary>
        /// The problems found as kRPC loaded.
        /// </summary>
        internal ProblemsModel Problems { get; private set; }

        /// <summary>
        /// The problems window, created on the first UI frame. Shown then if there are problems
        /// the player has not hidden.
        /// </summary>
        internal ProblemsWindow ProblemsWindow { get; private set; }

        PromptPopup connectingPrompt;

        /// <summary>
        /// Create the windows, which need the game's UI to be up, and save their visibility,
        /// position and size when they change. Draw the overlay of the drawing objects, and
        /// the windows added by clients.
        /// </summary>
        [StarMapBeforeGui]
        public void OnBeforeGui (double dt)
        {
            if (Problems == null)
                return;
            ProblemsWindow ??= new ProblemsWindow (Problems);
            if (core == null)
                return;
            Utils.Drawables.DrawOverlay ();
            Utils.Windows.Draw ();
            var c = config.Configuration;
            if (MainWindow == null) {
                InfoWindow = new InfoWindow (core, c.InfoWindowVisible, c.InfoWindowPosition);
                MainWindow = new MainWindow (this, core, config);
                // Open while the settings file cannot be read, to ask the player what to do
                if (config.SettingsFile.ReadError != null)
                    MainWindow.SetShown (true);
            }
            // Window rectangles are saved once a move or resize has finished
            var moving = ImGui.IsMouseDown (ImGuiMouseButton.Left);
            if (MainWindow.IsShown != c.MainWindowVisible || InfoWindow.IsShown != c.InfoWindowVisible ||
                (!moving && (!MainWindow.Rect.Equals (c.MainWindowPosition) || !InfoWindow.Rect.Equals (c.InfoWindowPosition)))) {
                c.MainWindowVisible = MainWindow.IsShown;
                c.InfoWindowVisible = InfoWindow.IsShown;
                c.MainWindowPosition = MainWindow.Rect;
                c.InfoWindowPosition = InfoWindow.Rect;
                config.Save ();
            }
        }

        /// <summary>
        /// Start a server, reporting a failure in the kRPC window.
        /// </summary>
        internal void StartServer (Server.Server server)
        {
            var exn = core.Start (server);
            if (exn != null)
                ShowStartError (server, exn);
        }

        void ShowStartError (Server.Server server, ServerException exn)
        {
            ServerErrors (server.Id).Add (exn.Message);
        }

        /// <summary>
        /// Start every server that is not running.
        /// </summary>
        internal void StartAllServers ()
        {
            Errors.Clear ();
            foreach (var failure in core.StartAll ())
                ShowStartError (failure.Key, failure.Value);
        }

        /// <summary>
        /// Stop every server.
        /// </summary>
        internal void StopAllServers ()
        {
            Errors.Clear ();
            core.StopAll ();
        }

        /// <summary>
        /// Ask the player to confirm disconnecting a client.
        /// </summary>
        internal void ConfirmDisconnect (IClient client)
        {
            var name = client.Name;
            new PromptPopup (
                "Are you sure you want to disconnect " + (name.Length == 0 ? "the client" : "'" + name + "'") + "?",
                new [] {
                    new KeyValuePair<string, Action> ("Yes", client.Close),
                    new KeyValuePair<string, Action> ("Yes (don't ask again)", () => {
                        config.Configuration.ConfirmRemoveClient = false;
                        config.Save ();
                        client.Close ();
                    }),
                    new KeyValuePair<string, Action> ("No", () => { })
                });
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
                core.EndFrame ();
                connectionPrompt.Update ();
            }
            // Every frame, so that a disconnected client's objects go while the game is
            // paused or no server runs
            ClientOwnedState.Sweep ();
            Utils.AfterFrame.RunAll ();
        }

        /// <summary>
        /// Stop the server, and close the connection prompt.
        /// </summary>
        [StarMapUnload]
        public void OnUnload ()
        {
            harmony.UnpatchAll (harmony.Id);
            if (core != null) {
                core.StopAll ();
                // The stop disconnects a client waiting for the player's answer
                connectionPrompt.Update ();
            }
        }

        /// <summary>
        /// Apply a game patch that no RPC needs. A patch that does not fit the running game is
        /// logged, with what the player loses.
        /// </summary>
        static void TryPatch (string patch, string loss, Action apply)
        {
            try {
                apply ();
            } catch (Exception e) {
                Logger.WriteLine ("Failed to patch " + patch + ", so " + loss + ": " + e.Message, Logger.Severity.Error);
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

        static void AfterSaveLoaded ()
        {
            GameState.Changed ();
        }

        static void BeforePreRender ()
        {
            Utils.Drawables.DrawGizmos ();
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
            if (config.Configuration.PauseServerWithGame && Universe.IsPaused ())
                return;
            // Flight covers a loaded system with no vehicle under control, e.g. after the
            // controlled vehicle is destroyed
            CallContext.GameScene = Universe.CurrentSystem != null ? GameScene.Flight : GameScene.None;
            try {
                Utils.ObjectSweep.Update ();
                core.Update ();
            } catch (Exception e) {
                // An exception escaping the patch would take the game's frame down with it
                Logger.WriteLine ("Server update failed: " + e, Logger.Severity.Error);
            }
        }

        void OpenConnectionPrompt (IClient client)
        {
            var name = client.Name;
            connectingPrompt = new PromptPopup (
                (name.Length == 0 ? "A client" : "'" + name + "'") + " is attempting to connect from " + client.Address,
                new [] {
                    new KeyValuePair<string, Action> ("Allow", connectionPrompt.Allow),
                    new KeyValuePair<string, Action> ("Allow (don't ask again)", connectionPrompt.AllowAlways),
                    new KeyValuePair<string, Action> ("Deny", connectionPrompt.Deny)
                });
        }

        void CloseConnectionPrompt ()
        {
            connectingPrompt.Active = false;
            connectingPrompt = null;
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
