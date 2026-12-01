using System;
using Expansions.Serenity;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using UnityEngine;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// A robotic rotor. Obtained by calling <see cref="Part.RoboticRotor"/>.
    /// </summary>
    [KRPCClass(Service = "SpaceCenter", GameScene = GameScene.Flight)]
    public class RoboticRotor : RoboticServo
    {
        static readonly Func<ModuleRoboticServoRotor, BaseAxisField> rpmLimitAxisField =
            Accessor.Getter<ModuleRoboticServoRotor, BaseAxisField> ("rpmLimitAxisField");

        internal static bool Is(Part part)
        {
            return part.InternalPart.HasModule<ModuleRoboticServoRotor>();
        }

        internal RoboticRotor (Part part)
            : base (part, ModuleRef.ForType<ModuleRoboticServoRotor> (part.InternalPart))
        {
            if (!Is(part))
                throw new ArgumentException("Part is not a robotic rotor");
        }

        ModuleRoboticServoRotor InternalServo {
            get { return (ModuleRoboticServoRotor)InternalModule; }
        }

        /// <summary>
        /// Target RPM.
        /// </summary>
        [KRPCProperty]
        public float TargetRPM
        {
            get { return InternalServo.rpmLimit; }
            set {
                var axisField = rpmLimitAxisField (InternalServo);
                axisField.SetValue(value, axisField.module);
            }
        }

        /// <summary>
        /// Current RPM.
        /// </summary>
        [KRPCProperty]
        public float CurrentRPM
        {
            // servo.currentRPM is only refreshed while the part action window is open, so read the
            // live rate of motion directly (this is the value KSP copies into currentRPM).
            get
            {
                return InternalServo.TransformRateOfMotion ();
            }
        }

        /// <summary>
        /// Whether the rotor direction is inverted.
        /// </summary>
        [KRPCProperty]
        public bool Inverted
        {
            get { return InternalServo.inverted; }
            set { InternalServo.inverted = value; }
        }

        /// <summary>
        /// Torque limit percentage.
        /// </summary>
        [KRPCProperty]
        public float TorqueLimit
        {
            get { return InternalServo.servoMotorLimit; }
            set { InternalServo.Fields["servoMotorLimit"].SetValue((float)value, InternalServo); }
        }

        /// <summary>
        /// The maximum torque the rotor can generate, in kilonewtons.
        /// </summary>
        [KRPCProperty]
        public float MaxTorque
        {
            get { return InternalServo.maxTorque; }
            set { InternalServo.maxTorque = value; }
        }

        /// <summary>
        /// The percentage of braking force applied to the rotor.
        /// </summary>
        [KRPCProperty]
        public float BrakePercentage
        {
            get { return InternalServo.brakePercentage; }
            set { InternalServo.brakePercentage = value; }
        }
    }
}
