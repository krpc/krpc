using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    // [docs]
    [KRPCService (GameScene = GameScene.Editor)]
    public static class Survey {
    }

    [KRPCClass (Service = "EVA", GameScene = GameScene.Flight)]
    public class Beacon {
        [KRPCProperty]
        public string Label { get; set; }

        [KRPCMethod (GameScene = GameScene.All)]
        public string Describe () {
            return "Beacon " + Label;
        }
    }

    [KRPCClass (Service = "EVA")]
    public class Buoy : Beacon {
        [KRPCProperty]
        public double Depth { get; set; }
    }

    [KRPCClass (Service = "Survey")]
    public class Stake : Beacon {
    }
    // [/docs]
}
