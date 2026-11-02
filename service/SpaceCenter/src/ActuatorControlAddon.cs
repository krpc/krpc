using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Expansions.Missions.Adjusters;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using UnityEngine;

namespace KRPC.SpaceCenter
{
    /// <summary>
    /// Addon that controls individual actuators: engine gimbals, RCS and aero control
    /// surfaces.  It holds the override state for each actuator, keyed by the
    /// underlying part module, and is responsible for its lifecycle: overrides are
    /// dropped when the controlling client disconnects, when the part is destroyed, and
    /// when the scene changes.
    /// </summary>
    /// <remarks>
    /// Gimbals and RCS are overridden using KSP's own part-module "adjuster" mechanism,
    /// which the module invokes mid-update to transform its control input just before
    /// it is applied. The public entry point for installing an adjuster
    /// (PartModule.AddPartModuleAdjuster) is gated behind the Making History expansion,
    /// so instead the adjuster is added directly to the module's (private)
    /// adjusterCache by reflection - the module's apply path iterates that list with no
    /// such gate.
    /// </remarks>
    [KSPAddon (KSPAddon.Startup.Flight, false)]
    public sealed class ActuatorControlAddon : ClientCleanupAddon
    {
        /// <summary>
        /// Overrides a gimbal's actuation. ModuleGimbal calls this mid-FixedUpdate,
        /// after populating the pitch/roll/yaw actuation from the cooked control input
        /// and before running its own kinematics, so returning the stored command
        /// overrides it cleanly. The module applies its axis toggles before this call,
        /// so the command is masked by them here.
        /// </summary>
        sealed class GimbalAdjuster : AdjusterGimbalBase
        {
            // KSP's Missions system reflects over every Adjuster subclass at load and
            // instantiates it, so both base constructors must be present.
            public GimbalAdjuster () { }
            public GimbalAdjuster (Expansions.Missions.MENode node) : base (node) { }

            public ModuleGimbal Module;
            public Vector3 Setting = Vector3.zero;

            public override Vector3 ApplyControlAdjustment (Vector3 control)
            {
                return GimbalActuationInput (Module, Setting);
            }
        }

        /// <summary>
        /// Overrides an RCS block's rotation and translation demand. ModuleRCS calls
        /// these mid-Update, after rotating the cooked control input into world space
        /// and before it is used to allocate thrust across the thrusters. The command
        /// is stored in the vessel's control axes, so it is rotated into world space
        /// here to match. The module applies its axis toggles before this call, so the
        /// command is masked by them here.
        /// </summary>
        sealed class RCSAdjuster : AdjusterRCSBase
        {
            public RCSAdjuster () { }
            public RCSAdjuster (Expansions.Missions.MENode node) : base (node) { }

            public ModuleRCS Module;
            public Vector3 Rotation = Vector3.zero;
            public Vector3 Linear = Vector3.zero;

            Quaternion ToWorld ()
            {
                return Module != null && Module.vessel != null && Module.vessel.ReferenceTransform != null
                    ? Module.vessel.ReferenceTransform.rotation : Quaternion.identity;
            }

            public override Vector3 ApplyInputRotationAdjustment (Vector3 inputRotation)
            {
                return ToWorld () * RCSRotationInput (Module, Rotation);
            }

            public override Vector3 ApplyInputLinearAdjustment (Vector3 inputLinear)
            {
                return ToWorld () * RCSTranslationInput (Module, Linear);
            }
        }

        /// <summary>
        /// A gimbal override, installed as an adjuster on the module. The prior active
        /// state is saved and forced on so the module's FixedUpdate (which is skipped
        /// when inactive) runs the adjuster.
        /// </summary>
        sealed class GimbalEntry : ClientOwnedEntry
        {
            public GimbalAdjuster Adjuster;
            public bool SavedGimbalActive;
        }

        /// <summary>
        /// An RCS override, installed as an adjuster on the module. Precision mode weakens
        /// every nozzle, and the two fields its branch reads are saved and neutralized so
        /// that an overridden block thrusts at full force.
        /// </summary>
        sealed class RCSEntry : ClientOwnedEntry
        {
            public RCSAdjuster Adjuster;
            public bool SavedUseLever;
            public float SavedPrecisionFactor;
        }

        /// <summary>
        /// Override individual RCS thrusters using IndividualRCS.
        /// </summary>
        sealed class ThrusterEntry : ClientOwnedEntry
        {
            // Actual type is IndividualRCS.AdjusterIndividualRCS
            public object Adjuster;
            public float[] ThrusterLevels;
        }

