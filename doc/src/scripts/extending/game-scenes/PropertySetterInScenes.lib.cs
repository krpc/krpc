using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    // [docs]
    [KRPCService (GameScene = GameScene.Flight)]
    public static class MyService {
        // ...

        [KRPCProperty (SetterGameScene = GameScene.All)]
        public static int MySetting {
            get { throw new NotImplementedException (); }
            set { throw new NotImplementedException (); }
        }

        // ...
    }
    // [/docs]
}
