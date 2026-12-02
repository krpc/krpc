using System;
using System.Linq;
using KRPC.Server;
using KRPC.UI;
using KRPC.Utils;
using KSP.UI.Screens;
using UnityEngine;

namespace KRPC
{
    /// <summary>
    /// Runs the server in the scenes a game is loaded in, and shows its windows.
    /// </summary>
    // Ordered ahead of the game's own scripts, so that the server executes a tick's calls
    // before the game collects control inputs for it. Under Unity's default order a value
    // written by a call in one tick takes effect in the next
    [DefaultExecutionOrder (-100)]
    [KSPAddon (KSPAddon.Startup.AllGameScenes, false)]
    public sealed class Addon : MonoBehaviour
    {
        // The game creates the addon again on every scene change, so the state kept across
        // scenes is static
        static Core core;
        static Texture textureOnline;
        static Texture textureOffline;

        ApplicationLauncherButton applauncherButton;
        MainWindow mainWindow;
        InfoWindow infoWindow;
        ProblemsWindow problemsWindow;
        ClientConnectingDialog clientConnectingDialog;
        ClientDisconnectDialog clientDisconnectDialog;

        static void Init ()
        {
            if (core == null) {
                core = Core.Instance;
                core.Version = typeof (Addon).Assembly.InformationalVersion ();
                foreach (var server in ConfigurationFile.Instance.Configuration.CreateServers ())
                    core.Add (server);
            }

            Service.CallContext.IsPaused = () => IsPaused;
            Service.CallContext.Pause = () => PauseMenu.Display ();
            Service.CallContext.Unpause = () => PauseMenu.Close ();
            Service.CallContext.LoadScene = GameSceneSwitcher.LoadScene;
        }

        /// <summary>
        /// Set up the server in the first game scene, and create the UI for each scene.
        /// </summary>
        public void Awake ()
        {
            if (!ServicesChecker.OK)
                return;

            Init ();
            SetGameScene ();

            // Sweep the objects of the scene left behind, once this one is built
            sceneLoadRequested = false;
            GameStateChanged ();

            InitUI ();

            // Auto-start the servers, if required, after the UI exists to show their errors
            if (ConfigurationFile.Instance.Configuration.AutoStartServers && core.Servers.Any (server => !server.Running)) {
                Utils.Logger.WriteLine ("Auto-starting server");
                foreach (var failure in core.StartAll ())
                    ShowStartError (failure.Key, failure.Value);
            }
        }

        /// <summary>
        /// Start a server, showing a failure under the server in the main window.
        /// </summary>
        void StartServer (Server.Server server)
        {
            var exn = core.Start (server);
            if (exn != null)
                ShowStartError (server, exn);
        }

        void ShowStartError (Server.Server server, ServerException exn)
        {
            mainWindow.Errors [server.Id] = new [] { exn.Message };
        }

        void InitUI ()
        {
            var settings = ConfigurationFile.Instance.Configuration;

            // Layout extensions
            GUILayoutExtensions.Init (gameObject);

            // Disconnect client dialog
            clientDisconnectDialog = gameObject.AddComponent<ClientDisconnectDialog> ();

            // Info window
            infoWindow = gameObject.AddComponent<InfoWindow> ();
            infoWindow.Closable = true;
            infoWindow.Visible = settings.InfoWindowVisible;
            infoWindow.Position = settings.InfoWindowPosition.ToRect ();

            // Service problems window, opened from the main window
            problemsWindow = gameObject.AddComponent<ProblemsWindow> ();
            problemsWindow.Closable = true;
            problemsWindow.Visible = false;

            // Main window
            mainWindow = gameObject.AddComponent<MainWindow> ();
            mainWindow.Visible = settings.MainWindowVisible;
            mainWindow.Position = settings.MainWindowPosition.ToRect ();
            mainWindow.ClientDisconnectDialog = clientDisconnectDialog;
            mainWindow.InfoWindow = infoWindow;
            mainWindow.ProblemsWindow = problemsWindow;

            // New connection dialog
            clientConnectingDialog = gameObject.AddComponent<ClientConnectingDialog> ();

            InitEvents ();

            // Add button to the applauncher
            mainWindow.Closable = true;
            if (textureOnline == null) {
                textureOnline = GameDatabase.Instance.GetTexture ("kRPC/icons/applauncher-online", false);
                textureOffline = GameDatabase.Instance.GetTexture ("kRPC/icons/applauncher-offline", false);
            }
            GameEvents.onGUIApplicationLauncherReady.Add (OnGUIApplicationLauncherReady);
            GameEvents.onGUIApplicationLauncherDestroyed.Add (OnGUIApplicationLauncherDestroyed);
            core.OnServerStarted += OnServerStartedOrStopped;
            core.OnServerStopped += OnServerStartedOrStopped;
        }

