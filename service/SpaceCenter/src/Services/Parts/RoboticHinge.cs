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
    /// A robotic hinge. Obtained by calling <see cref="Part.RoboticHinge"/>.
    /// </summary>
    [KRPCClass(Service = "SpaceCenter")]
    public class RoboticHinge : RoboticPositionServo
    {
        static readonly Func<ModuleRoboticServoHinge, BaseAxisField> targetAngleAxisField =
            Accessor.Getter<ModuleRoboticServoHinge, BaseAxisField> ("targetAngleAxisField");

        internal static bool Is(Part part)
        {
            return part.InternalPart.HasModule<ModuleRoboticServoHinge>();
        }

        internal RoboticHinge (Part part)
            : base (part, ModuleRef.ForType<ModuleRoboticServoHinge> (part.InternalPart))
        {
            if (!Is(part))
                throw new ArgumentException("Part is not a robotic hinge");
        }

        ModuleRoboticServoHinge InternalServo {
            get { return (ModuleRoboticServoHinge)InternalModule; }
        }

        /// <summary>
        /// Target angle.
        /// </summary>
        [KRPCProperty]
        public float TargetAngle {
            get { return InternalServo.targetAngle; }
            set { SetAxisField (targetAngleAxisField (InternalServo), value); }
        }

        /// <summary>
        /// Current angle.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public float CurrentAngle
        {
            get
            {
                return InternalServo.modelInitialAngle + InternalServo.CurrentTransformAngle ();
            }
        }

        /// <summary>
        /// The minimum angle the hinge can move to, in degrees.
        /// </summary>
        [KRPCProperty]
        public float MinAngle
        {
            get { return InternalServo.softMinMaxAngles.x; }
            set { InternalServo.SetSoftLimits("targetAngle", new Vector2(value, InternalServo.softMinMaxAngles.y)); }
        }

        /// <summary>
        /// The maximum angle the hinge can move to, in degrees.
        /// </summary>
        [KRPCProperty]
        public float MaxAngle
        {
            get { return InternalServo.softMinMaxAngles.y; }
            set { InternalServo.SetSoftLimits("targetAngle", new Vector2(InternalServo.softMinMaxAngles.x, value)); }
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
            SetAxisField (targetAngleAxisField (InternalServo), InternalServo.modelInitialAngle);
        }
    }
}
