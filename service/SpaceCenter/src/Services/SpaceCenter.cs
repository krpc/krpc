using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using KSP.UI;
using KSP.UI.Screens.Flight;
using PreFlightTests;
using UnityEngine;
using Tuple3 = System.Tuple<double, double, double>;
using Tuple4 = System.Tuple<double, double, double, double>;
using KSPEditorFacility = EditorFacility;

namespace KRPC.SpaceCenter.Services
{
    /// <summary>
    /// Provides functionality to interact with Kerbal Space Program. This includes controlling
    /// the active vessel, managing its resources, planning maneuver nodes and auto-piloting.
    /// </summary>
    [KRPCService (Id = ServiceInfo.Id)]
    public static partial class SpaceCenter
    {
        /// <summary>
        /// The current mode the game is in.
        /// </summary>
        [KRPCProperty]
        public static GameMode GameMode {
            get { return HighLogic.CurrentGame.Mode.ToGameMode(); }
        }

        /// <summary>
        /// The names of the installed expansions, for example <c>"Serenity"</c> (Breaking Ground)
        /// or <c>"MakingHistory"</c> (Making History).
        /// </summary>
        [KRPCProperty]
        public static IList<string> Expansions {
            get {
                // KSP ships exactly two expansions, tracked by these fixed names in
                // ExpansionsLoader's installed set. The public supportedExpansions array is
                // only populated from expansion master-config files and is empty at runtime,
                // so query each known name directly, as KSP's own code does
                var result = new List<string>();
                foreach (var name in new[] { "MakingHistory", "Serenity" }) {
                    if (global::Expansions.ExpansionsLoader.IsExpansionInstalled(name))
                        result.Add(name);
                }
                return result;
            }
        }

        /// <summary>
        /// The current amount of science.
        /// </summary>
        [KRPCProperty]
        public static float Science
        {
            get {
                if (ReferenceEquals(ResearchAndDevelopment.Instance, null))
                    throw new InvalidOperationException("Science not available");
                return ResearchAndDevelopment.Instance.Science;
            }
        }

        /// <summary>
        /// The current amount of funds.
        /// </summary>
        [KRPCProperty]
        public static double Funds {
            get {
                if (ReferenceEquals(Funding.Instance, null))
                    throw new InvalidOperationException("Funding not available");
                return Funding.Instance.Funds;
            }
        }

        /// <summary>
        /// The current amount of reputation.
        /// </summary>
        [KRPCProperty]
        public static float Reputation
        {
            get {
                if (ReferenceEquals(global::Reputation.Instance, null))
                    throw new InvalidOperationException("Reputation not available");
                return global::Reputation.Instance.reputation;
            }
        }

        /// <summary>
        /// The currently active vessel.
        /// </summary>
        [KRPCProperty(Nullable = true)]
        public static Vessel ActiveVessel {
            get {
		if (ReferenceEquals (FlightGlobals.ActiveVessel, null)) {
                    return null;
		}
		return new Vessel (FlightGlobals.ActiveVessel);
	    }
        }

        /// <summary>
        /// Sets <see cref="ActiveVessel"/>.
        /// </summary>
        [KRPCPropertySetter (nameof (ActiveVessel))]
        public static Operation SetActiveVessel (Vessel vessel)
        {
            if (ReferenceEquals (vessel, null))
                throw new ArgumentNullException (nameof (ActiveVessel));
            if (HighLogic.LoadedSceneIsFlight) {
                FlightGlobals.ForceSetActiveVessel(vessel.InternalVessel);
                return Operation.Of (WaitForVesselSwitch ());
            }
            int vesselIndex = HighLogic.CurrentGame.flightState.protoVessels.FindIndex((ProtoVessel pv) => pv.vesselID == vessel.InternalVessel.id);
            if (vesselIndex == -1)
                throw new InvalidOperationException("No vessel found");
            return Operation.Of (LoadFlight (() => {
                // Entering flight resumes from the in-memory game, which loads the
                // scenario modules a second time. KSP's contract loader strips the
                // type key out of each contract node as it reads it, so a second
                // pass drops every contract in the game. Rebuild the scenario nodes
                // from the live modules first, as saving does
                HighLogic.CurrentGame.scenarios = ScenarioRunner.GetUpdatedProtoModules();
                FlightDriver.StartAndFocusVessel(HighLogic.CurrentGame, vesselIndex);
            }));
        }

        /// <summary>
        /// Loads a flight scene from the next Update, and waits for its active vessel.
        /// </summary>
        static IEnumerable<Step> LoadFlight (Action load)
        {
            var previous = FlightGlobals.ActiveVessel;
            GameSceneSwitcher.QueueLoad (load);
            // The vessel active before the load stays in FlightGlobals until the new scene
            // replaces it
            yield return Step.Until (() => !ReferenceEquals (FlightGlobals.ActiveVessel, previous));
            yield return WaitForVesselSwitch ();
        }

        /// <summary>
        /// Wait until the active vessel has been unpacked for 25 updates in a row.
        /// </summary>
        static Step WaitForVesselSwitch ()
        {
            return Step.Until (FlightGlobalsExtensions.ActiveVesselUnpackedFor (25));
        }

        /// <summary>
        /// A list of all the vessels in the game.
        /// </summary>
        [KRPCProperty]
        public static IList<Vessel> Vessels {
            get {
                var vessels = new List<Vessel> ();
                foreach (var vessel in FlightGlobals.Vessels) {
                    if (vessel.vesselType == global::VesselType.EVA ||
                        vessel.vesselType == global::VesselType.Flag ||
                        vessel.vesselType == global::VesselType.SpaceObject ||
                        vessel.vesselType == global::VesselType.Unknown)
                        continue;
                    vessels.Add (new Vessel (vessel));
                }
                return vessels;
            }
        }

        /// <summary>
        /// The asteroids and comets in the game, tracked or not.
        /// </summary>
        [KRPCProperty]
        public static IList<Vessel> SpaceObjects {
            get {
                var vessels = new List<Vessel> ();
                foreach (var vessel in FlightGlobals.Vessels) {
                    if (SpaceObject.Is (vessel))
                        vessels.Add (new Vessel (vessel));
                }
                return vessels;
            }
        }

