using System;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// A landing leg. Obtained by calling <see cref="Part.Leg"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public class Leg : Undercarriage
    {
        internal static bool Is (Part part)
        {
            var internalPart = part.InternalPart;
            return internalPart.HasModule<ModuleWheelBase> () &&
                   internalPart.Module<ModuleWheelBase> ().wheelType == WheelType.LEG;
        }

        internal Leg (Part part) : base (part)
        {
            if (!Is (part))
                throw new ArgumentException ("Part is not a landing leg");
        }
    }
}
