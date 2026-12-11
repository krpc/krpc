using System;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    [KRPCService]
    public static class Survey {
    }

    // [docs]
    [KRPCClass (Service = "Survey")]
    public class Probe {
        [KRPCProperty (GameScene = GameScene.Flight)]
        public double Depth {
            get { throw new NotImplementedException (); }
            [KRPCNotStreamable]
            set { throw new NotImplementedException (); }
        }

        [KRPCProperty (GetterGameScene = GameScene.Flight)]
        public string Label {
            get { throw new NotImplementedException (); }
            set { throw new NotImplementedException (); }
        }
    }
    // [/docs]
}
