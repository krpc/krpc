using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    [KRPCClass (Service = "Examples")]
    public class Button {
        bool pressed;

        [KRPCProperty]
        public bool Pressed { get { return pressed; } }

        // [docs]
        [KRPCMethod]
        public Operation Press(int ticks)
        {
            pressed = true;
            return Operation.Of(Release(ticks));
        }

        IEnumerable<Step> Release(int ticks)
        {
            try {
                yield return Step.Ticks(ticks);
            } finally {
                pressed = false;
            }
        }
        // [/docs]
    }
}
