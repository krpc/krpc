using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The base class of robotic hinges, pistons and rotation servos, which move to a target
    /// position.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public abstract class RoboticPositionServo : RoboticServo
    {
        /// <summary>
        /// Create a servo for a module of the part.
        /// </summary>
        protected RoboticPositionServo (Part part, ModuleRef servoRef)
            : base (part, servoRef)
        {
        }

        /// <summary>
        /// The module's traverse velocity.
        /// </summary>
        protected abstract float TraverseVelocity { get; set; }

        /// <summary>
        /// The module's damping percentage.
        /// </summary>
        protected abstract float DampingPercentage { get; set; }

        /// <summary>
        /// Set the module's target to its home position.
        /// </summary>
        protected abstract void SetTargetHome ();

        /// <summary>
        /// Target movement rate, in <unit>\degree/s</unit> for a hinge or rotation servo and
        /// <unit>m/s</unit> for a piston.
        /// </summary>
        [KRPCProperty]
        public float Rate {
            get { return TraverseVelocity; }
            set { TraverseVelocity = value; }
        }

        /// <summary>
        /// The damping, as a percentage.
        /// </summary>
        [KRPCProperty]
        public float Damping {
            get { return DampingPercentage; }
            set { DampingPercentage = value; }
        }

        /// <summary>
        /// Move the servo to its built position.
        /// </summary>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public void MoveHome ()
        {
            SetTargetHome ();
        }
    }
}
