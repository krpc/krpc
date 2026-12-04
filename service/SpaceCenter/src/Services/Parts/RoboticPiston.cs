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
    /// A robotic piston part. Obtained by calling <see cref="Part.RoboticPiston"/>.
    /// </summary>
    [KRPCClass(Service = "SpaceCenter", GameScene = GameScene.Flight)]
    public class RoboticPiston : RoboticPositionServo
    {
        static readonly Func<ModuleRoboticServoPiston, BaseAxisField> targetExtensionAxisField =
            Accessor.Getter<ModuleRoboticServoPiston, BaseAxisField> ("targetExtensionAxisField");

        internal static bool Is(Part part)
        {
            return part.InternalPart.HasModule<ModuleRoboticServoPiston>();
        }

        internal RoboticPiston (Part part)
            : base (part, ModuleRef.ForType<ModuleRoboticServoPiston> (part.InternalPart))
        {
            if (!Is(part))
                throw new ArgumentException("Part is not a robotic piston");
        }

        ModuleRoboticServoPiston InternalServo {
            get { return (ModuleRoboticServoPiston)InternalModule; }
        }

        /// <summary>
        /// Target extension of the piston.
        /// </summary>
        [KRPCProperty]
        public float TargetExtension
        {
            get { return InternalServo.targetExtension; }
            set { SetExtension(value); }
        }

        /// <summary>
        /// Current extension of the piston.
        /// </summary>
        [KRPCProperty]
        public float CurrentExtension
        {
            get { return InternalServo.currentExtension; }
        }

        /// <summary>
        /// The minimum extension of the piston, in meters.
        /// </summary>
        [KRPCProperty]
        public float MinExtension
        {
            get { return InternalServo.softMinMaxExtension.x; }
            set { InternalServo.SetSoftLimits("targetExtension", new Vector2(value, InternalServo.softMinMaxExtension.y)); }
        }

        /// <summary>
        /// The maximum extension of the piston, in meters.
        /// </summary>
        [KRPCProperty]
        public float MaxExtension
        {
            get { return InternalServo.softMinMaxExtension.y; }
            set { InternalServo.SetSoftLimits("targetExtension", new Vector2(InternalServo.softMinMaxExtension.x, value)); }
        }

        /// <inheritdoc />
        protected override float TraverseVelocity {
            get { return InternalServo.traverseVelocity; }
            set { InternalServo.traverseVelocity = value; }
        }

        /// <inheritdoc />
        protected override float DampingPercentage {
            get { return InternalServo.pistonDamping; }
            set { InternalServo.pistonDamping = value; }
        }

        /// <inheritdoc />
        protected override void SetTargetHome ()
        {
            SetExtension (InternalServo.launchPosition);
        }

        void SetExtension (float value)
        {
            var field = targetExtensionAxisField (InternalServo);
            field.SetValue (value, field.module);
        }
    }
}
