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
        public static global::KRPC.Service.Messages.Request ReturnsARequestMessage ()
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

    // Procedures and methods that share their names with methods that are not kRPC members
    [KRPCService]
    public static class Overloads
    {
        [KRPCProcedure]
        public static string Format (float value)
        {
            return value.ToString (System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string Format (double value)
        {
            return value.ToString (System.Globalization.CultureInfo.InvariantCulture);
        }

        [KRPCClass]
        public class Overloaded
        {
            [KRPCMethod]
            public string FloatToString (float value)
            {
                return Format (value);
            }

            public string FloatToString (double value)
            {
                return Format (value);
            }
        }
    }

    // A kRPC exception the scan leaves out, as it is not public
    [KRPCException (Service = "DroppedException")]
    class NotPublicException : Exception
    {
        public NotPublicException (string message) : base (message)
        {
        }
    }

    [KRPCService]
    public static class DroppedException
    {
        [KRPCProcedure]
        public static int Value ()
        {
            return 42;
        }

        [KRPCProcedure]
        public static void Throw ()
        {
            throw new NotPublicException ("Not public");
        }
    }
}
