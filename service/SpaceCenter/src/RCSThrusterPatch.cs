using System;
using System.Reflection;
using UnityEngine;

namespace KRPC.SpaceCenter
{
    /// <summary>
    /// Patches ModuleRCS to fire each nozzle at its own level, on the modules that
    /// <see cref="ActuatorControlAddon"/> overrides the thrusters of.
    /// </summary>
    /// <remarks>
    /// ModuleRCS.FixedUpdate runs its thruster loop while either of its inputs is not zero. The
    /// loop calls CalculateThrust once per nozzle, with the demand on that nozzle. We open or
    /// close the loop through the inputs, and replace the demand. The game's own code does the
    /// rest, such as using propellant and applying the force.
    ///
    /// Harmony finds the arguments of a hook by name. Three underscores and the name of a field
    /// give a private field of the module.
    /// </remarks>
    static class RCSThrusterPatch
    {
        /// <summary>
        /// Apply the hooks with <paramref name="patch"/>, which takes a method of the game, its
        /// prefix, and its postfix or null.
        /// </summary>
        public static void Apply (Action<MethodBase, MethodInfo, MethodInfo> patch)
        {
            patch (Original (nameof (ModuleRCS.FixedUpdate)), Hook (nameof (FixedUpdatePrefix)), Hook (nameof (FixedUpdatePostfix)));
            patch (Original (nameof (ModuleRCS.CalculateThrust)), Hook (nameof (CalculateThrustPrefix)), null);
        }

        static MethodInfo Original (string name)
        {
            var method = typeof (ModuleRCS).GetMethod (name);
            if (method == null)
                throw new MissingMethodException (nameof (ModuleRCS), name);
            return method;
        }

        static MethodInfo Hook (string name)
        {
            return typeof (RCSThrusterPatch).GetMethod (name, BindingFlags.Static | BindingFlags.NonPublic);
        }

        /// <summary>
        /// The inputs of a module with an override, as they were before its update.
        /// </summary>
        struct Inputs
        {
            public bool Saved;
            public Vector3 Rotation;
            public Vector3 Linear;
        }

        static void FixedUpdatePrefix (
            ModuleRCS __instance, ref Vector3 ___inputRot, ref Vector3 ___inputLin, out Inputs __state)
        {
            __state = new Inputs ();
            var levels = ActuatorControlAddon.GetRCSThrusterLevels (__instance);
            if (levels == null)
                return;
            __state.Saved = true;
            __state.Rotation = ___inputRot;
            __state.Linear = ___inputLin;
            ___inputRot = Vector3.zero;
            // The game discards the forces on a packed vessel, so firing would only use propellant
            var vessel = __instance.vessel;
            var fire = vessel != null && !vessel.packed && Array.Exists (levels, level => level > 0f);
            ___inputLin = fire ? Vector3.one : Vector3.zero;
        }

        // ModuleRCS sets the inputs once per rendered frame, so without this a module released
        // between two physics steps of a frame would fire on our input
        static void FixedUpdatePostfix (ref Vector3 ___inputRot, ref Vector3 ___inputLin, Inputs __state)
        {
            if (!__state.Saved)
                return;
            ___inputRot = __state.Rotation;
            ___inputLin = __state.Linear;
        }

        // Returns false to skip the game's method
        static bool CalculateThrustPrefix (
            ModuleRCS __instance, Transform ___currentThruster, ref float totalForce, ref bool success, ref float __result)
        {
            var levels = ActuatorControlAddon.GetRCSThrusterLevels (__instance);
            if (levels == null)
                return true;
            var index = __instance.thrusterTransforms.IndexOf (___currentThruster);
            totalForce = index >= 0 && index < levels.Length ? levels [index] : 0f;
            if (totalForce > __instance.EPSILON)
                return true;
            // The game's method gives a module that needs no fuel thrust at any demand
            success = false;
            __result = 0f;
            return false;
        }
    }
}
