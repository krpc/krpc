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
    /// A robotic rotation servo. Obtained by calling <see cref="Part.RoboticRotation"/>.
    /// </summary>
    [KRPCClass(Service = "SpaceCenter")]
    public class RoboticRotation : RoboticPositionServo
    {
        static readonly Func<ModuleRoboticRotationServo, BaseAxisField> targetAngleAxisField =
            Accessor.Getter<ModuleRoboticRotationServo, BaseAxisField> ("targetAngleAxisField");

        internal static bool Is(Part part)
        {
            return part.InternalPart.HasModule<ModuleRoboticRotationServo>();
        }

        internal RoboticRotation (Part part)
            : base (part, ModuleRef.ForType<ModuleRoboticRotationServo> (part.InternalPart))
        {
            if (!Is(part))
                throw new ArgumentException("Part is not a robotic rotation servo");
        }

        ModuleRoboticRotationServo InternalServo {
            get { return (ModuleRoboticRotationServo)InternalModule; }
        }

        /// <summary>
        /// Target angle.
        /// </summary>
        [KRPCProperty]
        public float TargetAngle
        {
            get { return InternalServo.targetAngle; }
            set { SetAxisField (targetAngleAxisField (InternalServo), value); }
        }

        /// <summary>
        /// Current angle.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float CurrentAngle {
            // servo.currentAngle is only refreshed while the part action window is open, so read
            // the live transform angle directly (this is the value KSP copies into currentAngle).
            get
            {
                return InternalServo.CurrentTransformAngle ();
            }
        }

        /// <summary>
        /// The minimum angle the servo can rotate to, in degrees.
        /// </summary>
        [KRPCProperty]
        public float MinAngle
        {
            get { return InternalServo.softMinMaxAngles.x; }
            set { InternalServo.SetSoftLimits("targetAngle", new Vector2(value, InternalServo.softMinMaxAngles.y)); }
        }

        /// <summary>
        /// The maximum angle the servo can rotate to, in degrees.
        /// </summary>
        [KRPCProperty]
        public float MaxAngle
        {
            get { return InternalServo.softMinMaxAngles.y; }
            set { InternalServo.SetSoftLimits("targetAngle", new Vector2(InternalServo.softMinMaxAngles.x, value)); }
        }

        /// <summary>
        /// Whether the servo is allowed to rotate freely through a full revolution,
        /// ignoring the angle limits.
        /// </summary>
        [KRPCProperty]
        public bool AllowFullRotation
        {
            get { return InternalServo.allowFullRotation; }
            set { InternalServo.allowFullRotation = value; }
        }

        /// <inheritdoc />
        protected override float TraverseVelocity {
            get { return InternalServo.traverseVelocity; }
            set { InternalServo.traverseVelocity = value; }
        }

        /// <inheritdoc />
        protected override float DampingPercentage {
            get { return InternalServo.hingeDamping; }
            set { InternalServo.hingeDamping = value; }
        }

        /// <inheritdoc />
        protected override void SetTargetHome ()
        {
            SetAxisField (targetAngleAxisField (InternalServo), InternalServo.launchPosition);
        }
    }
}

