using System;
using KRPC.Mods;

namespace KRPC.SpaceCenter.ExternalAPI
{
    /// <summary>
    /// Reflective access to ProceduralFairings' fairing decoupler.
    /// </summary>
    sealed class ProceduralFairings : ModAPI
    {
        public ProceduralFairings () : base (ServiceInfo.Mods.ProceduralFairings.Name, ServiceInfo.Mods.ProceduralFairings.Assembly)
        {
        }

        protected override void Bind (ModBinder mod)
        {
            var decoupler = mod.Type ("Keramzit.ProceduralFairingDecoupler");
            Decoupled = decoupler.Getter<PartModule, bool> ("decoupled");
            FairingStaged = decoupler.Getter<PartModule, bool> ("fairingStaged");
        }

        /// <summary>
        /// Whether the decoupler has jettisoned its fairing, a persistent field.
        /// </summary>
        public static Func<PartModule, bool> Decoupled { get; private set; }

        /// <summary>
        /// Whether the decoupler can jettison its fairing, the "Fairing Decoupler" option.
        /// </summary>
        public static Func<PartModule, bool> FairingStaged { get; private set; }
    }
}