        /// <summary>
        /// A list of available launch sites.
        /// </summary>
        [KRPCProperty]
        public static IList<LaunchSite> LaunchSites {
            get { return LaunchSite.All; }
        }

        /// <summary>
        /// A dictionary of all celestial bodies (planets, moons, etc.) in the game,
        /// keyed by the name of the body.
        /// </summary>
        [KRPCProperty]
        public static IDictionary<string,CelestialBody> Bodies {
            get {
                var bodies = new Dictionary<string, CelestialBody> ();
                foreach (var body in FlightGlobals.Bodies)
                    bodies [body.name] = new CelestialBody (body);
                return bodies;
            }
        }

        /// <summary>
        /// The currently targeted celestial body.
        /// </summary>
        [KRPCProperty (Nullable = true, GameScene = GameScene.Flight)]
        public static CelestialBody TargetBody {
            get {
                var target = FlightGlobals.fetch.VesselTarget as global::CelestialBody;
                return target != null ? new CelestialBody (target) : null;
            }
            set { FlightGlobals.fetch.SetVesselTarget (ReferenceEquals (value, null) ? null : value.InternalBody, true); }
        }

        /// <summary>
        /// The currently targeted vessel.
        /// </summary>
        [KRPCProperty (Nullable = true, GameScene = GameScene.Flight)]
        public static Vessel TargetVessel {
            get {
                var target = FlightGlobals.fetch.VesselTarget as global::Vessel;
                return target != null ? new Vessel (target) : null;
            }
            set { FlightGlobals.fetch.SetVesselTarget (ReferenceEquals (value, null) ? null : value.InternalVessel, true); }
        }

        /// <summary>
        /// The currently targeted docking port.
        /// </summary>
        [KRPCProperty (Nullable = true, GameScene = GameScene.Flight)]
        public static Parts.DockingPort TargetDockingPort {
            get {
                var target = FlightGlobals.fetch.VesselTarget as ModuleDockingNode;
                return target != null ? new Parts.DockingPort (new Parts.Part (target.part)) : null;
            }
            set { FlightGlobals.fetch.SetVesselTarget (ReferenceEquals (value, null) ? null : value.InternalPort, true); }
        }

        /// <summary>
        /// Clears the current target.
        /// </summary>
        [KRPCProcedure (GameScene = GameScene.Flight)]
        public static void ClearTarget ()
        {
            FlightGlobals.fetch.SetVesselTarget (null, true);
        }

        /// <summary>
        /// The waypoint manager.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public static WaypointManager WaypointManager {
            get { return new WaypointManager (); }
        }

        /// <summary>
        /// The contract manager.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.SpaceCenter | GameScene.TrackingStation | GameScene.Editor)]
        public static ContractManager ContractManager {
            get { return new ContractManager(); }
        }

        /// <summary>
        /// The alarm manager.
        /// </summary>
        [KRPCProperty]
        public static AlarmManager AlarmManager
        {
            get { return new AlarmManager(); }
        }

        /// <summary>
        /// The editor, for inspecting the vessel that is being constructed.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Editor)]
        public static Editor Editor {
            get { return new Editor (); }
        }

        internal static string GetFullCraftDirectory (string craftDirectory)
        {
            return KSPUtil.ApplicationRootPath + "saves/" + HighLogic.SaveFolder + "/Ships/" + craftDirectory;
        }

        /// <summary>
        /// Returns a list of vessels from the given <paramref name="craftDirectory"/>
        /// that can be launched.
        /// </summary>
        /// <param name="craftDirectory">Name of the directory in the current saves
        /// "Ships" directory. For example <c>"VAB"</c> or <c>"SPH"</c>.</param>
        [KRPCProcedure]
        public static IList<string> LaunchableVessels (string craftDirectory)
        {
            try {
                var directory = new DirectoryInfo (GetFullCraftDirectory (craftDirectory));
                return directory.GetFiles ("*.craft").Select (file => Path.GetFileNameWithoutExtension (file.Name)).ToList ();
            } catch (DirectoryNotFoundException) {
                return new List<string> ();
            }
        }

        /// <summary>
        /// Helper class for launching a new vessel.
        /// </summary>
        sealed class LaunchConfig {
            public LaunchConfig(string craftDirectory, string name, string launchSite, bool recover, IList<string> crew, string flagUrl) {
                // Resolve the requested crew before touching any game state, so an unknown or
                // unavailable Kerbal aborts the launch without side effects.
                List<ProtoCrewMember> requestedCrew = null;
                if (crew != null && crew.Count > 0) {
                    requestedCrew = new List<ProtoCrewMember>();
                    foreach (var crewName in crew) {
                        var kerbal = GetKerbal(crewName);
                        if (kerbal == null)
                            throw new ArgumentException("No Kerbal named '" + crewName + "'");
                        if (kerbal.InternalCrewMember.rosterStatus != ProtoCrewMember.RosterStatus.Available)
                            throw new ArgumentException("Kerbal '" + crewName + "' is not available");
                        requestedCrew.Add(kerbal.InternalCrewMember);
                    }
                }
                LaunchSite = launchSite;
                Recover = recover;
                FlagUrl = string.IsNullOrEmpty(flagUrl) ? EditorLogic.FlagURL : flagUrl;
                // Load the vessel and its default crew
                if (craftDirectory == "VAB")
                    EditorDriver.editorFacility = KSPEditorFacility.VAB;
                else if (craftDirectory == "SPH")
                    EditorDriver.editorFacility = KSPEditorFacility.SPH;
                else
                    throw new ArgumentException("Invalid craftDirectory, should be VAB or SPH");
                Path = GetFullCraftDirectory(craftDirectory) + "/" + name + ".craft";
                template = ShipConstruction.LoadTemplate(Path);
                if (template == null)
                    throw new InvalidOperationException("Failed to load template for vessel");
                manifest = VesselCrewManifest.FromConfigNode(template.config);
                if (manifest == null)
                    throw new InvalidOperationException("Failed to load manifest from vessel template");
                if (crew == null) {
                    // Use the craft's default crew assignments.
                    manifest = HighLogic.CurrentGame.CrewRoster.DefaultCrewForVessel(template.config, manifest, true, false);
                } else if (crew.Count == 0) {
                    // Launch with no crew. An empty roster with auto-hire disabled leaves every
                    // seat unfilled.
                    var crewRoster = new KerbalRoster(HighLogic.CurrentGame.Mode);
                    manifest = crewRoster.DefaultCrewForVessel(template.config, manifest, false, false);
                } else {
                    // Place exactly the named Kerbals, in the order given. Each takes the next
                    // empty seat, scanning parts in manifest order then seats by index, so a
                    // Kerbal's position in the list maps deterministically onto the craft's seats.
                    foreach (var crewMember in requestedCrew) {
                        if (!AddCrewToManifest(manifest, crewMember))
                            throw new ArgumentException("The craft does not have enough seats for the requested crew");
                    }
                }
                if (manifest == null)
                    throw new InvalidOperationException("Failed to load manifest");

                facility = (craftDirectory == "SPH") ? SpaceCenterFacility.SpaceplaneHangar : SpaceCenterFacility.VehicleAssemblyBuilding;
                facilityLevel = ScenarioUpgradeableFacilities.GetFacilityLevel(facility);
                site = (launchSite == "Runway") ? SpaceCenterFacility.Runway : SpaceCenterFacility.LaunchPad;
                siteLevel = ScenarioUpgradeableFacilities.GetFacilityLevel(site);
                isPad = (site == SpaceCenterFacility.LaunchPad);
            }