        /// <summary>
        /// Save a window's visibility and position to the configuration as they change.
        /// </summary>
        static void PersistWindow (Window window, Action<bool> setVisible, Action<Tuple<float,float,float,float>> setPosition)
        {
            var config = ConfigurationFile.Instance;
            window.OnHide += (s, e) => {
                config.Load ();
                setVisible (false);
                config.Save ();
            };
            window.OnShow += (s, e) => {
                config.Load ();
                setVisible (true);
                config.Save ();
            };
            window.OnStartMoving += (s, e) => config.Load ();
            window.OnMoved += (s, e) => setPosition (e.Position.ToTuple ());
            window.OnFinishMoving += (s, e) => config.Save ();
        }

        void InitEvents ()
        {
            // Main window events
            mainWindow.OnStartServerPressed += (s, e) => StartServer (e.Server);
            mainWindow.OnStopServerPressed += (s, e) => {
                e.Server.Stop ();
                clientConnectingDialog.Close ();
            };
            var settings = ConfigurationFile.Instance.Configuration;
            PersistWindow (mainWindow,
                visible => settings.MainWindowVisible = visible,
                position => settings.MainWindowPosition = position);
            PersistWindow (infoWindow,
                visible => settings.InfoWindowVisible = visible,
                position => settings.InfoWindowPosition = position);

            // Server events
            core.OnClientRequestingConnection += clientConnectingDialog.OnClientRequestingConnection;

            // KSP events
            IsPaused = false;
            GameEvents.onGameStatePostLoad.Add(OnGameStatePostLoad);
            GameEvents.onGameSceneLoadRequested.Add(OnGameSceneLoadRequested);
            GameEvents.onPartDie.Add(OnPartDie);
            GameEvents.onEditorShipModified.Add(OnEditorShipModified);
            GameEvents.onVesselDestroy.Add(OnVesselDestroy);
            GameEvents.onGamePause.Add(OnGamePause);
            GameEvents.onGameUnpause.Add(OnGameUnpause);
            GameEvents.onEditorRestart.Add(OnEditorRestart);
            GameEvents.onGUIAstronautComplexSpawn.Add(OnAstronautComplexSpawn);
            GameEvents.onGUIAstronautComplexDespawn.Add(OnAstronautComplexDespawn);
            GameEvents.onGUIMissionControlSpawn.Add(OnMissionControlSpawn);
            GameEvents.onGUIMissionControlDespawn.Add(OnMissionControlDespawn);
            GameEvents.onGUIRnDComplexSpawn.Add(OnRnDComplexSpawn);
            GameEvents.onGUIRnDComplexDespawn.Add(OnRnDComplexDespawn);
            GameEvents.onGUIAdministrationFacilitySpawn.Add(OnAdministrationFacilitySpawn);
            GameEvents.onGUIAdministrationFacilityDespawn.Add(OnAdministrationFacilityDespawn);
        }

        void OnServerStartedOrStopped (object s, EventArgs e)
        {
            if (applauncherButton != null)
                applauncherButton.SetTexture (ButtonTexture);
        }

        static Texture ButtonTexture {
            get { return core.AnyRunning ? textureOnline : textureOffline; }
        }

        void OnGameStatePostLoad(ConfigNode node)
        {
            // Fired when a game is loaded, quickloaded or reverted, which replaces every
            // game object the service objects stand for
            GameStateChanged();
        }

        /// <summary>
        /// Record that the game has replaced its state, and restart the settle count.
        /// </summary>
        static void GameStateChanged ()
        {
            Service.GameState.Changed ();
            lastCount = -1;
        }

        void OnGameSceneLoadRequested(GameScenes scene)
        {
            // The scene being left can run physics ticks before it unloads, so the state
            // settles only once the next scene starts
            sceneLoadRequested = true;
            GameStateChanged();
        }

        // Whether a scene load has been requested and the next scene has not started yet
        static bool sceneLoadRequested;

        void OnPartDie(Part part)
        {
            // Sweep the objects for the part and its modules
            Service.GameState.RequestSweep();
        }

        void OnEditorShipModified(ShipConstruct ship)
        {
            // The editor has no part-died event. This event fires on every change to the
            // vessel, including a deleted part and a newly loaded craft
            Service.GameState.RequestSweep();
        }

        void OnVesselDestroy(Vessel vessel)
        {
            Service.GameState.RequestSweep();
        }

        void OnGamePause()
        {
            IsPaused = true;
        }

        void OnGameUnpause()
        {
            IsPaused = false;
        }

