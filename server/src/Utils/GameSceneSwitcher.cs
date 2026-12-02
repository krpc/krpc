using System;
using KRPC.Service;
using PublicGameScene = KRPC.Service.KRPC.GameScene;

namespace KRPC.Utils
{
    /// <summary>
    /// Switches the game to a given scene, and tracks which space center facility UI is
    /// open. Setting KRPC.GameScene calls <see cref="LoadScene" />.
    /// </summary>
    public static class GameSceneSwitcher
    {
        static Action pendingLoad;

        internal static void LoadScene (PublicGameScene scene)
        {
            var current = CallContext.GameScene;
            switch (scene) {
            case PublicGameScene.SpaceCenter:
                if ((current & GameScene.SpaceCenter) != 0)
                    CloseOpenFacility (current);
                else
                    Defer (() => HighLogic.LoadScene (GameScenes.SPACECENTER));
                break;
            case PublicGameScene.Flight:
                if ((current & GameScene.Flight) != 0)
                    break;
                ResumeFlight ();
                break;
            case PublicGameScene.TrackingStation:
                if ((current & GameScene.TrackingStation) != 0)
                    break;
                Defer (() => HighLogic.LoadScene (GameScenes.TRACKSTATION));
                break;
            case PublicGameScene.EditorVAB:
                StartEditor (current, GameScene.EditorVAB, EditorFacility.VAB);
                break;
            case PublicGameScene.EditorSPH:
                StartEditor (current, GameScene.EditorSPH, EditorFacility.SPH);
                break;
            case PublicGameScene.AstronautComplex:
                OpenFacility (current, GameScene.AstronautComplex,
                    GameEvents.onGUIAstronautComplexSpawn,
                    CanGoTo (p => p.CanGoToAstronautC));
                break;
            case PublicGameScene.MissionControl:
                OpenFacility (current, GameScene.MissionControl,
                    GameEvents.onGUIMissionControlSpawn,
                    CanGoTo (p => p.CanGoToMissionControl) &&
                    Contracts.ContractSystem.Instance != null);
                break;
            case PublicGameScene.ResearchAndDevelopment:
                OpenFacility (current, GameScene.ResearchAndDevelopment,
                    GameEvents.onGUIRnDComplexSpawn,
                    CanGoTo (p => p.CanGoToRnD) &&
                    ResearchAndDevelopment.Instance != null);
                break;
            case PublicGameScene.Administration:
                OpenFacility (current, GameScene.Administration,
                    GameEvents.onGUIAdministrationFacilitySpawn,
                    CanGoTo (p => p.CanGoToAdmin) &&
                    Strategies.StrategySystem.Instance != null);
                break;
            case PublicGameScene.MissionBuilder:
                throw new InvalidOperationException ("The mission builder cannot be entered by setting the game scene");
            default:
                throw new ArgumentException ("Unknown game scene");
            }
        }

        /// <summary>
        /// Queue a scene load for the next Update, where the game's own buttons load scenes.
        /// </summary>
        /// <remarks>
        /// A load requested from an RPC, in FixedUpdate, is followed by
        /// FlightGlobals.FixedUpdate in the same physics step, which sets FlightGlobals.ready
        /// again. Out of flight, the flag then stays set in the next scene with no active
        /// vessel. In flight, the next flight scene targets the destroyed vessel and stalls
        /// on the loading screen.
        /// </remarks>
        public static void QueueLoad (Action load)
        {
            // The last load queued before the next Update is the one that runs
            if (pendingLoad == null)
                DeferredActions.Enqueue (RunPendingLoad);
            pendingLoad = load;
        }

        static void RunPendingLoad ()
        {
            var load = pendingLoad;
            pendingLoad = null;
            load ();
        }

        /// <summary>
        /// Queue a scene load, saving the game first when leaving flight.
        /// </summary>
        static void Defer (Action load)
        {
            if ((CallContext.GameScene & GameScene.Flight) != 0)
                load = LeaveFlight (load);
            QueueLoad (load);
        }

