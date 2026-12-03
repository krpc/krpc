using System;
using System.Collections.Generic;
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
        static Core core {
            get { return ServicesChecker.Core; }
        }
        static Texture textureOnline;
        static Texture textureOffline;

        ApplicationLauncherButton applauncherButton;
        MainWindow mainWindow;
        SettingsWindow settingsWindow;
        InfoWindow infoWindow;
        ProblemsWindow problemsWindow;
        PromptDialogs promptDialogs;

        static void Init ()
        {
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
            if (core == null)
                return;

            Init ();
            SetGameScene ();

            // Sweep the objects of the scene left behind, once this one is built
            sceneLoadRequested = false;
            GameStateChanged ();

            InitUI ();

            core.SetInGame (true);
        }

        void InitUI ()
        {
            var settings = core.Configuration;

            gameObject.AddComponent<SkinCapture> ();

            // The prompts, which show again in each scene until answered
            promptDialogs = gameObject.AddComponent<PromptDialogs> ();
            core.Prompts.View = promptDialogs;

            // Settings window
            settingsWindow = gameObject.AddComponent<SettingsWindow> ();
            settingsWindow.Model = core.ServerWindow;
            settingsWindow.Closable = true;
            settingsWindow.Visible = settings.SettingsWindowVisible;
            settingsWindow.Restore (settings.SettingsWindowPosition);

            // Info window
            infoWindow = gameObject.AddComponent<InfoWindow> ();
            infoWindow.Model = core.Info;
            infoWindow.Closable = true;
            infoWindow.Visible = settings.InfoWindowVisible;
            infoWindow.Restore (settings.InfoWindowPosition);

            // Service problems window, opened from the main window
            problemsWindow = gameObject.AddComponent<ProblemsWindow> ();
            problemsWindow.Closable = true;
            problemsWindow.Visible = false;

            // Main window
            mainWindow = gameObject.AddComponent<MainWindow> ();
            // Open while the settings file cannot be read, to ask the player what to do
            mainWindow.Visible = settings.MainWindowVisible || core.Settings.ReadError != null;
            mainWindow.Restore (settings.MainWindowPosition);
            mainWindow.Model = core.ServerWindow;
            mainWindow.SettingsWindow = settingsWindow;
            mainWindow.InfoWindow = infoWindow;
            mainWindow.ProblemsWindow = problemsWindow;

            // The settings and info windows open beside the windows open then
            settingsWindow.Beside = new IWindow [] { mainWindow, infoWindow };
            infoWindow.Beside = new IWindow [] { mainWindow, settingsWindow };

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
        static void PersistWindow (IWindow window, Action<bool> setVisible, Action<Tuple<float,float,float,float>> setPosition)
        {
            var config = core.Settings;
            window.OnHide += (s, e) => {
                setVisible (false);
                config.Save ();
            };
            window.OnShow += (s, e) => {
                setVisible (true);
                config.Save ();
            };
            window.OnMoved += (s, e) => setPosition (e.Position.ToTuple ());
            window.OnFinishMoving += (s, e) => config.Save ();
        }

        void InitEvents ()
        {
            // Main window events
            var settings = core.Configuration;
            PersistWindow (mainWindow,
                visible => settings.MainWindowVisible = visible,
                position => settings.MainWindowPosition = position);
            PersistWindow (settingsWindow,
                visible => settings.SettingsWindowVisible = visible,
                position => settings.SettingsWindowPosition = position);
            PersistWindow (infoWindow,
                visible => settings.InfoWindowVisible = visible,
                position => settings.InfoWindowPosition = position);

            // KSP events
            IsPaused = false;
            Subscribe (GameEvents.onGameStatePostLoad, OnGameStatePostLoad);
            Subscribe (GameEvents.onGameSceneLoadRequested, OnGameSceneLoadRequested);
            Subscribe (GameEvents.onPartDie, OnPartDie);
            Subscribe (GameEvents.onEditorShipModified, OnEditorShipModified);
            Subscribe (GameEvents.onVesselDestroy, OnVesselDestroy);
            Subscribe (GameEvents.onGamePause, OnGamePause);
            Subscribe (GameEvents.onGameUnpause, OnGameUnpause);
            Subscribe (GameEvents.onEditorRestart, OnEditorRestart);
            Subscribe (GameEvents.onGUIAstronautComplexSpawn, () => GameSceneSwitcher.SetFacility (Service.GameScene.AstronautComplex));
            Subscribe (GameEvents.onGUIAstronautComplexDespawn, () => GameSceneSwitcher.ClearFacility (Service.GameScene.AstronautComplex));
            Subscribe (GameEvents.onGUIMissionControlSpawn, () => GameSceneSwitcher.SetFacility (Service.GameScene.MissionControl));
            Subscribe (GameEvents.onGUIMissionControlDespawn, () => GameSceneSwitcher.ClearFacility (Service.GameScene.MissionControl));
            Subscribe (GameEvents.onGUIRnDComplexSpawn, () => GameSceneSwitcher.SetFacility (Service.GameScene.ResearchAndDevelopment));
            Subscribe (GameEvents.onGUIRnDComplexDespawn, () => GameSceneSwitcher.ClearFacility (Service.GameScene.ResearchAndDevelopment));
            Subscribe (GameEvents.onGUIAdministrationFacilitySpawn, () => GameSceneSwitcher.SetFacility (Service.GameScene.Administration));
            Subscribe (GameEvents.onGUIAdministrationFacilityDespawn, () => GameSceneSwitcher.ClearFacility (Service.GameScene.Administration));
        }

        // Removers of the game event handlers added by Subscribe
        readonly List<Action> unsubscribers = new List<Action> ();

        void Subscribe (EventVoid gameEvent, EventVoid.OnEvent handler)
        {
            gameEvent.Add (handler);
            unsubscribers.Add (() => gameEvent.Remove (handler));
        }

        void Subscribe<T> (EventData<T> gameEvent, EventData<T>.OnEvent handler)
        {
            gameEvent.Add (handler);
            unsubscribers.Add (() => gameEvent.Remove (handler));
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
            core.GameLoaded ();
        }

        /// <summary>
        /// Record that the game has replaced its state, and restart the settle count.
        /// </summary>
        static void GameStateChanged ()
        {
            Service.GameState.Changed ();
            settle.Reset ();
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
            foreach (var unsubscribe in unsubscribers)
                unsubscribe ();
            unsubscribers.Clear ();

            if (core == null)
                return;

            core.OnServerStarted -= OnServerStartedOrStopped;
            core.OnServerStopped -= OnServerStartedOrStopped;
            if (ReferenceEquals (core.Prompts.View, promptDialogs))
                core.Prompts.View = null;

            // Destroy the UI
            if (applauncherButton != null)
                OnGUIApplicationLauncherDestroyed ();
            GameEvents.onGUIApplicationLauncherReady.Remove (OnGUIApplicationLauncherReady);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove (OnGUIApplicationLauncherDestroyed);
            Destroy (mainWindow);
            Destroy (promptDialogs);
        }

        /// <summary>
        /// Stop the servers.
        /// </summary>
        public void OnApplicationQuit ()
        {
            if (core == null)
                return;
            core.Dispose ();
        }

        // Tells when the vessel count, or in an editor the part count, has settled
        static readonly SettleDetector settle = new SettleDetector ();

        /// <summary>
        /// Sweep the object store, once the game has finished building the state it loaded.
        /// </summary>
        /// <remarks>
        /// The sweep waits for the vessel count, or in an editor the part count, to settle.
        /// The count restarts whenever no sweep is due.
        /// </remarks>
        static void SweepObjectStore ()
        {
            if (HighLogic.CurrentGame == null || sceneLoadRequested) {
                settle.Reset ();
                return;
            }
            if (settle.Update (HighLogic.LoadedSceneIsEditor ? EditorPartCount : VesselCount))
                Service.GameState.Sweep ();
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
            if (core == null)
                return;
            if (Service.GameState.SweepPending)
                SweepObjectStore ();
            else
                settle.Reset ();
            if (core.AnyRunning)
                core.Update ();
        }

        /// <summary>
        /// Whether the game is paused
        /// </summary>
        internal static bool IsPaused { get; private set; }

        /// <summary>
        /// End the server's frame, which runs a queued scene load, and update the server while
        /// the game is paused.
        /// </summary>
        public void Update()
        {
            // Update runs after the frame's fixed updates, so the time between Updates
            // includes the server's work. It is the previous frame's length, which the
            // budget's averages absorb
            if (core != null)
                core.EndFrame (Time.unscaledDeltaTime);
            if (IsPaused && !core.Configuration.PauseServerWithGame)
                FixedUpdate();
        }
    }
}
