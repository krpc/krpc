using KRPC.Service.Attributes;

namespace Extending
{
    // [docs]
    [KRPCClass (Service = "EVA")]
    public class Marker {
        [KRPCProperty]
        public string Label { get; set; }

        [KRPCMethod]
        public string Describe () {
            return Kind + " " + Label;
        }

        protected virtual string Kind {
            get { return "Marker"; }
        }
    }

    [KRPCClass (Service = "EVA")]
    public class Flag : Marker {
        [KRPCProperty]
        public string Planter { get; set; }

        protected override string Kind {
            get { return "Flag"; }
        }
    }
    // [/docs]
}
