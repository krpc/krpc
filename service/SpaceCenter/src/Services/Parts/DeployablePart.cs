using System;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The base class of antennas, landing legs, radiators, solar panels and wheels.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public abstract class DeployablePart : Equatable<DeployablePart>
    {
        // Extend and Retract also move the symmetry counterparts in the editor, and in flight
        // for a module that sets eventsInSymmwtryAlways. An antenna's Extend checks the
        // pressure first, so flight keeps them
        static readonly Action<ModuleDeployablePart> doExtend =
            Accessor.Method<Action<ModuleDeployablePart>> (typeof (ModuleDeployablePart), "DoExtend");
        static readonly Action<ModuleDeployablePart> doRetract =
            Accessor.Method<Action<ModuleDeployablePart>> (typeof (ModuleDeployablePart), "DoRetract");

        /// <summary>
        /// Create a deployable part.
        /// </summary>
        protected DeployablePart (Part part)
        {
            Part = part;
        }

        /// <summary>
        /// Whether the part's module can deploy and retract.
        /// </summary>
        protected abstract bool CanDeploy { get; }

        /// <summary>
        /// The state of the part's deployment.
        /// </summary>
        protected abstract DeployableState DeploymentState { get; }

        /// <summary>
        /// Deploy or retract the part, which can deploy.
        /// </summary>
        protected abstract void Deploy (bool value);

        /// <summary>
        /// Deploy or retract a stock deployable module, on this part alone in the editor.
        /// </summary>
        protected static void DeployModule (ModuleDeployablePart module, bool value)
        {
            if (HighLogic.LoadedSceneIsEditor)
                (value ? doExtend : doRetract) (module);
            else if (value)
                module.Extend ();
            else
                module.Retract ();
        }

        /// <summary>
        /// The part object for this deployable part.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public Part Part { get; private set; }

        /// <summary>
        /// The current state of the part.
        /// </summary>
        /// <remarks>
        /// A part that is not deployable is <see cref="DeployableState.Deployed" /> unless it is
        /// broken.
        /// </remarks>
        [KRPCProperty]
        public DeployableState State {
            get { return DeploymentState; }
        }

        /// <summary>
        /// Whether the part is deployable.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight | GameScene.Editor)]
        public bool Deployable {
            get { return CanDeploy; }
        }

        /// <summary>
        /// Whether the part is fully deployed.
        /// </summary>
        /// <remarks>
        /// A part that is not deployable is deployed unless it is broken.
        /// Throws <see cref="InvalidOperationException"/> if set on a part that is not deployable.
        /// </remarks>
        [KRPCProperty]
        public bool Deployed {
            get { return State == DeployableState.Deployed; }
            set {
                if (!Deployable)
                    throw new InvalidOperationException ("The part is not deployable");
                Deploy (value);
            }
        }
    }
}