        /// <summary>
        /// A control surface override. Control surfaces have no deflection adjuster
        /// (the KSP adjuster only overrides actuation speed), so the override is driven
        /// through the persistent <c>deploy</c>/<c>deployAngle</c> fields with cooked
        /// control removed via the <c>ignore*</c> flags. The prior state is saved so it
        /// can be restored on release.
        /// </summary>
        sealed class ControlSurfaceEntry : ClientOwnedEntry
        {
            public float Deflection;
            public bool SavedIgnorePitch;
            public bool SavedIgnoreYaw;
            public bool SavedIgnoreRoll;
            public bool SavedDeploy;
            public float SavedDeployAngle;
        }

        static readonly ClientOwnedOverrides<ModuleGimbal, GimbalEntry> gimbals =
            new ClientOwnedOverrides<ModuleGimbal, GimbalEntry> (InstallGimbal, ReleaseGimbal, Destroyed);
        static readonly ClientOwnedOverrides<ModuleRCS, RCSEntry> rcs =
            new ClientOwnedOverrides<ModuleRCS, RCSEntry> (InstallRCS, ReleaseRCS, Destroyed);
        static readonly ClientOwnedOverrides<ModuleRCS, ThrusterEntry> thrusters =
            new ClientOwnedOverrides<ModuleRCS, ThrusterEntry>(InstallThrusters, ReleaseThrusters, Destroyed);
        static readonly ClientOwnedOverrides<ModuleControlSurface, ControlSurfaceEntry> controlSurfaces =
            new ClientOwnedOverrides<ModuleControlSurface, ControlSurfaceEntry> (
                InstallControlSurface, RestoreControlSurface, Destroyed);

        static readonly IClientOwnedCollection[] collections = { gimbals, rcs, thrusters, controlSurfaces };

        /// <summary>
        /// The actuator override registries.
        /// </summary>
        protected override IEnumerable<IClientOwnedCollection> Collections {
            get { return collections; }
        }

        // The module's adjuster list is private; AddPartModuleAdjuster (which would
        // populate it) is gated behind the Making History expansion, so add/remove
        // directly by reflection.
        static readonly Func<PartModule, IList> gimbalAdjusterCache =
            Accessor.Getter<PartModule, IList> (typeof (ModuleGimbal), "adjusterCache");
        static readonly Func<PartModule, IList> rcsAdjusterCache =
            Accessor.Getter<PartModule, IList> (typeof (ModuleRCS), "adjusterCache");

        /// <summary>
        /// Drop overrides whose controlling client has disconnected or whose part module has been
        /// destroyed, returning those actuators to normal control. The overrides themselves are
        /// applied by the modules calling into the installed adjusters, so nothing is driven here.
        /// </summary>
        public void FixedUpdate ()
        {
            Sweep ();
        }

        static bool Destroyed (UnityEngine.Object module)
        {
            return module == null;
        }

        static void CacheAdd (Func<PartModule, IList> cache, PartModule module, object adjuster)
        {
            var list = cache?.Invoke (module);
            if (list != null)
                list.Add (adjuster);
        }

        static void CacheRemove (Func<PartModule, IList> cache, PartModule module, object adjuster)
        {
            var list = cache?.Invoke (module);
            if (list != null)
                list.Remove (adjuster);
        }

        static GimbalEntry InstallGimbal (ModuleGimbal module)
        {
            var entry = new GimbalEntry {
                Adjuster = new GimbalAdjuster { Module = module },
                SavedGimbalActive = module.gimbalActive
            };
            // ModuleGimbal.FixedUpdate (which runs the adjuster) returns early when
            // inactive, so ensure it runs.
            module.gimbalActive = true;
            CacheAdd (gimbalAdjusterCache, module, entry.Adjuster);
            return entry;
        }

        static void ReleaseGimbal (ModuleGimbal module, GimbalEntry entry)
        {
            if (Destroyed (module))
                return;
            CacheRemove (gimbalAdjusterCache, module, entry.Adjuster);
            module.gimbalActive = entry.SavedGimbalActive;
        }

        internal static bool GetGimbalOverride (ModuleGimbal module)
        {
            return gimbals.IsSet (module);
        }

        internal static void SetGimbalOverride (ModuleGimbal module, bool enabled)
        {
            gimbals.Set (module, enabled);
        }