        /// <summary>
        /// Save the game before leaving flight, as the game's own leave buttons do. When
        /// the game cannot be saved, e.g. under acceleration, we leave without saving, as
        /// the game's "Leave Anyway" option does.
        /// </summary>
        static Action LeaveFlight (Action load)
        {
            return () => {
                var status = FlightGlobals.ActiveVessel == null ?
                    ClearToSaveStatus.CLEAR : FlightGlobals.ClearToSave (false);
                if (status == ClearToSaveStatus.CLEAR)
                    SavePersistent ();
                else
                    Logger.WriteLine ("Leaving flight without saving, as the game cannot be saved (" + status + ")", Logger.Severity.Warning);
                load ();
            };
        }

        /// <summary>
        /// Open the given editor. A switch between the editors keeps the vessel under
        /// construction, as the game's own switch button does.
        /// </summary>
        static void StartEditor (GameScene current, GameScene editor, EditorFacility facility)
        {
            if ((current & editor) != 0)
                return;
            if ((current & GameScene.Editor) == 0) {
                Defer (() => EditorDriver.StartEditor (facility));
                return;
            }
            // Loading the editor scene while it is already the loaded scene leaves the
            // flight camera unable to target a vessel for the rest of the session. The
            // game's own switch button restarts the editor in place, and with two editors
            // it always lands on the one wanted
            var driver = EditorDriver.fetch;
            var logic = EditorLogic.fetch;
            if (driver == null || logic == null || driver.restartingEditor)
                throw new InvalidOperationException (
                    "The editor is still starting up and cannot be switched yet");
            Defer (logic.SwitchEditor);
        }

        static void ResumeFlight ()
        {
            var game = HighLogic.CurrentGame;
            var flightState = game == null ? null : game.flightState;
            var vesselIdx = flightState == null ? -1 : flightState.activeVesselIdx;
            if (flightState == null || vesselIdx < 0 || vesselIdx >= flightState.protoVessels.Count)
                throw new InvalidOperationException ("No active vessel to resume");
            // Save and reload the game state before entering flight, as the game does
            // when resuming a flight from the space center
            Defer (() => {
                SavePersistent ();
                FlightDriver.StartAndFocusVessel ("persistent", vesselIdx);
            });
        }

        static void SavePersistent ()
        {
            GamePersistence.SaveGame ("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
        }

        static void OpenFacility (GameScene current, GameScene facility, EventVoid spawnEvent, bool available)
        {
            if ((current & facility) != 0)
                return;
            if ((current & GameScene.SpaceCenter) == 0)
                throw new InvalidOperationException (
                    "Facilities can only be opened from the space center scene");
            // The availability check of the game's building click handlers, such as
            // MissionControlBuilding.OnClicked. The spawn event of a facility whose system
            // is disabled in the game mode, as in a sandbox game, throws
            if (!available)
                throw new InvalidOperationException (
                    "This facility is not available in the current game");
            CloseOpenFacility (current);
            spawnEvent.Fire ();
        }

        /// <summary>
        /// Whether the predicate holds for the current game's space center parameters, or
        /// false with no current game.
        /// </summary>
        static bool CanGoTo (Func<GameParameters.SpaceCenterParams, bool> predicate)
        {
            var game = HighLogic.CurrentGame;
            if (game == null || game.Parameters == null)
                return false;
            return predicate (game.Parameters.SpaceCenter);
        }

        static void CloseOpenFacility (GameScene current)
        {
            if ((current & GameScene.AstronautComplex) != 0)
                GameEvents.onGUIAstronautComplexDespawn.Fire ();
            else if ((current & GameScene.MissionControl) != 0)
                GameEvents.onGUIMissionControlDespawn.Fire ();
            else if ((current & GameScene.ResearchAndDevelopment) != 0)
                GameEvents.onGUIRnDComplexDespawn.Fire ();
            else if ((current & GameScene.Administration) != 0)
                GameEvents.onGUIAdministrationFacilityDespawn.Fire ();
        }

        /// <summary>
        /// Add an opened facility UI to the game scene, alongside the space center.
        /// </summary>
        internal static void SetFacility (GameScene facility)
        {
            if ((CallContext.GameScene & GameScene.SpaceCenter) != 0)
                CallContext.GameScene = GameScene.SpaceCenter | facility;
        }

        /// <summary>
        /// Remove a closed facility UI from the game scene.
        /// </summary>
        internal static void ClearFacility (GameScene facility)
        {
            if ((CallContext.GameScene & facility) != 0)
                CallContext.GameScene = GameScene.SpaceCenter;
        }
    }
}
