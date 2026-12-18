using System;
using System.Collections.Generic;
using KRPC.KSA.Utils;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;
using KSA.Kfs;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The vehicle's flight computer, which steers the vehicle with its reaction control
    /// thrusters and engine gimbals. Obtained from <see cref="Vehicle.AutoPilot"/>.
    /// </summary>
    /// <remarks>
    /// The auto-pilot points the vehicle in the direction set by <see cref="Mode"/>, once
    /// engaged. It is the game's own flight computer, so the game's flight computer
    /// controls change the same settings. Changing a setting throws an exception while a kFS
    /// program controls the vehicle.
    /// </remarks>
    [KRPCClass (Service = "KSA", GameScene = GameScene.Flight)]
    public class AutoPilot : Equatable<AutoPilot>, IGameObjectState
    {
        // The number of updates Wait lets pass before reading the pointing error. The
        // error is computed by the solver step that follows a server update, so after a
        // change of target the first update reads the error for the previous target
        const int WaitSettleUpdates = 2;

        readonly global::KSA.Vehicle vehicle;

        internal AutoPilot (global::KSA.Vehicle vehicle)
        {
            this.vehicle = vehicle;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (AutoPilot other)
        {
            return !ReferenceEquals (other, null) && ReferenceEquals (vehicle, other.vehicle);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return Vehicles.StateOf (vehicle); }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return vehicle.GetHashCode ();
        }

        // Writes take effect from the next solver step, as the server runs between the
        // previous step's results being applied and the next step being queued
        FlightComputer Computer {
            get { return new Vehicle (vehicle).InternalVehicle.FlightComputer; }
        }

        // The flight computer, to change its settings. A kFS program that controls the
        // vehicle also steers it through these settings
        FlightComputer SteeredComputer {
            get {
                var computer = Computer;
                if (KfsPrototype.Enabled && vehicle.KfsHost?.Computer.UnderKfsControl == true)
                    throw new InvalidOperationException ("A kFS program controls the vehicle");
                ClientControl.Set (vehicle);
                return computer;
            }
        }

        /// <summary>
        /// Engage the auto-pilot.
        /// </summary>
        [KRPCMethod]
        public void Engage ()
        {
            SteeredComputer.AttitudeMode = FlightComputerAttitudeMode.Auto;
        }

        /// <summary>
        /// Disengage the auto-pilot.
        /// </summary>
        [KRPCMethod]
        public void Disengage ()
        {
            SteeredComputer.AttitudeMode = FlightComputerAttitudeMode.Manual;
        }

        /// <summary>
        /// Whether the auto-pilot is engaged.
        /// </summary>
        /// <remarks>
        /// The same setting as <see cref="Control.Stabilization"/>.
        /// </remarks>
        [KRPCProperty]
        public bool Engaged {
            get { return Computer.AttitudeMode == FlightComputerAttitudeMode.Auto; }
        }

        /// <summary>
        /// The direction the auto-pilot points the vehicle in.
        /// </summary>
        /// <remarks>
        /// Setting <see cref="AutoPilotMode.Attitude"/> targets the vehicle's current pitch,
        /// heading and roll. Setting <see cref="AutoPilotMode.Other"/> throws an exception.
        /// </remarks>
        [KRPCProperty]
        public AutoPilotMode Mode {
            get { return GetMode (Computer); }
            set {
                var computer = SteeredComputer;
                switch (value) {
                case AutoPilotMode.Attitude:
                    if (GetMode (computer) != AutoPilotMode.Attitude)
                        SetAttitude (computer, CurrentAttitude ());
                    break;
                case AutoPilotMode.Hold:
                    computer.SetInertialNullRot ();
                    break;
                case AutoPilotMode.Other:
                    throw new ArgumentException ("The mode cannot be set to Other");
                default:
                    computer.AttitudeTrackTarget = ToTrackTarget (value);
                    break;
                }
            }
        }

        /// <summary>
        /// The target pitch, in degrees, between -90° and +90°.
        /// </summary>
        /// <remarks>
        /// Setting it sets <see cref="Mode"/> to <see cref="AutoPilotMode.Attitude"/>.
        /// Returns NaN in any other mode.
        /// </remarks>
        [KRPCProperty]
        public float TargetPitch {
            get { return (float)TargetAngle (1); }
            set {
                CheckPitch (value);
                SetTargetAngle (1, value);
            }
        }

        /// <summary>
        /// The target heading, in degrees, between 0° and 360°.
        /// </summary>
        /// <remarks>
        /// Setting it sets <see cref="Mode"/> to <see cref="AutoPilotMode.Attitude"/>.
        /// Returns NaN in any other mode.
        /// </remarks>
        [KRPCProperty]
        public float TargetHeading {
            get {
                if (GetMode (Computer) != AutoPilotMode.Attitude)
                    return (float)double.NaN;
                return (float)Flight.YawToHeading (Computer.CustomAttitudeTarget.Z);
            }
            set {
                CheckFinite (value);
                var computer = SteeredComputer;
                var target = GetMode (computer) == AutoPilotMode.Attitude
                    ? computer.CustomAttitudeTarget : CurrentAttitude ();
                target.Z = Flight.HeadingToYaw (value);
                SetAttitude (computer, target);
            }
        }

        /// <summary>
        /// The target roll, in degrees. NaN when the auto-pilot does not control roll.
        /// </summary>
        /// <remarks>
        /// Setting a number sets <see cref="Mode"/> to <see cref="AutoPilotMode.Attitude"/>.
        /// Setting NaN leaves roll free, in every mode. Returns NaN in modes other than
        /// <see cref="AutoPilotMode.Attitude"/>.
        /// </remarks>
        [KRPCProperty]
        public float TargetRoll {
            get {
                if (Computer.RollMode == FlightComputerRollMode.Decoupled)
                    return (float)double.NaN;
                return (float)TargetAngle (0);
            }
            set {
                if (double.IsNaN (value)) {
                    SteeredComputer.RollMode = FlightComputerRollMode.Decoupled;
                    return;
                }
                SetTargetAngle (0, value);
                SteeredComputer.RollMode = FlightComputerRollMode.Up;
            }
        }

        /// <summary>
        /// Set the target pitch and heading, and the mode to
        /// <see cref="AutoPilotMode.Attitude"/>.
        /// </summary>
        /// <param name="pitch">Target pitch, in degrees, between -90° and +90°.</param>
        /// <param name="heading">Target heading, in degrees, between 0° and 360°.</param>
        [KRPCMethod]
        public void TargetPitchAndHeading (float pitch, float heading)
        {
            CheckPitch (pitch);
            CheckFinite (heading);
            var computer = SteeredComputer;
            var target = GetMode (computer) == AutoPilotMode.Attitude
                ? computer.CustomAttitudeTarget : CurrentAttitude ();
            target.Y = DegreesToRadians (pitch);
            target.Z = Flight.HeadingToYaw (heading);
            SetAttitude (computer, target);
        }

        /// <summary>
        /// Whether the flight computer executes the next burn in
        /// <see cref="Vehicle.Burns"/>. It points the vehicle along the burn, fires the
        /// engines at <see cref="Burn.IgnitionTime"/>, and stops once the burn is complete.
        /// </summary>
        /// <remarks>
        /// The flight computer clears it when the burn completes, and removes the burn if
        /// another follows it. The engines fire only at normal speed, so warp to shortly before
        /// the burn with <see cref="KSA.WarpTo"/>. Setting it with no burn planned throws an
        /// exception.
        /// </remarks>
        [KRPCProperty]
        public bool AutoBurn {
            get { return Computer.BurnMode == FlightComputerBurnMode.Auto; }
            set {
                var computer = SteeredComputer;
                if (value && computer.Burn == null)
                    throw new InvalidOperationException ("The vehicle has no burn planned");
                computer.BurnMode = value ? FlightComputerBurnMode.Auto : FlightComputerBurnMode.Manual;
            }
        }

        /// <summary>
        /// Point the vehicle in a direction, and set the mode to
        /// <see cref="AutoPilotMode.Attitude"/>. Sets <see cref="TargetPitch"/> and
        /// <see cref="TargetHeading"/> to the direction at the time of the call, so the target
        /// stays fixed relative to the surface.
        /// </summary>
        /// <param name="direction">The direction to point in.</param>
        /// <param name="referenceFrame">The reference frame of the direction.</param>
        [KRPCMethod]
        public void TargetDirection (Tuple<double, double, double> direction, ReferenceFrame referenceFrame)
        {
            var v = new Vehicle (vehicle).InternalVehicle;
            var surface = new ReferenceFrame (ReferenceFrame.Kind.VehicleSurface, v);
            var enu = surface.DirectionFromEcl (referenceFrame.DirectionToEcl (Vectors.ToVector (direction)));
            var length = enu.Length ();
            if (!(length > 0) || !double.IsFinite (length))
                throw new ArgumentException ("The direction is not a finite, non-zero vector");
            enu /= length;
            var pitch = Math.Asin (Math.Clamp (enu.Z, -1d, 1d)) * (180d / Math.PI);
            var heading = Math.Atan2 (enu.X, enu.Y) * (180d / Math.PI);
            TargetPitchAndHeading ((float)pitch, (float)(heading < 0 ? heading + 360 : heading));
        }

        /// <summary>
        /// The angle between the direction the vehicle points in and the target direction,
        /// in degrees. NaN when the auto-pilot is not engaged.
        /// </summary>
        [KRPCProperty]
        public float Error {
            get {
                var computer = Computer;
                if (computer.AttitudeMode != FlightComputerAttitudeMode.Auto)
                    return (float)double.NaN;
                var errors = computer.ErrorAngles;
                return (float)RadiansToDegrees (Math.Sqrt (errors.Y * errors.Y + errors.Z * errors.Z));
            }
        }

        /// <summary>
        /// The angle between the vehicle's roll and the target roll, in degrees.
        /// NaN when the auto-pilot is not engaged.
        /// </summary>
        [KRPCProperty]
        public float RollError {
            get {
                var computer = Computer;
                if (computer.AttitudeMode != FlightComputerAttitudeMode.Auto)
                    return (float)double.NaN;
                return (float)RadiansToDegrees (Math.Abs (computer.ErrorAngles.X));
            }
        }

        /// <summary>
        /// Wait until the vehicle points in the target direction, and has the target roll
        /// if it has one. Returns when the errors are within twice the flight computer's
        /// angle deadband, which defaults to 1°.
        /// Throws an exception if the auto-pilot is not engaged.
        /// </summary>
        [KRPCMethod]
        public Operation Wait ()
        {
            return Operation.Of (WaitForTarget ());
        }

        IEnumerable<Step> WaitForTarget ()
        {
            for (var updates = WaitSettleUpdates; !OnTarget (updates); updates = Math.Max (0, updates - 1))
                yield return Step.Next;
        }

        bool OnTarget (int updates)
        {
            var computer = Computer;
            if (computer.AttitudeMode != FlightComputerAttitudeMode.Auto)
                throw new InvalidOperationException ("The auto-pilot is not engaged");
            var tolerance = RadiansToDegrees (2 * computer.AngleDeadband);
            var rollDone = computer.RollMode == FlightComputerRollMode.Decoupled || RollError <= tolerance;
            return updates == 0 && Error <= tolerance && rollDone;
        }

        static AutoPilotMode GetMode (FlightComputer computer)
        {
            switch (computer.AttitudeTrackTarget) {
            case FlightComputerAttitudeTrackTarget.Custom:
                return computer.AttitudeFrame == VehicleReferenceFrame.EnuBody
                    ? AutoPilotMode.Attitude : AutoPilotMode.Other;
            case FlightComputerAttitudeTrackTarget.None:
                return AutoPilotMode.Hold;
            case FlightComputerAttitudeTrackTarget.Prograde:
                return AutoPilotMode.Prograde;
            case FlightComputerAttitudeTrackTarget.Retrograde:
                return AutoPilotMode.Retrograde;
            case FlightComputerAttitudeTrackTarget.Normal:
                return AutoPilotMode.Normal;
            case FlightComputerAttitudeTrackTarget.AntiNormal:
                return AutoPilotMode.AntiNormal;
            case FlightComputerAttitudeTrackTarget.RadialOut:
                return AutoPilotMode.RadialOut;
            case FlightComputerAttitudeTrackTarget.RadialIn:
                return AutoPilotMode.RadialIn;
            case FlightComputerAttitudeTrackTarget.Forward:
                return AutoPilotMode.SurfacePrograde;
            case FlightComputerAttitudeTrackTarget.Backward:
                return AutoPilotMode.SurfaceRetrograde;
            default:
                return AutoPilotMode.Other;
            }
        }

        static FlightComputerAttitudeTrackTarget ToTrackTarget (AutoPilotMode mode)
        {
            switch (mode) {
            case AutoPilotMode.Prograde:
                return FlightComputerAttitudeTrackTarget.Prograde;
            case AutoPilotMode.Retrograde:
                return FlightComputerAttitudeTrackTarget.Retrograde;
            case AutoPilotMode.Normal:
                return FlightComputerAttitudeTrackTarget.Normal;
            case AutoPilotMode.AntiNormal:
                return FlightComputerAttitudeTrackTarget.AntiNormal;
            case AutoPilotMode.RadialOut:
                return FlightComputerAttitudeTrackTarget.RadialOut;
            case AutoPilotMode.RadialIn:
                return FlightComputerAttitudeTrackTarget.RadialIn;
            case AutoPilotMode.SurfacePrograde:
                return FlightComputerAttitudeTrackTarget.Forward;
            case AutoPilotMode.SurfaceRetrograde:
                return FlightComputerAttitudeTrackTarget.Backward;
            default:
                throw new ArgumentOutOfRangeException (nameof (mode));
            }
        }

        // The custom attitude target is (roll, pitch, yaw) in radians, in the game's attitude
        // frame. This is the convention of Flight.AttitudeOf
        static void SetAttitude (FlightComputer computer, Brutal.Numerics.double3 target)
        {
            computer.AttitudeFrame = VehicleReferenceFrame.EnuBody;
            computer.AttitudeTrackTarget = FlightComputerAttitudeTrackTarget.Custom;
            computer.CustomAttitudeTarget = target;
        }

        Brutal.Numerics.double3 CurrentAttitude ()
        {
            var attitude = Flight.AttitudeOf (new Vehicle (vehicle).InternalVehicle);
            if (double.IsNaN (attitude.X))
                throw new InvalidOperationException ("The vehicle has no attitude relative to the surface");
            return attitude;
        }

        double TargetAngle (int axis)
        {
            var computer = Computer;
            if (GetMode (computer) != AutoPilotMode.Attitude)
                return double.NaN;
            var target = computer.CustomAttitudeTarget;
            return RadiansToDegrees (axis == 0 ? target.X : axis == 1 ? target.Y : target.Z);
        }

        void SetTargetAngle (int axis, double degrees)
        {
            CheckFinite (degrees);
            var computer = SteeredComputer;
            var target = GetMode (computer) == AutoPilotMode.Attitude
                ? computer.CustomAttitudeTarget : CurrentAttitude ();
            var radians = DegreesToRadians (degrees);
            if (axis == 0)
                target.X = radians;
            else if (axis == 1)
                target.Y = radians;
            else
                target.Z = radians;
            SetAttitude (computer, target);
        }

        static void CheckPitch (double degrees)
        {
            if (!(Math.Abs (degrees) <= 90))
                throw new ArgumentOutOfRangeException (nameof (degrees), "The pitch is not between -90 and +90 degrees");
        }

        static void CheckFinite (double degrees)
        {
            if (!double.IsFinite (degrees))
                throw new ArgumentException ("The angle is not a finite number");
        }

        static double DegreesToRadians (double degrees)
        {
            return degrees * (Math.PI / 180d);
        }

        static double RadiansToDegrees (double radians)
        {
            return radians * (180d / Math.PI);
        }
    }
}
