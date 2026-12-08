using System;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// A wheel. Includes landing gear and rover wheels.
    /// Obtained by calling <see cref="Part.Wheel"/>.
    /// Can be used to control the motors, steering and deployment of wheels, among other things.
    /// </summary>
    [KRPCClass(Service = "SpaceCenter")]
    public class Wheel : Undercarriage
    {
        ModuleRef brakesRef;
        ModuleRef motorRef;
        ModuleRef steeringRef;

        internal static bool Is(Part part)
        {
            var internalPart = part.InternalPart;
            return internalPart.HasModule<ModuleWheelBase>() &&
                   internalPart.Module<ModuleWheelBase>().wheelType != WheelType.LEG;
        }

        internal Wheel(Part part) : base (part)
        {
            if (!Is(part))
                throw new ArgumentException("Part is not a wheel");
            var internalPart = part.InternalPart;
            brakesRef = ModuleRef.ForType<ModuleWheels.ModuleWheelBrakes> (internalPart);
            motorRef = ModuleRef.ForType<ModuleWheels.ModuleWheelMotor> (internalPart);
            steeringRef = ModuleRef.ForType<ModuleWheels.ModuleWheelSteering> (internalPart);
        }

        ModuleWheels.ModuleWheelBrakes InternalBrakes {
            get { return (ModuleWheels.ModuleWheelBrakes)brakesRef.Find (Part.InternalPart); }
        }

        ModuleWheels.ModuleWheelMotor InternalMotor {
            get { return (ModuleWheels.ModuleWheelMotor)motorRef.Find (Part.InternalPart); }
        }

        ModuleWheels.ModuleWheelSteering InternalSteering {
            get { return (ModuleWheels.ModuleWheelSteering)steeringRef.Find (Part.InternalPart); }
        }

        void CheckBrakes()
        {
            if (InternalBrakes == null)
                throw new InvalidOperationException("Wheel does not have brakes");
        }

        void CheckMotor()
        {
            if (InternalMotor == null)
                throw new InvalidOperationException("Wheel is not powered");
        }

        void CheckSteering()
        {
            if (InternalSteering == null)
                throw new InvalidOperationException("Wheel is not steerable");
        }

        /// <summary>
        /// Radius of the wheel, in meters.
        /// </summary>
        [KRPCProperty]
        public float Radius {
            get { return InternalWheel.radius; }
        }

        /// <summary>
        /// Whether the wheel has brakes.
        /// </summary>
        [KRPCProperty]
        public bool HasBrakes {
            get { return InternalBrakes != null; }
        }

        /// <summary>
        /// The braking force, as a percentage of maximum, when the brakes are applied.
        /// </summary>
        [KRPCProperty]
        public float Brakes {
            get {
                CheckBrakes();
                return InternalBrakes.brakeTweakable;
            }
            set {
                CheckBrakes();
                InternalBrakes.brakeTweakable = value;
            }
        }

        /// <summary>
        /// Whether automatic friction control is enabled.
        /// </summary>
        [KRPCProperty]
        public bool AutoFrictionControl {
            get { return InternalWheel.autoFriction; }
            set { InternalWheel.autoFriction = value; }
        }

        /// <summary>
        /// Manual friction control value. Only has an effect if automatic friction control is disabled.
        /// A value between 0 and 5 inclusive.
        /// </summary>
        [KRPCProperty]
        public float ManualFrictionControl {
            get { return InternalWheel.frictionMultiplier; }
            set { InternalWheel.frictionMultiplier = value.Clamp(0, 5); }
        }

        /// <summary>
        /// Whether the wheel is powered by a motor.
        /// </summary>
        [KRPCProperty]
        public bool Powered {
            get { return InternalMotor != null; }
        }

        /// <summary>
        /// Whether the motor is enabled.
        /// </summary>
        [KRPCProperty]
        public bool MotorEnabled {
            get {
                CheckMotor();
                return InternalMotor.motorEnabled;
            }
            set {
                CheckMotor();
                InternalMotor.motorEnabled = value;
            }
        }

        /// <summary>
        /// Whether the direction of the motor is inverted.
        /// </summary>
        [KRPCProperty]
        public bool MotorInverted {
            get {
                CheckMotor();
                return InternalMotor.motorInverted;
            }
            set {
                CheckMotor();
                InternalMotor.motorInverted = value;
            }
        }

        /// <summary>
        /// Whether the direction of the motor is inverted.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public MotorState MotorState {
            get {
                CheckMotor();
                return InternalMotor.state.ToMotorState();
            }
        }

        /// <summary>
        /// The output of the motor. This is the torque currently being generated, in
        /// <unit>N.m</unit>.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float MotorOutput {
            get {
                CheckMotor();
                return InternalMotor.driveOutput;
            }
        }

        /// <summary>
        /// Whether automatic traction control is enabled.
        /// A wheel only has traction control if it is powered.
        /// </summary>
        [KRPCProperty]
        public bool TractionControlEnabled {
            get {
                CheckMotor();
                return InternalMotor.autoTorque;
            }
            set {
                CheckMotor();
                InternalMotor.autoTorque = value;
            }
        }

        /// <summary>
        /// Setting for the traction control.
        /// Only takes effect if the wheel has automatic traction control enabled.
        /// A value between 0 and 5 inclusive.
        /// </summary>
        [KRPCProperty]
        public float TractionControl {
            get {
                CheckMotor();
                return InternalMotor.tractionControlScale;
            }
            set {
                CheckMotor();
                InternalMotor.tractionControlScale = value.Clamp(0, 5);
            }
        }

        /// <summary>
        /// Manual setting for the motor limiter.
        /// Only takes effect if the wheel has automatic traction control disabled.
        /// A value between 0 and 100 inclusive.
        /// </summary>
        [KRPCProperty]
        public float DriveLimiter {
            get {
                CheckMotor();
                return InternalMotor.driveLimiter;
            }
            set {
                CheckMotor();
                InternalMotor.driveLimiter = value.Clamp(0, 100);
            }
        }

        /// <summary>
        /// Whether the wheel has steering.
        /// </summary>
        [KRPCProperty]
        public bool Steerable {
            get { return InternalSteering != null; }
        }

        /// <summary>
        /// Whether the wheel steering is enabled.
        /// </summary>
        [KRPCProperty]
        public bool SteeringEnabled {
            get {
                CheckSteering();
                return InternalSteering.steeringEnabled;
            }
            set {
                CheckSteering();
                InternalSteering.steeringEnabled = value;
            }
        }

        /// <summary>
        /// Whether the wheel steering is inverted.
        /// </summary>
        [KRPCProperty]
        public bool SteeringInverted {
            get {
                CheckSteering();
                return InternalSteering.steeringInvert;
            }
            set {
                CheckSteering();
                InternalSteering.steeringInvert = value;
            }
        }

        /// <summary>
        /// Whether the steering angle is automatically limited based on the vessel's speed,
        /// reducing the maximum angle as the vessel moves faster. See also
        /// <see cref="SteeringAngleLimit" />.
        /// </summary>
        [KRPCProperty]
        public bool SteeringAngleAuto {
            get {
                CheckSteering();
                return InternalSteering.autoSteeringAdjust;
            }
            set {
                CheckSteering();
                InternalSteering.autoSteeringAdjust = value;
            }
        }

        /// <summary>
        /// The steering angle limit.
        /// </summary>
        [KRPCProperty]
        public float SteeringAngleLimit
        {
            get
            {
                CheckSteering();
                return InternalSteering.angleTweakable;
            }
            set
            {
                CheckSteering();
                InternalSteering.angleTweakable = value;
            }
        }

        /// <summary>
        /// Steering response time.
        /// </summary>
        [KRPCProperty]
        public float SteeringResponseTime
        {
            get
            {
                CheckSteering();
                return InternalSteering.responseTweakable;
            }
            set
            {
                CheckSteering();
                InternalSteering.responseTweakable = value;
            }
        }

        /// <summary>
        /// Whether the wheel is broken.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Broken {
            get { return InternalDamage != null && InternalDamage.isDamaged; }
        }

        /// <summary>
        /// Whether the wheel is repairable.
        /// </summary>
        [KRPCProperty]
        public bool Repairable {
            get { return InternalDamage != null && InternalDamage.isRepairable; }
        }

        /// <summary>
        /// Current stress on the wheel.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float Stress {
            get {
                return CheckedDamage.totalStress;
            }
        }

        /// <summary>
        /// Stress tolerance of the wheel.
        /// </summary>
        [KRPCProperty]
        public float StressTolerance {
            get {
                return CheckedDamage.stressTolerance;
            }
        }

        /// <summary>
        /// Current stress on the wheel as a percentage of its stress tolerance.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float StressPercentage {
            get {
                return CheckedDamage.stressPercent;
            }
        }

        /// <summary>
        /// Current deflection of the wheel.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float Deflection {
            get {
                return CheckedDamage.currentDeflection;
            }
        }

        /// <summary>
        /// Current slip of the wheel.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float Slip {
            get {
                return CheckedDamage.currentSlip;
            }
        }
    }
}
