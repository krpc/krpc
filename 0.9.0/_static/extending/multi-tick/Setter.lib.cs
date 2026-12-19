using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    [KRPCClass (Service = "Examples")]
    public class Light {
        bool lit;

        // [docs]
        [KRPCProperty]
        public bool On {
            get { return lit; }
        }

        [KRPCPropertySetter (nameof (On))]
        public Operation SetOn(bool on) {
            Switch(on);
            return Operation.Of(Step.Until(() => lit == on));
        }
        // [/docs]

        void Switch(bool on) {
            lit = on;
        }
    }
}
