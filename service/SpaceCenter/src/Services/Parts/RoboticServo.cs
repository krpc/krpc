using Expansions.Serenity;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The base class of robotic hinges, pistons, rotation servos and rotors.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter", GameScene = GameScene.Flight)]
    public abstract class RoboticServo : Equatable<RoboticServo>, IGameObjectState
    {
        ModuleRef servoRef;

        /// <summary>
        /// Create a servo for a module of the part.
        /// </summary>
        protected RoboticServo (Part part, ModuleRef servoRef)
        {
            Part = part;
            this.servoRef = servoRef;
        }

        /// <summary>
        /// The servo's part module.
        /// </summary>
        protected PartModule InternalModule {
            get { return servoRef.Get (Part.InternalPart); }
        }

        BaseServo InternalBaseServo {
            get { return (BaseServo)InternalModule; }
        }

        /// <summary>
        /// Set an axis field of the servo through the field, which runs its change handler.
        /// </summary>
        protected static void SetAxisField (BaseAxisField field, float value)
        {
            field.SetValue (value, field.module);
        }

        /// <summary>
        /// The state of the part carrying the servo, or destroyed once that part
        /// loses the module.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return servoRef.StateOn (Part); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (RoboticServo other)
        {
            return !ReferenceEquals (other, null) && Part == other.Part && servoRef == other.servoRef;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Part).And (servoRef);
        }

        /// <summary>
        /// The part object for this servo.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public Part Part { get; private set; }

        /// <summary>
        /// Whether the servo is locked.
        /// </summary>
        [KRPCProperty]
        public bool Locked {
            get { return InternalBaseServo.servoIsLocked; }
            set {
                if (value)
                    InternalBaseServo.EngageServoLock ();
                else
                    InternalBaseServo.DisengageServoLock ();
            }
        }

        /// <summary>
        /// Whether the motor is engaged.
        /// </summary>
        [KRPCProperty]
        public bool MotorEngaged {
            get { return InternalBaseServo.servoMotorIsEngaged; }
            set {
                if (value)
                    InternalBaseServo.EngageMotor ();
                else
                    InternalBaseServo.DisengageMotor ();
            }
        }

        /// <summary>
        /// Whether the servo is currently moving.
        /// </summary>
        [KRPCProperty]
        public bool IsMoving {
            get { return InternalBaseServo.IsMoving (); }
        }
    }
}
