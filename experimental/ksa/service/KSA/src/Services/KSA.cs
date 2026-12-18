using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Brutal.Numerics;
using KRPC.KSA.Utils;
using KRPC.Service;
using KRPC.Service.Attributes;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// Provides functionality to interact with Kitten Space Agency.
    /// </summary>
    [KRPCService]
    public static class KSA
    {
        /// <summary>
        /// The vehicle under the player's control, or <c>null</c> if there is none or the
        /// player controls a kitten on EVA.
        /// </summary>
        /// <remarks>
        /// Setting it moves the camera to the vehicle, as the switch vehicle key does. See
        /// <see cref="ActiveKitten"/> for a kitten on EVA.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public static Vehicle ActiveVehicle {
            get {
                var vehicle = Program.ControlledVehicle;
                return vehicle == null || vehicle is KittenEva ? null : new Vehicle (vehicle);
            }
            set {
                if (ReferenceEquals (value, null))
                    throw new ArgumentNullException (nameof (ActiveVehicle));
                Universe.FollowInHoveredViewport (value.InternalVehicle);
            }
        }

        /// <summary>
        /// The kitten on EVA under the player's control, or <c>null</c> if the player
        /// controls a vehicle.
        /// </summary>
        /// <remarks>
        /// Setting it moves the camera to the kitten. Throws an exception if the kitten is not
        /// on EVA. See <see cref="ActiveVehicle"/> for a vehicle.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public static Kitten ActiveKitten {
            get {
                var vehicle = Program.ControlledVehicle as KittenEva;
                return vehicle == null ? null : new Kitten (vehicle.Id);
            }
            set {
                if (ReferenceEquals (value, null))
                    throw new ArgumentNullException (nameof (ActiveKitten));
                Universe.FollowInHoveredViewport (value.Eva ?? throw new InvalidOperationException ("The kitten is not on EVA"));
            }
        }

        /// <summary>
        /// The game's main camera.
        /// </summary>
        [KRPCProperty]
        public static Camera Camera {
            get { return new Camera (); }
        }

        /// <summary>
        /// The kittens in the agency's roster, including those killed in action, keyed by name.
        /// </summary>
        /// <remarks>
        /// <see cref="Kitten.RosterIndex"/> gives their order in the roster.
        /// </remarks>
        [KRPCProperty]
        public static IDictionary<string, Kitten> Kittens {
            get {
                if (Universe.CurrentSystem == null)
                    throw new InvalidOperationException ("No game is loaded");
                var kittens = new Dictionary<string, Kitten> ();
                foreach (var kitten in Universe.KittenRoster.Kittens)
                    kittens [kitten.Name] = new Kitten (kitten.Name);
                return kittens;
            }
        }

        /// <summary>
        /// The vehicles in the current system, excluding kittens on EVA.
        /// </summary>
        [KRPCProperty]
        public static IList<Vehicle> Vehicles {
            get { return Utils.Vehicles.All.Select (vehicle => new Vehicle (vehicle)).ToList (); }
        }

        /// <summary>
        /// The planets, moons and stars in the current system, keyed by name.
        /// </summary>
        [KRPCProperty]
        public static IDictionary<string, Body> Bodies {
            get {
                var bodies = new Dictionary<string, Body> ();
                foreach (var body in Utils.Vehicles.Bodies)
                    bodies [body.Id] = new Body (body);
                return bodies;
            }
        }

        /// <summary>
        /// The universal time, in seconds.
        /// </summary>
        [KRPCProperty]
        public static double UT {
            get { return Universe.GetElapsedSeconds (); }
        }

        /// <summary>
        /// Whether the crew use up supplies, as set when the game was created.
        /// </summary>
        [KRPCProperty]
        public static bool LifeSupportEnabled {
            get { return Universe.Rules.LifeSupport; }
        }

        /// <summary>
        /// Whether radiation harms the crew, as set when the game was created.
        /// </summary>
        [KRPCProperty]
        public static bool RadiationEnabled {
            get { return Universe.Rules.Radiation; }
        }

        /// <summary>
        /// Whether a probe needs a signal to a ground station for full control, the game's
        /// Require Signal rule.
        /// </summary>
        /// <remarks>
        /// Clients control a vehicle whatever its signal. See <see cref="Vehicle.Comms"/>.
        /// </remarks>
        [KRPCProperty]
        public static bool SignalRequired {
            get { return Universe.Rules.RequireSignal; }
            set { Universe.Rules.RequireSignal = value; }
        }

        /// <summary>
        /// The factor the comms rules scale the range of every antenna by.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the factor is not a positive number.
        /// </remarks>
        [KRPCProperty]
        public static float CommsRangeScale {
            get { return Universe.Rules.Comms.RangeScale; }
            set { Universe.Rules.Comms.RangeScale = CheckScale (value); }
        }

        /// <summary>
        /// The factor the comms rules scale the range of links to ground stations by.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the factor is not a positive number.
        /// </remarks>
        [KRPCProperty]
        public static float GroundStationRangeScale {
            get { return Universe.Rules.Comms.GroundStationScale; }
            set { Universe.Rules.Comms.GroundStationScale = CheckScale (value); }
        }

        static float CheckScale (float value)
        {
            if (!(value > 0) || !float.IsFinite (value))
                throw new ArgumentOutOfRangeException (nameof (value), "The factor is not a positive number");
            return value;
        }

        /// <summary>
        /// Whether bodies block signals, a comms rule.
        /// </summary>
        [KRPCProperty]
        public static bool CommsLineOfSight {
            get { return Universe.Rules.Comms.LineOfSight; }
            set { Universe.Rules.Comms.LineOfSight = value; }
        }

        /// <summary>
        /// Whether an antenna draws power while it relays the signal of other vehicles, a comms
        /// rule.
        /// </summary>
        [KRPCProperty]
        public static bool CommsRelayPower {
            get { return Universe.Rules.Comms.RelayPower; }
            set { Universe.Rules.Comms.RelayPower = value; }
        }

        /// <summary>
        /// What the player can still do with a probe that loses its signal, a comms rule.
        /// </summary>
        [KRPCProperty]
        public static SignalLossControl SignalLossControl {
            get { return (SignalLossControl)Universe.Rules.Comms.LossLeaves; }
            set {
                if (!Enum.IsDefined (value))
                    throw new ArgumentOutOfRangeException (nameof (value));
                Universe.Rules.Comms.LossLeaves = (global::KSA.SignalLossControl)value;
            }
        }

        /// <summary>
        /// The simulation speed, as a multiple of real time. Zero when paused.
        /// </summary>
        /// <remarks>
        /// Setting it stops a warp in progress, such as one started by <see cref="WarpTo"/>.
        /// </remarks>
        [KRPCProperty]
        public static float SimulationSpeed {
            get { return (float)Universe.SimulationSpeed; }
            set {
                if (!(value >= 0))
                    throw new ArgumentOutOfRangeException (nameof (SimulationSpeed));
                // The game's warp sets the speed again each frame
                if (Universe.IsAutoWarpActive)
                    Universe.AutoWarpStop (false);
                Universe.SetSimulationSpeed (value, alert: false);
            }
        }

        /// <summary>
        /// Warp to the given universal time, and return once the warp has finished.
        /// The game slows the warp down to normal speed toward the end.
        /// </summary>
        /// <param name="ut">The universal time to warp to, in seconds.</param>
        /// <remarks>
        /// Does nothing when the time is in the past. Returns early if the game stops the
        /// warp, for example when its menu pauses the game, or a vehicle's supplies run out.
        /// </remarks>
        [KRPCProcedure]
        public static Operation WarpTo (double ut)
        {
            var seconds = ut - Universe.GetElapsedSeconds ();
            if (!(seconds > 0))
                return Operation.Of ();
            Universe.AutoWarpTo (Universe.GetElapsedTime () + seconds);
            return Operation.Of (Step.Until (() => !Universe.IsAutoWarpActive));
        }

        /// <summary>
        /// The vehicle designs that can be launched, keyed by name.
        /// </summary>
        [KRPCProperty]
        public static IDictionary<string, VehicleDesign> VehicleDesigns {
            get {
                var designs = new Dictionary<string, VehicleDesign> ();
                foreach (var design in VehicleDesign.All)
                    designs [design.Name] = design;
                return designs;
            }
        }

        /// <summary>
        /// Launch a vehicle from a launch site, and make it the active vehicle. Returns once
        /// the vehicle is on the launch site.
        /// </summary>
        /// <param name="name">The name of the vehicle design. See <see cref="VehicleDesigns"/>.</param>
        /// <param name="site">The name of the launch site. See <see cref="Body.LaunchSites"/>.</param>
        /// <returns>The vehicle. Its name is the vehicle's name, with a number appended if
        /// another vehicle has that name.</returns>
        /// <remarks>
        /// Throws an exception if there is no such vehicle or launch site, or the name is one
        /// of the game's kittens.
        /// </remarks>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation<Vehicle> LaunchVehicle (string name, string site)
        {
            var save = VehicleDesign.Find (name);
            if (save == null)
                throw new ArgumentException (Kitten.Find (name) != null ? name + " is a kitten, not a vehicle" : "No vehicle named " + name);
            Celestial celestial = null;
            LocationReference location = null;
            foreach (var body in Utils.Vehicles.Bodies) {
                if (body is Celestial candidate && candidate.GetLocation (site) is LandmarkReference { IsLaunchPad: true } landmark) {
                    celestial = candidate;
                    location = landmark;
                }
            }
            if (location == null)
                throw new ArgumentException ("No launch site named " + site);
            var tree = save.Load (Program.MainViewport) ?? throw new InvalidOperationException ("Failed to load vehicle " + name);
            tree.ApplyTankAssignments ();
            var id = name;
            for (var i = 1; Universe.CurrentSystem.All.TryGet (id, out Astronomical _); i++)
                id = name + "_" + i;
            CrewAssignmentWindow.ValidateSeatAssignments (tree, id, hasLaunched: false);
            // As the game's launch menu places a vehicle
            var mass = tree.ComputeInertMassPropertiesAsmb () + tree.ComputePropellantMassPropertiesAsmb ();
            var (min, max) = tree.ComputeBoundingBoxAsmb ();
            var state = global::KSA.Vehicle.GetInitialKinematicStateForLocation (
                celestial, Universe.GetNextSimStep ().NextTime, location.Latitude.ToDegrees (), location.Longitude.ToDegrees (),
                min, max, double3.Unpack (in mass.Offset), new Random ().RandomColor ());
            InputEvents.CreateVehicleBuffer.Add (new InputEvents.CreateVehicleData {
                System = Universe.CurrentSystem,
                Parent = state.Orbit.Parent,
                Id = id,
                Body2Cce = state.Body2Cce,
                BodyRates = state.BodyRates,
                Orbit = state.Orbit,
                Root = tree.Root
            });
            return Operation.Of<Vehicle> (Utils.Waits.Returning (
                Utils.Vehicles.Created (id),
                () => {
                    var vehicle = Utils.Vehicles.Named (id);
                    Universe.FollowInHoveredViewport (vehicle);
                    return new Vehicle (vehicle);
                }));
        }

        // The game's save list, with no public accessor
        static readonly PropertyInfo saves = typeof (GameSaves).GetProperty (
            "Saves", BindingFlags.NonPublic | BindingFlags.Static);

        static GameSave FindSave (string name)
        {
            var collection = (LookupCollection<GameSave>)saves.GetValue (null);
            return collection.TryGet (name, out GameSave save) ? save : null;
        }

        /// <summary>
        /// Whether a save with the given name exists.
        /// </summary>
        /// <param name="name">Name of the save.</param>
        [KRPCProcedure]
        public static bool SaveExists (string name)
        {
            return FindSave (name) != null;
        }

        /// <summary>
        /// Save the game, replacing any save with the same name.
        /// </summary>
        /// <param name="name">Name of the save.</param>
        [KRPCProcedure]
        public static void Save (string name)
        {
            if (UncompressedSave.Make (name) == null)
                throw new InvalidOperationException ("Failed to write save '" + name + "'");
        }

        /// <summary>
        /// Load a save, and return once it has loaded. The game is paused after loading.
        /// </summary>
        /// <param name="name">Name of the save.</param>
        /// <remarks>
        /// Throws an exception if the save does not exist, or was made in a star system that
        /// the running one does not contain.
        /// </remarks>
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static Operation Load (string name)
        {
            var save = FindSave (name);
            if (save == null)
                throw new ArgumentException ("Save '" + name + "' not found");
            // The game loads a save from another system only after switching systems, or
            // restarting
            if (save is UncompressedSave uncompressed && uncompressed.MetaData.Systems.Length > 0) {
                var system = uncompressed.MetaData.Systems[0];
                var plan = SaveSystemSwap.PlanLoad (system);
                if (plan != SaveLoadPlan.Load && plan != SaveLoadPlan.LoadIntoRunning)
                    throw new InvalidOperationException (
                        "Save '" + name + "' was made in star system '" + system + "', which is not the running one");
            }
            return Operation.Of (LoadSave (save));
        }

        static IEnumerable<Step> LoadSave (GameSave save)
        {
            // The load replaces every vehicle, so it runs once the vehicle solver step that
            // follows the server update has been queued
            yield return Step.Update;
            try {
                save.Load ();
            } catch (Exception e) {
                throw new InvalidOperationException ("Failed to load save: " + e.Message);
            }
        }

        /// <summary>
        /// Show a message in the middle of the screen.
        /// </summary>
        /// <param name="text">The message.</param>
        /// <param name="duration">How long to show the message for, in seconds. The game
        /// shows a message for at least 2 seconds.</param>
        /// <param name="warning">Whether to show the message in the warning color.</param>
        [KRPCProcedure]
        public static void ShowMessage (string text, float duration = 5, bool warning = false)
        {
            if (text == null)
                throw new ArgumentNullException (nameof (text));
            if (warning)
                TimedAlert.CreateWarning (text, duration);
            else
                TimedAlert.Create (text, Color.White.AsByte4, duration);
        }

        // The game's screenshot capture and folder, with no public accessors
        static readonly FieldInfo screenshotCapture = typeof (Program).GetField (
            "_screenshotCapture", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly PropertyInfo screenshotsFolder = typeof (ScreenshotCapture).GetProperty (
            "ScreenshotsFolderPath", BindingFlags.NonPublic | BindingFlags.Static);

        // The last chunk of a PNG file, written once the file is complete
        static readonly byte [] pngEnd = { 0, 0, 0, 0, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82 };

        /// <summary>
        /// Save a screenshot, as the screenshot key does, and return once the file is written.
        /// </summary>
        /// <param name="scale">The size of the image, as a multiple of the window size,
        /// from 1 to 8. The game reduces it to fit the graphics memory.</param>
        /// <param name="ui">Whether to include the game's windows. The image is then the size
        /// of the window.</param>
        /// <returns>The path of the PNG file, in the game's screenshots folder.</returns>
        /// <remarks>
        /// Throws an exception in the vehicle editor, or if a screenshot is already being taken.
        /// </remarks>
        [KRPCProcedure]
        public static Operation<string> TakeScreenshot (int scale = 1, bool ui = false)
        {
            if (!(scale >= 1 && scale <= 8))
                throw new ArgumentOutOfRangeException (nameof (scale));
            var capture = (ScreenshotCapture)screenshotCapture.GetValue (Program.Instance)
                ?? throw new InvalidOperationException ("The game is not ready to take a screenshot");
            if (capture.IsActive)
                throw new InvalidOperationException ("A screenshot is already being taken");
            if (Program.EditorFlag)
                throw new InvalidOperationException ("Screenshots are not available in the vehicle editor");
            var folder = (string)screenshotsFolder.GetValue (null);
            // The file name has the time to the second, so a second screenshot within the
            // second replaces the first
            var start = DateTime.Now.AddSeconds (-1);
            capture.Request (scale, ui ? "ui" : string.Empty);
            return Operation.Of<string> (WaitForScreenshot (capture, folder, start));
        }

        static IEnumerable<Step> WaitForScreenshot (ScreenshotCapture capture, string folder, DateTime start)
        {
            var timer = Stopwatch.StartNew ();
            string path;
            while ((path = Screenshot (capture, folder, start)) == null) {
                if (timer.Elapsed.TotalSeconds > 60)
                    throw new InvalidOperationException ("The screenshot was not saved");
                yield return Step.Next;
            }
            yield return Step.Return (path);
        }

        // The path of the screenshot, or null until it is written
        static string Screenshot (ScreenshotCapture capture, string folder, DateTime start)
        {
            // The game writes the file on a worker thread once the capture is done
            if (!capture.IsActive && Directory.Exists (folder)) {
                foreach (var path in Directory.EnumerateFiles (folder, "ksa_*.png")) {
                    if (File.GetLastWriteTime (path) >= start && IsCompletePng (path))
                        return path;
                }
            }
            return null;
        }

        static bool IsCompletePng (string path)
        {
            try {
                using (var file = File.OpenRead (path)) {
                    if (file.Length < pngEnd.Length)
                        return false;
                    file.Seek (-pngEnd.Length, SeekOrigin.End);
                    var end = new byte [pngEnd.Length];
                    return file.Read (end, 0, end.Length) == end.Length && end.SequenceEqual (pngEnd);
                }
            } catch (IOException) {
                return false;
            }
        }

        /// <summary>
        /// The distance from a position to the first part of a vehicle along a ray, in
        /// meters. Infinite if the ray hits no part.
        /// </summary>
        /// <param name="position">The start of the ray, in meters.</param>
        /// <param name="direction">The direction of the ray.</param>
        /// <param name="referenceFrame">The reference frame of the position and direction.</param>
        /// <remarks>
        /// The ray tests the meshes of the parts, as picking a part with the mouse does.
        /// It passes through terrain and kittens on EVA.
        /// </remarks>
        [KRPCProcedure]
        public static double RaycastDistance (
            Tuple<double, double, double> position, Tuple<double, double, double> direction,
            ReferenceFrame referenceFrame)
        {
            Raycast (position, direction, referenceFrame, out var distance);
            return distance;
        }

        /// <summary>
        /// The first part of a vehicle along a ray, or <c>null</c> if the ray hits no part.
        /// </summary>
        /// <param name="position">The start of the ray, in meters.</param>
        /// <param name="direction">The direction of the ray.</param>
        /// <param name="referenceFrame">The reference frame of the position and direction.</param>
        /// <remarks>
        /// The ray tests the meshes of the parts, as picking a part with the mouse does.
        /// It passes through terrain and kittens on EVA.
        /// </remarks>
        [KRPCProcedure (Nullable = true)]
        public static Part RaycastPart (
            Tuple<double, double, double> position, Tuple<double, double, double> direction,
            ReferenceFrame referenceFrame)
        {
            var part = Raycast (position, direction, referenceFrame, out _);
            return part == null ? null : new Part (part);
        }

        static global::KSA.Part Raycast (
            Tuple<double, double, double> position, Tuple<double, double, double> direction,
            ReferenceFrame referenceFrame, out double distance)
        {
            if (ReferenceEquals (referenceFrame, null))
                throw new ArgumentNullException (nameof (referenceFrame));
            var directionEcl = referenceFrame.DirectionToEcl (Vectors.ToVector (direction));
            if (directionEcl.LengthSquared () == 0)
                throw new ArgumentException ("The direction is zero");
            var originEcl = referenceFrame.PositionToEcl (Vectors.ToVector (position));
            // The game tests parts in a frame with ecliptic axes and its origin at the camera.
            // We put that origin at the start of the ray.
            var ray = new Ray (double3.Zero, directionEcl);
            distance = double.PositiveInfinity;
            global::KSA.Part result = null;
            foreach (var vehicle in Utils.Vehicles.All) {
                var tree = vehicle.Parts;
                if (tree == null)
                    continue;
                var parts = tree.Parts;
                var matrix = vehicle.GetMatrixAsmb2Ego (vehicle.GetPositionEcl () - originEcl);
                for (var i = 0; i < parts.Length; i++) {
                    if (parts [i].RayCastEgo (in matrix, ray, out var near, out _, out _, out _, out _, out _, out _, out _) &&
                        near < distance) {
                        distance = near;
                        result = parts [i];
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// Convert a position from one reference frame to another.
        /// </summary>
        /// <param name="position">Position, in meters, in the frame <paramref name="from"/>.</param>
        /// <param name="from">The reference frame the position is in.</param>
        /// <param name="to">The reference frame to convert the position to.</param>
        /// <returns>The position in the frame <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple<double, double, double> TransformPosition (
            Tuple<double, double, double> position, ReferenceFrame from, ReferenceFrame to)
        {
            return Vectors.ToTuple (to.PositionFromEcl (from.PositionToEcl (Vectors.ToVector (position))));
        }

        /// <summary>
        /// Convert a direction from one reference frame to another.
        /// </summary>
        /// <param name="direction">Direction in the frame <paramref name="from"/>.</param>
        /// <param name="from">The reference frame the direction is in.</param>
        /// <param name="to">The reference frame to convert the direction to.</param>
        /// <returns>The direction in the frame <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple<double, double, double> TransformDirection (
            Tuple<double, double, double> direction, ReferenceFrame from, ReferenceFrame to)
        {
            return Vectors.ToTuple (to.DirectionFromEcl (from.DirectionToEcl (Vectors.ToVector (direction))));
        }

        /// <summary>
        /// Convert a rotation from one reference frame to another.
        /// </summary>
        /// <param name="rotation">Rotation in the frame <paramref name="from"/>.</param>
        /// <param name="from">The reference frame the rotation is in.</param>
        /// <param name="to">The reference frame to convert the rotation to.</param>
        /// <returns>The rotation in the frame <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple<double, double, double, double> TransformRotation (
            Tuple<double, double, double, double> rotation, ReferenceFrame from, ReferenceFrame to)
        {
            return Vectors.ToTuple (to.RotationFromEcl (from.RotationToEcl (Vectors.ToRotation (rotation))));
        }

        /// <summary>
        /// Convert a velocity from one reference frame to another. The velocity of a point
        /// depends on its position in a rotating frame, so the position is also needed.
        /// </summary>
        /// <param name="position">Position, in meters, in the frame <paramref name="from"/>.</param>
        /// <param name="velocity">Velocity, in meters per second, in the frame
        /// <paramref name="from"/>.</param>
        /// <param name="from">The reference frame the position and velocity are in.</param>
        /// <param name="to">The reference frame to convert the velocity to.</param>
        /// <returns>The velocity in the frame <paramref name="to"/>.</returns>
        [KRPCProcedure]
        public static Tuple<double, double, double> TransformVelocity (
            Tuple<double, double, double> position, Tuple<double, double, double> velocity,
            ReferenceFrame from, ReferenceFrame to)
        {
            var positionEcl = from.PositionToEcl (Vectors.ToVector (position));
            var velocityEcl = from.VelocityToEcl (positionEcl, Vectors.ToVector (velocity));
            return Vectors.ToTuple (to.VelocityFromEcl (positionEcl, velocityEcl));
        }
    }
}
