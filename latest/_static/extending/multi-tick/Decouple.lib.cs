using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    using KRPC.SpaceCenter.Services;

    [KRPCClass (Service = "Examples")]
    public class Decoupler {
        readonly ModuleDecouple decoupler = null;

        // [docs]
        [KRPCMethod]
        public Operation<Vessel> Decouple()
        {
            var before = FlightGlobals.Vessels.Select(v => v.id).ToList();
            decoupler.Decouple();
            return Operation.Of<Vessel>(NewVessel(before));
        }

        IEnumerable<Step> NewVessel(IList<Guid> before)
        {
            yield return Step.Ticks(10);
            yield return Step.Until(
                () => decoupler.isDecoupled, 100,
                "The part did not decouple");
            var id = FlightGlobals.Vessels.Select(v => v.id)
                .Except(before).First();
            yield return Step.Return(new Vessel(id));
        }
        // [/docs]
    }
}
