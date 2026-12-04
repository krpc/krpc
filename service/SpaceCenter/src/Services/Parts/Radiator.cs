using System;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// A radiator. Obtained by calling <see cref="Part.Radiator"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter", GameScene = GameScene.Flight)]
    public class Radiator : DeployablePart, IGameObjectState
    {
        ModuleRef activeRadiatorRef;
        ModuleRef deployableRadiatorRef;

        internal static bool Is (Part part)
        {
            var internalPart = part.InternalPart;
            return
            internalPart.HasModule<ModuleActiveRadiator> () ||
            internalPart.HasModule<ModuleDeployableRadiator> ();
        }

        internal Radiator (Part part) : base (part)
        {
            var internalPart = part.InternalPart;
            activeRadiatorRef = ModuleRef.ForType<ModuleActiveRadiator> (internalPart);
            deployableRadiatorRef = ModuleRef.ForType<ModuleDeployableRadiator> (internalPart);
            if (activeRadiatorRef.Find (internalPart) == null &&
                deployableRadiatorRef.Find (internalPart) == null)
                throw new ArgumentException ("Part is not a radiator");
        }

        ModuleActiveRadiator InternalActiveRadiator {
            get { return (ModuleActiveRadiator)activeRadiatorRef.Find (Part.InternalPart); }
        }

        ModuleDeployableRadiator InternalDeployableRadiator {
            get { return (ModuleDeployableRadiator)deployableRadiatorRef.Find (Part.InternalPart); }
        }

        /// <summary>
        /// The state of the radiator. A part carries an active radiator module, a
        /// deployable one, or both, and either is enough, so the radiator takes the more
        /// alive of their states.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return activeRadiatorRef.StateOn (Part).MostAlive (deployableRadiatorRef.StateOn (Part)); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (DeployablePart other)
        {
            var radiator = other as Radiator;
            return
            !ReferenceEquals (radiator, null) &&
            Part == radiator.Part &&
            activeRadiatorRef == radiator.activeRadiatorRef &&
            deployableRadiatorRef == radiator.deployableRadiatorRef;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Part).And (activeRadiatorRef).And (deployableRadiatorRef);
        }

        /// <inheritdoc />
        protected override bool CanDeploy {
            get { return InternalDeployableRadiator != null; }
        }

        /// <inheritdoc />
        protected override DeployableState DeploymentState {
            get {
                if (!CanDeploy)
                    return DeployableState.Deployed;
                return InternalDeployableRadiator.deployState.ToDeployableState ();
            }
        }

        /// <inheritdoc />
        protected override void Deploy (bool value)
        {
            if (value)
                InternalDeployableRadiator.Extend ();
            else
                InternalDeployableRadiator.Retract ();
        }
    }
}
