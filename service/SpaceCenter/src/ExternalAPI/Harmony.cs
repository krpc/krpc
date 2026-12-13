using System;
using System.Reflection;
using KRPC.Mods;

namespace KRPC.SpaceCenter.ExternalAPI
{
    /// <summary>
    /// Reflective access to Harmony, and the game patches applied with it. The integration is
    /// available once every patch is applied.
    /// </summary>
    sealed class Harmony : ModAPI
    {
        delegate MethodInfo PatchMethod (
            object harmony, MethodBase original, object prefix, object postfix, object transpiler, object finalizer);

        public Harmony () : base (ServiceInfo.Mods.Harmony.Name, ServiceInfo.Mods.Harmony.Assembly)
        {
        }

        /// <summary>
        /// Apply the patches. A failure leaves the integration unavailable. A patch applied before
        /// it has no effect, as each acts only on a module with an override.
        /// </summary>
        protected override void Bind (ModBinder mod)
        {
            var harmonyMembers = mod.Require.Type ("HarmonyLib.Harmony").Require;
            var hookMembers = mod.Require.Type ("HarmonyLib.HarmonyMethod").Require;
            var create = harmonyMembers.Constructor<Func<string, object>> ();
            var patch = harmonyMembers.Method<PatchMethod> ("Patch");
            var hook = hookMembers.Constructor<Func<MethodInfo, object>> ();

            var harmony = create ("kRPC.SpaceCenter");
            RCSThrusterPatch.Apply ((original, prefix, postfix) =>
                patch (harmony, original, hook (prefix), postfix == null ? null : hook (postfix), null, null));
        }
    }
}