        /// <summary>
        /// The actuation command as the module's own input, with each disabled axis zeroed.
        /// </summary>
        internal static Vector3 GimbalActuationInput (ModuleGimbal module, Vector3 actuation)
        {
            if (module == null)
                return actuation;
            return new Vector3 (
                module.enablePitch ? actuation.x : 0f,
                module.enableRoll ? actuation.y : 0f,
                module.enableYaw ? actuation.z : 0f);
        }

        internal static Vector3 GetGimbalActuation (ModuleGimbal module)
        {
            var entry = gimbals.Get (module);
            return entry != null ? entry.Adjuster.Setting : (Vector3)module.actuation;
        }

        internal static void SetGimbalActuation (ModuleGimbal module, Vector3 actuation)
        {
            var entry = gimbals.Own (module);
            if (entry != null)
                entry.Adjuster.Setting = actuation.Clamp (-1f, 1f);
        }

        static RCSEntry InstallRCS (ModuleRCS module)
        {
            var entry = new RCSEntry {
                Adjuster = new RCSAdjuster { Module = module },
                SavedUseLever = module.useLever,
                SavedPrecisionFactor = module.precisionFactor
            };
            // ModuleRCS reads these two fields only inside its precision mode branch, so a
            // fixed factor of one makes the branch a no-op
            module.useLever = false;
            module.precisionFactor = 1f;
            CacheAdd (rcsAdjusterCache, module, entry.Adjuster);
            return entry;
        }

        static void ReleaseRCS (ModuleRCS module, RCSEntry entry)
        {
            if (Destroyed (module))
                return;
            CacheRemove (rcsAdjusterCache, module, entry.Adjuster);
            module.useLever = entry.SavedUseLever;
            module.precisionFactor = entry.SavedPrecisionFactor;
        }

        internal static bool GetRCSOverride (ModuleRCS module)
        {
            return rcs.IsSet (module);
        }

        internal static void SetRCSOverride (ModuleRCS module, bool enabled)
        {
            rcs.Set (module, enabled);
        }

        /// <summary>
        /// The rotation demand as the module's own rotation input, with each disabled axis
        /// zeroed. RCS.OverrideWrench predicts through the same mapping, so the prediction
        /// follows the override.
        /// </summary>
        internal static Vector3 RCSRotationInput (ModuleRCS module, Vector3 rotation)
        {
            if (module == null)
                return rotation;
            return new Vector3 (
                module.enablePitch ? rotation.x : 0f,
                module.enableRoll ? rotation.y : 0f,
                module.enableYaw ? rotation.z : 0f);
        }

        /// <summary>
        /// The translation demand as the module's own linear input. ModuleRCS takes
        /// (-right, -forward, up) and thrusts along the negative of it, so the right, up and
        /// forward demand is negated and reordered to match the cooked control input, and
        /// each disabled axis is zeroed. RCS.OverrideWrench predicts through the same mapping,
        /// so the prediction follows the override.
        /// </summary>
        internal static Vector3 RCSTranslationInput (ModuleRCS module, Vector3 translation)
        {
            var input = new Vector3 (-translation.x, -translation.z, translation.y);
            if (module == null)
                return input;
            return new Vector3 (
                module.enableX ? input.x : 0f,
                module.enableZ ? input.y : 0f,
                module.enableY ? input.z : 0f);
        }

        internal static Vector3 GetRCSRotation (ModuleRCS module)
        {
            var entry = rcs.Get (module);
            return entry != null ? entry.Adjuster.Rotation : Vector3.zero;
        }

        internal static void SetRCSRotation (ModuleRCS module, Vector3 rotation)
        {
            var entry = rcs.Own (module);
            if (entry != null)
                entry.Adjuster.Rotation = rotation.Clamp (-1f, 1f);
        }

        internal static Vector3 GetRCSTranslation (ModuleRCS module)
        {
            var entry = rcs.Get (module);
            return entry != null ? entry.Adjuster.Linear : Vector3.zero;
        }

        internal static void SetRCSTranslation (ModuleRCS module, Vector3 translation)
        {
            var entry = rcs.Own (module);
            if (entry != null)
                entry.Adjuster.Linear = translation.Clamp (-1f, 1f);
        }