            static bool AddCrewToManifest(VesselCrewManifest manifest, ProtoCrewMember protoCrewMember)
            {
                foreach (var partManifest in manifest.PartManifests) {
                    for (int seatIndex = 0; seatIndex < partManifest.partCrew.Length; seatIndex++) {
                        if (string.IsNullOrEmpty(partManifest.partCrew[seatIndex])) {
                            partManifest.AddCrewToSeat(protoCrewMember, seatIndex);
                            return true;
                        }
                    }
                }
                return false;
            }

            public void RunPreFlightChecks()
            {
                var checks = new PreFlightCheck(
                    () => { preFlightChecksComplete = true; },
                    () => error = "Failed to launch vessel. Did not pass pre-flight checks.");
                var gameVars = GameVariables.Instance;
                checks.AddTest(new CraftWithinPartCountLimit(template, facility, gameVars.GetPartCountLimit(facilityLevel, isPad)));
                checks.AddTest(new CraftWithinSizeLimits(template, site, gameVars.GetCraftSizeLimit(siteLevel, isPad)));
                checks.AddTest(new CraftWithinMassLimits(template, site, gameVars.GetCraftMassLimit(siteLevel, isPad)));
                checks.AddTest(new ExperimentalPartsAvailable(manifest));
                checks.AddTest(new CanAffordLaunchTest(template, Funding.Instance));
                var launchSite = LaunchSite;
                checks.AddTest(new FacilityOperational(launchSite, launchSite));
                checks.AddTest(new NoControlSources(manifest));
                checks.RunTests();
            }

            public string LaunchSite { get; private set; }
            public bool Recover { get; private set; }
            public string Path { get; private set; }
            public string FlagUrl { get; private set; }

            readonly ShipTemplate template;
            readonly public VesselCrewManifest manifest;
            readonly SpaceCenterFacility facility;
            readonly float facilityLevel;
            readonly SpaceCenterFacility site;
            readonly float siteLevel;
            readonly bool isPad;

            public bool preFlightChecksComplete;
            public string error;
        };