        void OnEditorRestart()
        {
            // A switch between editors restarts the editor in place, with no scene load and
            // so no Awake. The new editor is already the loaded scene when this event fires
            SetGameScene ();
        }

        static void SetGameScene ()
        {
            var gameScene = LoadedGameScene ();
            Service.CallContext.GameScene = gameScene;
            Utils.Logger.WriteLine ("Game scene switched to " + Service.GameSceneUtils.Name (gameScene));
        }

        static Service.GameScene LoadedGameScene ()
        {
            switch (HighLogic.LoadedScene) {
            case GameScenes.SPACECENTER:
                return Service.GameScene.SpaceCenter;
            case GameScenes.FLIGHT:
                return Service.GameScene.Flight;
            case GameScenes.TRACKSTATION:
                return Service.GameScene.TrackingStation;
            case GameScenes.EDITOR:
                return EditorDriver.editorFacility == EditorFacility.VAB ?
                    Service.GameScene.EditorVAB : Service.GameScene.EditorSPH;
            case GameScenes.MISSIONBUILDER:
                return Service.GameScene.MissionBuilder;
            default:
                return Service.GameScene.None;
            }
        }

        void OnAstronautComplexSpawn()
        {
            GameSceneSwitcher.SetFacility(Service.GameScene.AstronautComplex);
        }

        void OnAstronautComplexDespawn()
        {
            GameSceneSwitcher.ClearFacility(Service.GameScene.AstronautComplex);
        }

        void OnMissionControlSpawn()
        {
            GameSceneSwitcher.SetFacility(Service.GameScene.MissionControl);
        }

        void OnMissionControlDespawn()
        {
            GameSceneSwitcher.ClearFacility(Service.GameScene.MissionControl);
        }

        void OnRnDComplexSpawn()
        {
            GameSceneSwitcher.SetFacility(Service.GameScene.ResearchAndDevelopment);
        }

        void OnRnDComplexDespawn()
        {
            GameSceneSwitcher.ClearFacility(Service.GameScene.ResearchAndDevelopment);
        }

        void OnAdministrationFacilitySpawn()
        {
            GameSceneSwitcher.SetFacility(Service.GameScene.Administration);
        }

        void OnAdministrationFacilityDespawn()
        {
            GameSceneSwitcher.ClearFacility(Service.GameScene.Administration);
        }

        void OnGUIApplicationLauncherReady ()
        {
            if (applauncherButton != null)
                return;
            applauncherButton = ApplicationLauncher.Instance.AddModApplication (
                ToggleMainWindow, ToggleMainWindow,
                null, null, null, null,
                ApplicationLauncher.AppScenes.ALWAYS,
                ButtonTexture);
        }

        void ToggleMainWindow ()
        {
            mainWindow.Visible = !mainWindow.Visible;
        }

        void OnGUIApplicationLauncherDestroyed ()
        {
            ApplicationLauncher.Instance.RemoveModApplication (applauncherButton);
            applauncherButton = null;
        }

        /// <summary>
        /// Remove the event handlers and destroy the UI.
        /// </summary>
        public void OnDestroy ()
        {
            GameEvents.onGameStatePostLoad.Remove(OnGameStatePostLoad);
            GameEvents.onGameSceneLoadRequested.Remove(OnGameSceneLoadRequested);
            GameEvents.onPartDie.Remove(OnPartDie);
            GameEvents.onEditorShipModified.Remove(OnEditorShipModified);
            GameEvents.onVesselDestroy.Remove(OnVesselDestroy);
            GameEvents.onGamePause.Remove(OnGamePause);
            GameEvents.onGameUnpause.Remove(OnGameUnpause);
            GameEvents.onEditorRestart.Remove(OnEditorRestart);
            GameEvents.onGUIAstronautComplexSpawn.Remove(OnAstronautComplexSpawn);
            GameEvents.onGUIAstronautComplexDespawn.Remove(OnAstronautComplexDespawn);
            GameEvents.onGUIMissionControlSpawn.Remove(OnMissionControlSpawn);
            GameEvents.onGUIMissionControlDespawn.Remove(OnMissionControlDespawn);
            GameEvents.onGUIRnDComplexSpawn.Remove(OnRnDComplexSpawn);
            GameEvents.onGUIRnDComplexDespawn.Remove(OnRnDComplexDespawn);
            GameEvents.onGUIAdministrationFacilitySpawn.Remove(OnAdministrationFacilitySpawn);
            GameEvents.onGUIAdministrationFacilityDespawn.Remove(OnAdministrationFacilityDespawn);

            if (!ServicesChecker.OK)
                return;

            core.OnServerStarted -= OnServerStartedOrStopped;
            core.OnServerStopped -= OnServerStartedOrStopped;
            core.OnClientRequestingConnection -= clientConnectingDialog.OnClientRequestingConnection;

            // Destroy the UI
            if (applauncherButton != null)
                OnGUIApplicationLauncherDestroyed ();
            GameEvents.onGUIApplicationLauncherReady.Remove (OnGUIApplicationLauncherReady);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove (OnGUIApplicationLauncherDestroyed);
            Destroy (mainWindow);
            Destroy (clientConnectingDialog);
            GUILayoutExtensions.Destroy ();
        }

