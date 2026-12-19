using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    [KRPCClass (Service = "Examples")]
    public class Simulation {
        double[] results;

        // [docs]
        [KRPCProperty]
        public Operation<double> DeltaV {
            get { return Operation.Of<double>(ReadDeltaV()); }
        }

        IEnumerable<Step> ReadDeltaV() {
            yield return Step.Until(
                () => results != null, 100, "The simulation has not run");
            yield return Step.Return(results[0]);
        }
        // [/docs]
    }
}