        /// <summary>
        /// Launch a vessel.
        /// </summary>
        /// <param name="craftDirectory">Name of the directory in the current saves
        /// "Ships" directory, that contains the craft file.
        /// For example <c>"VAB"</c> or <c>"SPH"</c>.</param>
        /// <param name="name">Name of the vessel to launch. This is the name of the ".craft" file
        /// in the save directory, without the ".craft" file extension.</param>
        /// <param name="launchSite">Name of the launch site. For example <c>"LaunchPad"</c> or
        /// <c>"Runway"</c>.</param>
        /// <param name="crew">The Kerbals to place in the craft, by name. Controls how the craft is
        /// crewed, as described in the remarks.</param>
        /// <param name="recover">If true and there is a vessel on the launch site,
        /// recover it before launching.</param>
        /// <param name="flagUrl">If not <c>null</c>, the asset URL of the mission flag to use for the launch.</param>
        /// <remarks>
        /// The <paramref name="crew"/> parameter controls how the craft is crewed:
        /// <list type="bullet">
        /// <item><description>If <c>null</c>, the craft's default crew assignments are used.
        /// </description></item>
        /// <item><description>If an empty list, the craft is launched with no crew.
        /// </description></item>
        /// <item><description>Otherwise, the named Kerbals are placed in the craft in the order
        /// given: the first name takes the first seat, the second name the next seat, and so on,
        /// scanning the craft's parts in order. No other Kerbals are hired to fill remaining seats.
        /// Throws an exception, without launching, if a name does not match an available Kerbal
        /// or the craft has too few seats for the requested crew.</description></item>
        /// </list>
        /// Throws an exception if any of the games pre-flight checks fail.
        /// </remarks>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation LaunchVessel (
            string craftDirectory, string name, string launchSite, IList<string> crew = null,
            bool recover = true, string flagUrl = "")
        {
            CloseDialogs();
            var config = new LaunchConfig(craftDirectory, name, launchSite, recover, crew, flagUrl);
            config.RunPreFlightChecks();
            return Operation.Of (Launch (config));
        }

        /// <summary>
        /// Outcome of <see cref="LaunchVesselCoroutine"/>. Carries the failure reason, if any,
        /// so the caller decides how to report it. The coroutine itself does not log.
        /// </summary>
        internal sealed class LaunchResult
        {
            public string Error { get; set; }
        }

        internal static System.Collections.IEnumerator LaunchVesselCoroutine (
            string craftDirectory, string name, string launchSite, IList<string> crew,
            LaunchResult result, bool recover = true, string flagUrl = "")
        {
            LaunchConfig config = null;
            try {
                CloseDialogs();
                config = new LaunchConfig(craftDirectory, name, launchSite, recover, crew, flagUrl);
                config.RunPreFlightChecks();
            } catch (Exception e) {
                result.Error = "pre-flight preparation failed: " + e.Message;
            }
            if (result.Error != null)
                yield break;

            while (!config.preFlightChecksComplete && config.error == null)
                yield return null;

            if (config.error != null) {
                result.Error = config.error;
                yield break;
            }

            // A coroutine runs from Update, so it starts the launch itself
            try {
                ClearLaunchSite(config);
                StartLaunch(config);
            } catch (Exception e) {
                result.Error = "launch failed: " + e.Message;
            }
        }

        /// <summary>
        /// Wait until the pre-flight checks for the new vessel are complete, then launch it.
        /// </summary>
        static IEnumerable<Step> Launch (LaunchConfig config)
        {
            yield return Step.Until (() => config.error != null || config.preFlightChecksComplete);
            if (config.error != null)
                throw new InvalidOperationException (config.error);
            ClearLaunchSite (config);
            foreach (var step in LoadFlight (() => StartLaunch (config)))
                yield return step;
        }

        static void ClearLaunchSite(LaunchConfig config)
        {
            var vesselsToRecover = ShipConstruction.FindVesselsLandedAt(HighLogic.CurrentGame.flightState, config.LaunchSite);
            if (vesselsToRecover.Any()) {
                // Recover existing vessels if the launch site is not clear
                if (!config.Recover)
                    throw new InvalidOperationException("Launch site not clear");
                foreach (var vessel in vesselsToRecover)
                    ShipConstruction.RecoverVesselFromFlight(vessel, HighLogic.CurrentGame.flightState, true);
            }
        }

        static void StartLaunch(LaunchConfig config)
        {
            FlightDriver.StartWithNewLaunch(config.Path, config.FlagUrl, config.LaunchSite, config.manifest);
        }

        /// <summary>
        /// Launch a new vessel from the VAB onto the launchpad.
        /// </summary>
        /// <param name="name">Name of the vessel to launch.</param>
        /// <param name="recover">If true and there is a vessel on the launch pad,
        /// recover it before launching.</param>
        /// <remarks>
        /// This is equivalent to calling <see cref="LaunchVessel"/> with the craft directory
        /// set to "VAB" and the launch site set to "LaunchPad".
        /// Throws an exception if any of the games pre-flight checks fail.
        /// </remarks>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation LaunchVesselFromVAB (string name, bool recover = true)
        {
            return LaunchVessel ("VAB", name, "LaunchPad", recover: recover);
        }

        /// <summary>
        /// Launch a new vessel from the SPH onto the runway.
        /// </summary>
        /// <param name="name">Name of the vessel to launch.</param>
        /// <param name="recover">If true and there is a vessel on the runway,
        /// recover it before launching.</param>
        /// <remarks>
        /// This is equivalent to calling <see cref="LaunchVessel"/> with the craft directory
        /// set to "SPH" and the launch site set to "Runway".
        /// Throws an exception if any of the games pre-flight checks fail.
        /// </remarks>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation LaunchVesselFromSPH (string name, bool recover = true)
        {
            return LaunchVessel ("SPH", name, "Runway", recover: recover);
        }

        /// <summary>
        /// Save the game with a given name.
        /// This will create a save file called <c>name.sfs</c> in the folder of the
        /// current save game.
        /// </summary>
        /// <param name="name">Name of the save.</param>
        [KRPCProcedure]
        public static void Save (string name)
        {
            GamePersistence.SaveGame (name, HighLogic.SaveFolder, SaveMode.OVERWRITE);
        }

        /// <summary>
        /// Load the game with the given name.
        /// This will create a load a save file called <c>name.sfs</c> from the folder of the
        /// current save game.
        /// </summary>
        /// <param name="name">Name of the save.</param>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation Load (string name)
        {
            CloseDialogs ();
            var game = GamePersistence.LoadGame (name, HighLogic.SaveFolder, true, false);
            if (game == null || game.flightState == null || !game.compatible)
                throw new ArgumentException ("Failed to load " + name);
            // Add the scenario modules of installed mods that the save lacks, as the
            // game's own load dialogs do
            GamePersistence.UpdateScenarioModules (game);
            return Operation.Of (LoadFlight (() => FlightDriver.StartAndFocusVessel (game, game.flightState.activeVesselIdx)));
        }

        /// <summary>
        /// Save a quicksave.
        /// </summary>
        /// <remarks>
        /// This is the same as calling <see cref="Save"/> with the name "quicksave".
        /// </remarks>
        [KRPCProcedure]
        public static void Quicksave ()
        {
            Save ("quicksave");
        }

        /// <summary>
        /// Load a quicksave.
        /// </summary>
        /// <remarks>
        /// This is the same as calling <see cref="Load"/> with the name "quicksave".
        /// </remarks>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation Quickload ()
        {
            return Load ("quicksave");
        }

        /// <summary>
        /// Whether the game can be saved.
        /// </summary>
        /// <remarks>
        /// The game cannot be saved in some flight states, e.g. while under acceleration
        /// or moving over the surface. Setting
        /// <see cref="P:KRPC.Service.KRPC.KRPC.GameScene"/> to leave flight saves the
        /// game only when this is true.
        /// </remarks>
        [KRPCProperty]
        public static bool CanSave {
            get {
                return !HighLogic.LoadedSceneIsFlight || FlightGlobals.ActiveVessel == null ||
                    FlightGlobals.ClearToSave (false) == ClearToSaveStatus.CLEAR;
            }
        }

        /// <summary>
        /// Whether the current flight can be reverted to launch.
        /// </summary>
        [KRPCProcedure]
        public static bool CanRevertToLaunch()
        {
            return FlightDriver.CanRevert;
        }

        /// <summary>
        /// Revert the current flight to launch.
        /// </summary>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation RevertToLaunch()
        {
            if (!FlightDriver.CanRevert)
                return Operation.Of ();
            CloseDialogs();
            return Operation.Of (LoadFlight (FlightDriver.RevertToLaunch));
        }

        private static void CloseDialogs()
        {
            KSP.UI.Dialogs.FlightResultsDialog.Close();
            var recoveryDialog = UnityEngine.Object.FindObjectOfType<KSP.UI.Screens.MissionRecoveryDialog>();
            if (recoveryDialog != null)
            {
                recoveryDialog.gameObject.DestroyGameObject();
            }
        }

        /// <summary>
        /// Transfers a crew member to a different part.
        /// </summary>
        /// <param name="crewMember">The crew member to transfer.</param>
        /// <param name="targetPart">The part to move them to.</param>
        [KRPCProcedure(GameScene = GameScene.Flight)]
        public static void TransferCrew(CrewMember crewMember, Parts.Part targetPart)
        {
            var internalCrewMember = crewMember.InternalCrewMember;
            var transfer = CrewTransfer.Create(internalCrewMember.seat.part, internalCrewMember, delegate {});
            transfer.crew = internalCrewMember;
            var part = targetPart.InternalPart;
            transfer.tgtPart = part;
            transfer.MoveCrewTo(part);
        }

        /// <summary>
        /// An object that can be used to control the camera.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public static Camera Camera {
            get { return new Camera (); }
        }

        /// <summary>
        /// Whether the UI is visible.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public static bool UIVisible
        {
            get { return UIMasterController.Instance.mainCanvas.enabled; }
            set {
                var visible = UIVisible;
                if (value && !visible)
                    GameEvents.onShowUI.Fire();
                else if (!value && visible)
                    GameEvents.onHideUI.Fire();
            }
        }

        /// <summary>
        /// Whether the navball is visible.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public static bool Navball
        {
            get { return NavBallToggle.Instance.panel.expanded; }
            set {
                if (value)
                    NavBallToggle.Instance.panel.Expand();
                else
                    NavBallToggle.Instance.panel.Collapse();
            }
        }

        /// <summary>
        /// The current mode of the altimeter.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public static AltimeterMode AltimeterMode
        {
            get { return (AltimeterMode) AltitudeTumbler.Instance.CurrentMode; }
            set { AltitudeTumbler.Instance.SetModeTumbler((AltimeterDisplayState) value); }
        }

        /// <summary>
        /// The current universal time in seconds.
        /// </summary>
        [KRPCProperty]
        public static double UT {
            get { return Planetarium.GetUniversalTime (); }
        }

        /// <summary>
        /// The value of the <a href="https://en.wikipedia.org/wiki/Gravitational_constant">
        /// gravitational constant</a> G in <unit>N(m/kg)^2</unit>.
        /// </summary>
        [KRPCProperty]
        public static double G {
            get { return 6.67408e-11; }
        }

        /// <summary>
        /// The multiplier the game applies to every buoyant force.
        /// </summary>
        /// <remarks>
        /// Stock KSP sets it to 1.2. A buoyant force is a fifth larger than
        /// <a href="https://en.wikipedia.org/wiki/Archimedes%27_principle">Archimedes'
        /// principle</a> alone gives.
        /// </remarks>
        [KRPCProperty]
        public static double BuoyancyScalar {
            get { return PhysicsGlobals.BuoyancyScalar; }
        }

        // KSP warps on rails in the space center and tracking station as well as in flight.
        // The altitude limits, the throttle and physics warp only apply in flight.
        const GameScene WarpScenes = GameScene.Flight | GameScene.SpaceCenter | GameScene.TrackingStation;

        static bool InFlight {
            get { return (CallContext.GameScene & GameScene.Flight) != 0; }
        }

        // TimeWarp.fetch is null until TimeWarp.Awake runs in the new scene
        static TimeWarp TimeWarpInstance {
            get {
                var instance = TimeWarp.fetch;
                if (instance == null)
                    throw new InvalidOperationException ("Time warp is not available");
                return instance;
            }
        }

        /// <summary>
        /// The current time warp mode. Returns <see cref="WarpMode.None"/> if time
        /// warp is not active, <see cref="WarpMode.Rails"/> if regular "on-rails" time warp
        /// is active, or <see cref="WarpMode.Physics"/> if physical time warp is active.
        /// </summary>
        [KRPCProperty (GameScene = WarpScenes)]
        public static WarpMode WarpMode {
            get {
                if (TimeWarp.CurrentRateIndex == 0)
                    return WarpMode.None;
                if (TimeWarp.WarpMode == TimeWarp.Modes.HIGH)
                    return WarpMode.Rails;
                return WarpMode.Physics;
            }
        }

        /// <summary>
        /// The current warp rate. This is the rate at which time is passing for
        /// either on-rails or physical time warp. For example, a value of 10 means
        /// time is passing 10x faster than normal. Returns 1 if time warp is not
        /// active.
        /// </summary>
        [KRPCProperty (GameScene = WarpScenes)]
        public static float WarpRate {
            get { return TimeWarp.CurrentRate; }
        }

        /// <summary>
        /// The current warp factor. This is the index of the rate at which time
        /// is passing for either regular "on-rails" or physical time warp. Returns 0
        /// if time warp is not active. When in on-rails time warp, this is equal to
        /// <see cref="RailsWarpFactor"/>, and in physics time warp, this is equal to
        /// <see cref="PhysicsWarpFactor"/>.
        /// </summary>
        [KRPCProperty (GameScene = WarpScenes)]
        public static float WarpFactor {
            get { return TimeWarp.CurrentRateIndex; }
        }

        /// <summary>
        /// The time warp rate, using regular "on-rails" time warp. A value between
        /// 0 and 7 inclusive. 0 means no time warp. Returns 0 if physical time warp
        /// is active.
        ///
        /// If requested time warp factor cannot be set, it will be set to the next
        /// lowest possible value. For example, if the vessel is too close to a
        /// planet. See <a href="https://wiki.kerbalspaceprogram.com/wiki/Time_warp">
        /// the KSP wiki</a> for details.
        /// </summary>
        /// <remarks>
        /// Outside the flight scene, every factor can be set.
        /// </remarks>
        [KRPCProperty (GameScene = WarpScenes)]
        public static int RailsWarpFactor {
            get { return WarpMode == WarpMode.Rails ? TimeWarp.CurrentRateIndex : 0; }
            set {
                // Set throttle to 0 when attempting to warp; can't warp when throttled up
                if (InFlight)
                    FlightInputHandler.state.mainThrottle = 0;
                SetWarpFactor (TimeWarp.Modes.HIGH, value.Clamp (0, MaximumRailsWarpFactor));
            }
        }

        /// <summary>
        /// The physical time warp rate. A value between 0 and 3 inclusive. 0 means
        /// no time warp. Returns 0 if regular "on-rails" time warp is active.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public static int PhysicsWarpFactor {
            get { return WarpMode == WarpMode.Physics ? TimeWarp.CurrentRateIndex : 0; }
            set { SetWarpFactor (TimeWarp.Modes.LOW, value.Clamp (0, 3)); }
        }

        /// <summary>
        /// Returns <c>true</c> if regular "on-rails" time warp can be used, at the specified warp
        /// <paramref name="factor"/>. The maximum time warp rate is limited by various things,
        /// including how close the active vessel is to a planet. See
        /// <a href="https://wiki.kerbalspaceprogram.com/wiki/Time_warp">the KSP wiki</a>
        /// for details.
        /// </summary>
        /// <remarks>
        /// Outside the flight scene, every valid factor can be used.
        /// </remarks>
        /// <param name="factor">The warp factor to check.</param>
        [KRPCProcedure (GameScene = WarpScenes)]
        public static bool CanRailsWarpAt (int factor = 1)
        {
            if (factor == 0)
                return true;
            // Not a valid factor
            if (factor < 0 || factor >= TimeWarpInstance.warpRates.Length)
                return false;
            return RailsWarpLimit (factor) == factor;
        }

        /// <summary>
        /// The current maximum regular "on-rails" warp factor that can be set.
        /// A value between 0 and 7 inclusive. See
        /// <a href="https://wiki.kerbalspaceprogram.com/wiki/Time_warp">the KSP wiki</a>
        /// for details.
        /// </summary>
        /// <remarks>
        /// Outside the flight scene, this is the highest factor.
        /// </remarks>
        [KRPCProperty (GameScene = WarpScenes)]
        public static int MaximumRailsWarpFactor {
            get { return RailsWarpLimit (TimeWarpInstance.warpRates.Length - 1); }
        }

        delegate int MaxOnRailsRateIdx (TimeWarp timeWarp, int factor, bool lookAhead, out ClearToSaveStatus reason);

        static readonly MaxOnRailsRateIdx getMaxOnRailsRateIdx =
            Accessor.Method<MaxOnRailsRateIdx> (typeof (TimeWarp), "getMaxOnRailsRateIdx");

        /// <summary>
        /// The highest rails warp factor, up to <paramref name="factor"/>, that the game allows.
        /// In flight this is the limit TimeWarp.SetRate applies, which depends on the
        /// ORBIT_WARP_MAXRATE_MODE setting.
        /// </summary>
        static int RailsWarpLimit (int factor)
        {
            if (!InFlight)
                return factor;
            // Throttle is non-zero
            if (!ActiveVessel.InternalVessel.LandedOrSplashed && FlightInputHandler.state.mainThrottle > 0f)
                return 0;
            if (getMaxOnRailsRateIdx == null)
                throw new InvalidOperationException ("TimeWarp.getMaxOnRailsRateIdx not found");
            ClearToSaveStatus reason;
            return getMaxOnRailsRateIdx (TimeWarpInstance, factor, true, out reason);
        }

        /// <summary>
        /// Uses time acceleration to warp forward to a time in the future, specified
        /// by universal time <paramref name="ut"/>. This call blocks until the desired
        /// time is reached. Uses regular "on-rails" or physical time warp as appropriate.
        /// For example, physical time warp is used when the active vessel is traveling
        /// through an atmosphere. When using regular "on-rails" time warp, the warp
        /// rate is limited by <paramref name="maxRailsRate"/>, and when using physical
        /// time warp, the warp rate is limited by <paramref name="maxPhysicsRate"/>.
        /// </summary>
        /// <remarks>
        /// Outside the flight scene, only regular "on-rails" time warp is used.
        /// Throws an exception if the game scene changes during the time warp.
        /// </remarks>
        /// <param name="ut">The universal time to warp to, in seconds.</param>
        /// <param name="maxRailsRate">The maximum warp rate in regular "on-rails" time warp.
        /// </param>
        /// <param name="maxPhysicsRate">The maximum warp rate in physical time warp.</param>
        [KRPCProcedure (GameScene = WarpScenes)]
        public static Operation WarpTo (double ut, float maxRailsRate = 100000, float maxPhysicsRate = 2)
        {
            return Operation.Of (Warp (ut, maxRailsRate, maxPhysicsRate, CallContext.GameScene & WarpScenes));
        }

        // The warp rate control is adapted from MechJeb2 (GPLv3, https://github.com/MuMech/MechJeb2),
        // MechJebModuleWarpController.cs
        static IEnumerable<Step> Warp (double ut, float maxRailsRate, float maxPhysicsRate, GameScene scene)
        {
            try {
                while (true) {
                    // The server checks the game scene of the first call only
                    if ((CallContext.GameScene & WarpScenes) != scene)
                        throw new InvalidOperationException ("The game scene changed during the time warp");
                    float rate = Mathf.Clamp ((float)(ut - Planetarium.GetUniversalTime ()), 1f, maxRailsRate);

                    if (CanRailsWarpAt ())
                        RailsWarpAtRate (rate);
                    else
                        PhysicsWarpAtRate (Mathf.Min (rate, Math.Min (maxRailsRate, maxPhysicsRate)));

                    if (Planetarium.GetUniversalTime () >= ut)
                        break;
                    yield return Step.Next;
                }
            } finally {
                // Stop the warp once it is done, and when the client disconnects during it
                if ((CallContext.GameScene & WarpScenes) == scene && TimeWarp.CurrentRateIndex > 0)
                    SetWarpFactor (TimeWarp.Modes.HIGH, 0);
            }
        }

        static void SetWarpMode (TimeWarp.Modes mode)
        {
            if (TimeWarp.WarpMode != mode) {
                TimeWarpInstance.Mode = mode;
                TimeWarp.SetRate (0, true);
            }
        }

        static void SetWarpFactor (TimeWarp.Modes mode, int factor)
        {
            SetWarpMode (mode);
            TimeWarp.SetRate (factor, false);
        }

        /// <summary>
        /// Warp using regular "on-rails" time warp at the given rate.
        /// </summary>
        static void RailsWarpAtRate (float rate)
        {
            SetWarpMode (TimeWarp.Modes.HIGH);
            if (rate < TimeWarpInstance.warpRates [TimeWarp.CurrentRateIndex])
                DecreaseRailsWarp ();
            else if (TimeWarp.CurrentRateIndex + 1 < TimeWarpInstance.warpRates.Length &&
                     rate >= TimeWarpInstance.warpRates [TimeWarp.CurrentRateIndex + 1])
                IncreaseRailsWarp ();
        }

        /// <summary>
        /// Decrease the regular "on-rails" time warp factor.
        /// </summary>
        static void DecreaseRailsWarp ()
        {
            if (TimeWarp.WarpMode != TimeWarp.Modes.HIGH)
                throw new InvalidOperationException ("Not in on-rails time warp");
            if (TimeWarp.CurrentRateIndex > 0)
                TimeWarp.SetRate (TimeWarp.CurrentRateIndex - 1, false);
        }

        /// <summary>
        /// Increase the regular "on-rails" time warp factor.
        /// </summary>
        static void IncreaseRailsWarp ()
        {
            if (TimeWarp.WarpMode != TimeWarp.Modes.HIGH)
                throw new InvalidOperationException ("Not in on-rails time warp");
            // Check if we're already warping at the maximum rate
            if (TimeWarp.CurrentRateIndex >= MaximumRailsWarpFactor)
                return;
            // Check that the previous rate update has taken effect
            float currentRate = TimeWarpInstance.warpRates [TimeWarp.CurrentRateIndex];
            if (Math.Abs (currentRate - TimeWarp.CurrentRate) > 0.01)
                return;
            // Increase the rate
            TimeWarp.SetRate (TimeWarp.CurrentRateIndex + 1, false);
        }

        /// <summary>
        /// Warp using physics time warp at the given rate.
        /// </summary>
        static void PhysicsWarpAtRate (float rate)
        {
            SetWarpMode (TimeWarp.Modes.LOW);
            if (rate < TimeWarpInstance.physicsWarpRates [TimeWarp.CurrentRateIndex])
                DecreasePhysicsWarp ();
            else if (TimeWarp.CurrentRateIndex + 1 < TimeWarpInstance.physicsWarpRates.Length &&
                     rate >= TimeWarpInstance.physicsWarpRates [TimeWarp.CurrentRateIndex + 1])
                IncreasePhysicsWarp ();
        }

        /// <summary>
        /// Decrease the physics time warp factor.
        /// </summary>
        static void DecreasePhysicsWarp ()
        {
            if (TimeWarp.WarpMode != TimeWarp.Modes.LOW)
                throw new InvalidOperationException ("Not in physical time warp");
            if (TimeWarp.CurrentRateIndex > 0)
                TimeWarp.SetRate (TimeWarp.CurrentRateIndex - 1, false);
        }

        /// <summary>
        /// Decrease the physics time warp factor.
        /// </summary>
        static void IncreasePhysicsWarp ()
        {
            if (TimeWarp.WarpMode != TimeWarp.Modes.LOW)
                throw new InvalidOperationException ("Not in physical time warp");
            // Check if we're already warping at the maximum rate
            if (TimeWarp.CurrentRateIndex + 1 >= TimeWarpInstance.physicsWarpRates.Length)
                return;
            // Check that the previous rate update has taken effect
            var currentRate = TimeWarpInstance.physicsWarpRates [TimeWarp.CurrentRateIndex];
            if (Math.Abs (currentRate - TimeWarp.CurrentRate) > 0.01)
                return;
            // Increase the rate
            TimeWarp.SetRate (TimeWarp.CurrentRateIndex + 1, false);
        }

        /// <summary>
        /// Converts a position from one reference frame to another.
        /// </summary>
        /// <param name="position">Position, as a vector, in reference frame
        /// <paramref name="from"/>.</param>
        /// <param name="from">The reference frame that the position is in.</param>
        /// <param name="to">The reference frame to covert the position to.</param>
        /// <returns>The corresponding position, as a vector, in reference frame
        /// <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple3 TransformPosition (Tuple3 position, ReferenceFrame from, ReferenceFrame to)
        {
            CheckReferenceFrames (from, to);
            return to.PositionFromWorldSpace (from.PositionToWorldSpace (position.ToVector ())).ToTuple ();
        }

        /// <summary>
        /// Converts a direction from one reference frame to another.
        /// </summary>
        /// <param name="direction">Direction, as a vector, in reference frame
        /// <paramref name="from"/>. </param>
        /// <param name="from">The reference frame that the direction is in.</param>
        /// <param name="to">The reference frame to covert the direction to.</param>
        /// <returns>The corresponding direction, as a vector, in reference frame
        /// <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple3 TransformDirection (Tuple3 direction, ReferenceFrame from, ReferenceFrame to)
        {
            CheckReferenceFrames (from, to);
            return to.DirectionFromWorldSpace (from.DirectionToWorldSpace (direction.ToVector ())).ToTuple ();
        }

        /// <summary>
        /// Converts a rotation from one reference frame to another.
        /// </summary>
        /// <param name="rotation">Rotation, as a quaternion of the form <c>(x, y, z, w)</c>,
        /// in reference frame <paramref name="from"/>.</param>
        /// <param name="from">The reference frame that the rotation is in.</param>
        /// <param name="to">The reference frame to covert the rotation to.</param>
        /// <returns>The corresponding rotation, as a quaternion of the form
        /// <c>(x, y, z, w)</c>, in reference frame <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple4 TransformRotation (Tuple4 rotation, ReferenceFrame from, ReferenceFrame to)
        {
            CheckReferenceFrames (from, to);
            return to.RotationFromWorldSpace (from.RotationToWorldSpace (rotation.ToQuaternion ())).ToTuple ();
        }

        /// <summary>
        /// Converts a velocity (acting at the specified position) from one reference frame
        /// to another. The position is required to take the relative angular velocity of the
        /// reference frames into account.
        /// </summary>
        /// <param name="position">Position, as a vector, in reference frame
        /// <paramref name="from"/>.</param>
        /// <param name="velocity">Velocity, as a vector that points in the direction of travel and
        /// whose magnitude is the speed in <unit>m/s</unit>, in reference frame
        /// <paramref name="from"/>.</param>
        /// <param name="from">The reference frame that the position and velocity are in.</param>
        /// <param name="to">The reference frame to covert the velocity to.</param>
        /// <returns>The corresponding velocity, as a vector, in reference frame
        /// <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple3 TransformVelocity (Tuple3 position, Tuple3 velocity, ReferenceFrame from, ReferenceFrame to)
        {
            CheckReferenceFrames (from, to);
            var worldPosition = from.PositionToWorldSpace (position.ToVector ());
            var worldVelocity = from.VelocityToWorldSpace (position.ToVector (), velocity.ToVector ());
            return to.VelocityFromWorldSpace (worldPosition, worldVelocity).ToTuple ();
        }

        static void CheckReferenceFrames (ReferenceFrame from, ReferenceFrame to)
        {
            if (ReferenceEquals (from, null))
                throw new ArgumentNullException (nameof (from));
            if (ReferenceEquals (to, null))
                throw new ArgumentNullException (nameof (to));
        }

        // Skips trigger colliders, the detection volumes of parts such as the robotic arm scanner
        static bool Raycast (Vector3 position, Vector3 direction, out RaycastHit hitInfo)
        {
            return Physics.Raycast (
                position, direction, out hitInfo, Mathf.Infinity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Cast a ray from a given position in a given direction, and return the distance to the hit point.
        /// If no hit occurs, returns infinity.
        /// </summary>
        /// <param name="position">Position, as a vector, of the origin of the ray.</param>
        /// <param name="direction">Direction of the ray, as a unit vector.</param>
        /// <param name="referenceFrame">The reference frame that the position and direction are in.</param>
        /// <returns>The distance to the hit, in meters, or infinity if there was no hit.</returns>
        [KRPCProcedure]
        public static double RaycastDistance (Tuple3 position, Tuple3 direction, ReferenceFrame referenceFrame)
        {
            var worldPosition = referenceFrame.PositionToWorldSpace (position.ToVector ());
            var worldDirection = referenceFrame.DirectionToWorldSpace (direction.ToVector ());
            RaycastHit hitInfo;
            bool hit = Raycast (worldPosition, worldDirection, out hitInfo);
            return hit ? hitInfo.distance : Double.PositiveInfinity;
        }

        /// <summary>
        /// Cast a ray from a given position in a given direction, and return the part that it hits.
        /// If no hit occurs, returns <c>null</c>.
        /// </summary>
        /// <param name="position">Position, as a vector, of the origin of the ray.</param>
        /// <param name="direction">Direction of the ray, as a unit vector.</param>
        /// <param name="referenceFrame">The reference frame that the position and direction are in.</param>
        /// <returns>The part that was hit or <c>null</c> if there was no hit.</returns>
        [KRPCProcedure (Nullable = true, GameScene = GameScene.Flight)]
        public static Parts.Part RaycastPart (Tuple3 position, Tuple3 direction, ReferenceFrame referenceFrame)
        {
            var worldPosition = referenceFrame.PositionToWorldSpace (position.ToVector ());
            var worldDirection = referenceFrame.DirectionToWorldSpace (direction.ToVector ());
            RaycastHit hitInfo;
            bool hit = Raycast (worldPosition, worldDirection, out hitInfo);
            if (!hit)
                return null;
            var part = hitInfo.collider.gameObject.GetComponentInParent<global::Part>();
            return part == null ? null : new Parts.Part (part);
        }

        /// <summary>
        /// Whether <a href="https://github.com/xCuri0/IndividualRCS">IndividualRCS</a> is installed.
        /// </summary>
        [KRPCProperty]
        public static bool IndividualRCSAvailable
        {
            get
            {
                System.Type adjusterType = System.Type.GetType("IndividualRCS.AdjusterIndividualRCS, IndividualRCS");
                return adjusterType != null;
            }
        }

        /// <summary>
        /// Creates a Kerbal.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="job"></param>
        /// <param name="male"></param>
        [KRPCProcedure]
        public static void CreateKerbal(string name, string job, bool male)
        {
            var crewMember = new ProtoCrewMember(ProtoCrewMember.KerbalType.Crew, name);
            crewMember.gender = male ? ProtoCrewMember.Gender.Male : ProtoCrewMember.Gender.Female;
            KerbalRoster.SetExperienceTrait(crewMember, job);
            if (HighLogic.CurrentGame.Mode == Game.Modes.CAREER)
            {
                Funding.Instance.AddFunds(-GameVariables.Instance.GetRecruitHireCost(HighLogic.CurrentGame.CrewRoster.GetActiveCrewCount()), TransactionReasons.CrewRecruited);
            }
            HighLogic.CurrentGame.CrewRoster.AddCrewMember(crewMember);
        }

        /// <summary>
        /// The Kerbals in the roster.
        /// </summary>
        [KRPCProperty]
        public static IList<CrewMember> Kerbals
        {
            get {
                var roster = HighLogic.CurrentGame.CrewRoster;
                var kerbals = new List<CrewMember> (roster.Count);
                for (int i = 0; i < roster.Count; i++)
                    kerbals.Add (new CrewMember (roster [i]));
                return kerbals;
            }
        }

        /// <summary>
        /// Find a Kerbal by name.
        /// </summary>
        /// <param name="name"></param>
        /// <returns><c>null</c> if no Kerbal with the given name exists.</returns>
        [KRPCProcedure(Nullable = true)]
        public static CrewMember GetKerbal(string name)
        {
            var crewMember = HighLogic.CurrentGame.CrewRoster [name];
            return crewMember == null ? null : new CrewMember (crewMember);
        }

        /// <summary>
        /// The visible objects in map mode.
        /// </summary>
        [KRPCProperty(GameScene = GameScene.All)]
        public static MapFilterType MapFilter
        {
            // The game's All is -1
            get { return (MapFilterType)(MapViewFiltering.GetFilterState() & (int)MapFilterType.All); }
            set {
                var filter = value == MapFilterType.All ?
                    MapViewFiltering.VesselTypeFilter.All : (MapViewFiltering.VesselTypeFilter)value;
                MapViewFiltering.SetFilter(filter);
            }
        }

        /// <summary>
        /// Saves a screenshot.
        /// </summary>
        /// <param name="filePath">The path of the file to save.</param>
        /// <param name="scale">Resolution scaling factor</param>
        [KRPCProcedure(GameScene = GameScene.Flight)]
        public static void Screenshot(string filePath, int scale = 1)
        {
            ScreenCapture.CaptureScreenshot(filePath, scale);
        }
    }
}
