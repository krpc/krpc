using System;
using KRPC.Service.Attributes;

namespace KRPC.Test.Scan
{
    public static class NotAService
    {
        [KRPCService]
        public static class NestedService
        {
            [KRPCProcedure]
            public static void Procedure ()
            {
            }
        }
    }

    [KRPCService]
    public static class OuterService
    {
        [KRPCService]
        public static class ServiceInAService
        {
        }

        [KRPCEnum (Service = "OuterService")]
        public enum EnumThatNamesItsService
        {
            Value
        }
    }

    [KRPCService]
    public static class MessageTypes
    {
        [KRPCProcedure]
        public static global::KRPC.Service.Messages.Class ReturnsAClassMessage ()
        {
            return null;
        }
    }

    [KRPCService]
    public static class TupleTypes
    {
        [KRPCProcedure]
        public static void TakesEightItems (Tuple<int, int, int, int, int, int, int, Tuple<int>> items)
        {
        }
    }
}