        static ThrusterEntry InstallThrusters(ModuleRCS module)
        {
            System.Type type = System.Type.GetType("IndividualRCS.AdjusterIndividualRCS, IndividualRCS", true);
            PropertyInfo prop = type.GetProperty("ThrusterLevels");
            object adjuster = System.Activator.CreateInstance(type);

            prop.SetValue(adjuster, new float[module.thrusterTransforms.Count]);
            var entry = new ThrusterEntry
            {
                Adjuster = adjuster,
                // So we don't have to use reflection each time it's accessed
                ThrusterLevels = (float[])prop.GetValue(adjuster),
            };

            CacheAdd(rcsAdjusterCache, module, entry.Adjuster);
            return entry;
        }

        static void ReleaseThrusters(ModuleRCS module, ThrusterEntry entry)
        {
            if (Destroyed(module))
                return;
            CacheRemove(rcsAdjusterCache, module, entry.Adjuster);
        }

        internal static void SetRCSThruster(ModuleRCS module, int transformIndex, float thrusterLevel)
        {
            var entry = thrusters.Own(module);
            if (entry != null)
            {
                entry.ThrusterLevels[transformIndex] = thrusterLevel.Clamp(0f, 1f);
            }
        }

        internal static bool GetThrusterOverride(ModuleRCS module)
        {
            return thrusters.IsSet(module);
        }

        internal static void SetThrusterOverride(ModuleRCS module, bool enabled)
        {
            if (!KRPC.SpaceCenter.Services.SpaceCenter.IndividualRCSAvailable)
            {
                throw new InvalidOperationException("IndividualRCS is required to override RCS thrusters");
            }

            thrusters.Set(module, enabled);
        }

        static ControlSurfaceEntry InstallControlSurface (ModuleControlSurface module)
        {
            var entry = new ControlSurfaceEntry {
                Deflection = 0f,
                SavedIgnorePitch = module.ignorePitch,
                SavedIgnoreYaw = module.ignoreYaw,
                SavedIgnoreRoll = module.ignoreRoll,
                SavedDeploy = module.deploy,
                SavedDeployAngle = module.deployAngle
            };
            // Remove the cooked-control contribution and drive the surface through the
            // deploy offset, which the module applies persistently every frame.
            module.ignorePitch = true;
            module.ignoreYaw = true;
            module.ignoreRoll = true;
            module.deploy = true;
            ApplyControlSurfaceDeflection (module, entry);
            return entry;
        }

        static void RestoreControlSurface (ModuleControlSurface module, ControlSurfaceEntry entry)
        {
            if (Destroyed (module))
                return;
            module.ignorePitch = entry.SavedIgnorePitch;
            module.ignoreYaw = entry.SavedIgnoreYaw;
            module.ignoreRoll = entry.SavedIgnoreRoll;
            module.deploy = entry.SavedDeploy;
            module.deployAngle = entry.SavedDeployAngle;
        }

        static void ApplyControlSurfaceDeflection (ModuleControlSurface module, ControlSurfaceEntry entry)
        {
            // Map the normalized command onto the module's deploy angle limits (min,
            // max). The exact mapping/sign may need in-game calibration.
            var limits = module.deployAngleLimits;
            module.deployAngle = entry.Deflection >= 0f
                ? entry.Deflection * limits.y
                : entry.Deflection * -limits.x;
        }

        /// <summary>
        /// The surface's deploy angle. While the override is active the module's own field
        /// carries the deflection command, so the angle is the value saved for release.
        /// </summary>
        internal static float GetControlSurfaceDeployAngle (ModuleControlSurface module)
        {
            var entry = controlSurfaces.Get (module);
            return entry != null ? entry.SavedDeployAngle : module.deployAngle;
        }

        internal static void SetControlSurfaceDeployAngle (ModuleControlSurface module, float angle)
        {
            var entry = controlSurfaces.Get (module);
            if (entry != null)
                entry.SavedDeployAngle = angle;
            else
                module.deployAngle = angle;
        }

        internal static bool GetControlSurfaceOverride (ModuleControlSurface module)
        {
            return controlSurfaces.IsSet (module);
        }

        internal static void SetControlSurfaceOverride (ModuleControlSurface module, bool enabled)
        {
            controlSurfaces.Set (module, enabled);
        }

        internal static float GetControlSurfaceDeflection (ModuleControlSurface module)
        {
            var entry = controlSurfaces.Get (module);
            return entry != null ? entry.Deflection : 0f;
        }

        internal static void SetControlSurfaceDeflection (ModuleControlSurface module, float deflection)
        {
            var entry = controlSurfaces.Own (module);
            if (entry != null) {
                entry.Deflection = Mathf.Clamp (deflection, -1f, 1f);
                ApplyControlSurfaceDeflection (module, entry);
            }
        }
    }
}
