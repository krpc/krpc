using KRPC.Service;
using KRPC.Service.Attributes;

namespace Extending
{
    // [docs]
    [KRPCService]
    public static class Mission {
        [KRPCProcedure]
        [KRPCNotStreamable]
        public static void Restart ()
        {
            // Loads the save the mission started from
            // ...
        }
    }
    // [/docs]
}