        /// <summary>
        /// Stop the servers.
        /// </summary>
        public void OnApplicationQuit ()
        {
            if (!ServicesChecker.OK)
                return;
            core.StopAll ();
        }

        /// <summary>
        /// Hide an open combo box on a click outside it.
        /// </summary>
        public void OnGUI ()
        {
            GUILayoutExtensions.OnGUI ();
        }

        // The count the game had on the previous update of the pending sweep: the number of
        // vessels, or in an editor the number of parts in the vessel it has open. -1 means
        // nothing counted yet
        static int lastCount = -1;

        // The time, and the number of updates, the count has held its value for
        static readonly System.Diagnostics.Stopwatch countHeld = new System.Diagnostics.Stopwatch ();
        static int countHeldUpdates;

        // How long a count of zero holds before it settles, in time and in updates. A load
        // has not been seen to list zero vessels before its first one, so this is a margin.
        // The update count keeps a single long frame from settling it
        const long ZeroCountSettleMilliseconds = 1000;
        const int ZeroCountSettleUpdates = 10;

        /// <summary>
        /// Sweep the object store, once the game has finished building the state it loaded.
        /// </summary>
        /// <remarks>
        /// The game adds a scene's vessels over several frames, with no event at the end. An
        /// editor rebuilds its vessel a part at a time in the same way. So the sweep waits
        /// for the vessel count, or in an editor the part count, to hold. A count of zero
        /// holds for longer, as a save can have no vessels. The count restarts whenever no
        /// sweep is due, as an old count can match a new one by chance.
        /// </remarks>
        static void SweepObjectStore ()
        {
            if (HighLogic.CurrentGame == null || sceneLoadRequested) {
                lastCount = -1;
                return;
            }
            var count = HighLogic.LoadedSceneIsEditor ? EditorPartCount : VesselCount;
            if (count < 0) {
                lastCount = -1;
                return;
            }
            if (count != lastCount) {
                countHeld.Restart ();
                countHeldUpdates = 0;
            }
            countHeldUpdates++;
            var settled = count == lastCount &&
                (count > 0 ||
                 (countHeld.ElapsedMilliseconds >= ZeroCountSettleMilliseconds &&
                  countHeldUpdates >= ZeroCountSettleUpdates));
            lastCount = count;
            if (settled) {
                Service.GameState.Sweep ();
                // After the store's sweep, so that objects are classified in a settled state.
                // A dropped object requests one further sweep, which finds nothing
                ClientOwnedState.RemoveDestroyed ();
            }
        }

        // The number of vessels the game lists, or -1 if it is not listing them yet.
        static int VesselCount {
            get { return FlightGlobals.Vessels == null ? -1 : FlightGlobals.Vessels.Count; }
        }

        // The number of parts in the vessel the editor has open, which is zero if it has none.
        static int EditorPartCount {
            get {
                var editor = EditorLogic.fetch;
                var ship = editor == null ? null : editor.ship;
                return ReferenceEquals (ship, null) || ship.parts == null ? 0 : ship.parts.Count;
            }
        }

        /// <summary>
        /// Run a pending sweep and update the server.
        /// </summary>
        public void FixedUpdate ()
        {
            if (!ServicesChecker.OK)
                return;
            if (Service.GameState.SweepPending)
                SweepObjectStore ();
            else
                lastCount = -1;
            if (core.AnyRunning)
                core.Update ();
        }

        /// <summary>
        /// Whether the game is paused
        /// </summary>
        internal static bool IsPaused { get; private set; }

        /// <summary>
        /// End the server's frame, run a queued scene load, and update the server while the
        /// game is paused.
        /// </summary>
        public void Update()
        {
            // Update runs after the frame's fixed updates, so the time between Updates
            // includes the server's work. It is the previous frame's length, which the
            // budget's averages absorb
            if (core != null)
                core.EndFrame (Time.unscaledDeltaTime);
            GameSceneSwitcher.Update ();
            if (IsPaused && !ConfigurationFile.Instance.Configuration.PauseServerWithGame)
                FixedUpdate();
        }
    }
}
