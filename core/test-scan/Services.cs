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

    public static class NoCreate
    {
    }

    public static class ThrowingCreate
    {
        public static int Create ()
        {
            throw new InvalidOperationException ("No value");
        }
    }

    [KRPCService]
    public static class DefaultValues
    {
        [KRPCProcedure]
        public static void WithoutCreate ([KRPCDefaultValue (typeof(NoCreate))] int x)
        {
        }

        [KRPCProcedure]
        public static void CreateThrows ([KRPCDefaultValue (typeof(ThrowingCreate))] int x)
        {
        }
    }
}
