using System.Collections.Generic;
using KRPC.Schema.KRPC;
using KRPC.Server.HTTP;
using KRPC.Server.HttpProtocol;
using NUnit.Framework;
using TypeCode = KRPC.Schema.KRPC.Type.Types.TypeCode;

namespace KRPC.Test.Server.HTTP
{
    [TestFixture]
    public class CodecTest
    {
        Codec codec;

        static Type Named (TypeCode code, string name)
        {
            return new Type { Code = code, Service = "TestService", Name = name };
        }

        static readonly Type mode = Named (TypeCode.Enumeration, "Mode");
        static readonly Type options = Named (TypeCode.Enumeration, "Options");
        static readonly Type point = Named (TypeCode.Struct, "Point");

        [SetUp]
        public void SetUp ()
        {
            var service = new KRPC.Schema.KRPC.Service { Name = "TestService" };
            var modeDefinition = new Enumeration { Name = "Mode" };
            modeDefinition.Values.Add (new EnumerationValue { Name = "SlowMode", Value = 1 });
            modeDefinition.Values.Add (new EnumerationValue { Name = "FastMode", Value = 2 });
            service.Enumerations.Add (modeDefinition);
            // BothHigh covers two bits, one of them not a value of its own
            var optionsDefinition = new Enumeration { Name = "Options", Flags = true };
            optionsDefinition.Values.Add (new EnumerationValue { Name = "LowBit", Value = 1 });
            optionsDefinition.Values.Add (new EnumerationValue { Name = "MiddleBit", Value = 2 });
            optionsDefinition.Values.Add (new EnumerationValue { Name = "BothHigh", Value = 12 });
            service.Enumerations.Add (optionsDefinition);
            var pointDefinition = new Struct { Name = "Point" };
            pointDefinition.Fields.Add (new StructField { Name = "XCoordinate", Type = new Type { Code = TypeCode.Sint32 } });
            pointDefinition.Fields.Add (new StructField { Name = "Label", Type = new Type { Code = TypeCode.String } });
            service.Structs.Add (pointDefinition);
            var services = new Services ();
            services.Services_.Add (service);
            codec = new Codec (services);
        }

        object RoundTrip (object value, Type type)
        {
            return codec.Decode (codec.Encode (value, type, "x"), type);
        }

        [Test]
        public void Enumeration ()
        {
            Assert.AreEqual ("fast_mode", RoundTrip ("fast_mode", mode));
        }

        [Test]
        public void UnknownEnumerationName ()
        {
            var e = Assert.Throws<RequestException> (() => codec.Encode ("medium_mode", mode, "x"));
            Assert.AreEqual ("x must be one of slow_mode, fast_mode", e.Message);
        }

        [Test]
        public void Flags ()
        {
            CollectionAssert.AreEqual (new [] { "low_bit", "both_high" },
                (List<object>)RoundTrip (new List<object> { "both_high", "low_bit" }, options));
        }

        [Test]
        public void UnknownFlagsName ()
        {
            var e = Assert.Throws<RequestException> (() => codec.Encode (new List<object> { "high_bit" }, options, "x"));
            Assert.AreEqual ("x must be one of low_bit, middle_bit, both_high", e.Message);
        }

        [Test]
        public void RepeatedFlagsName ()
        {
            var e = Assert.Throws<RequestException> (() => codec.Encode (new List<object> { "low_bit", "low_bit" }, options, "x"));
            Assert.AreEqual ("x has a repeated element", e.Message);
        }

        [Test]
        public void Struct ()
        {
            var value = new Dictionary<string, object> { { "x_coordinate", new JsonNumber ("3") }, { "label", "a" } };
            var fields = (List<KeyValuePair<string, object>>)RoundTrip (value, point);
            Assert.AreEqual (2, fields.Count);
            Assert.AreEqual ("x_coordinate", fields [0].Key);
            Assert.AreEqual (3, fields [0].Value);
            Assert.AreEqual ("label", fields [1].Key);
            Assert.AreEqual ("a", fields [1].Value);
        }

        [Test]
        public void UnknownStructField ()
        {
            var value = new Dictionary<string, object> { { "x_coordinate", new JsonNumber ("3") }, { "label", "a" }, { "y", "b" } };
            var e = Assert.Throws<RequestException> (() => codec.Encode (value, point, "x"));
            Assert.AreEqual ("x has no field \"y\"", e.Message);
        }

        [Test]
        public void MissingStructField ()
        {
            var value = new Dictionary<string, object> { { "x_coordinate", new JsonNumber ("3") } };
            var e = Assert.Throws<RequestException> (() => codec.Encode (value, point, "x"));
            Assert.AreEqual ("x is missing field \"label\"", e.Message);
        }

        static readonly Type intSet = new Type { Code = TypeCode.Set, Types_ = { new Type { Code = TypeCode.Sint32 } } };
        static readonly Type intDictionary = new Type {
            Code = TypeCode.Dictionary,
            Types_ = { new Type { Code = TypeCode.Sint32 }, new Type { Code = TypeCode.String } }
        };

        [Test]
        public void Set ()
        {
            var value = new List<object> { new JsonNumber ("1"), new JsonNumber ("2") };
            CollectionAssert.AreEquivalent (new [] { 1, 2 }, (List<object>)RoundTrip (value, intSet));
        }

        [Test]
        public void RepeatedSetElement ()
        {
            var value = new List<object> { new JsonNumber ("1"), new JsonNumber ("1") };
            var e = Assert.Throws<RequestException> (() => codec.Encode (value, intSet, "x"));
            Assert.AreEqual ("x has a repeated element", e.Message);
        }

        [Test]
        public void DictionaryOfPairs ()
        {
            var value = new List<object> {
                new List<object> { new JsonNumber ("1"), "a" },
                new List<object> { new JsonNumber ("2"), "b" }
            };
            Assert.AreEqual (2, ((List<object>)RoundTrip (value, intDictionary)).Count);
        }

        [Test]
        public void RepeatedDictionaryKey ()
        {
            var value = new List<object> {
                new List<object> { new JsonNumber ("1"), "a" },
                new List<object> { new JsonNumber ("1"), "b" }
            };
            var e = Assert.Throws<RequestException> (() => codec.Encode (value, intDictionary, "x"));
            Assert.AreEqual ("x has a repeated key", e.Message);
        }

        [Test]
        public void EncodeAfterAFailedEncode ()
        {
            // The presence bool of the second element is written before its value fails
            var list = new Type { Code = TypeCode.List };
            list.Types_.Add (new Type { Code = TypeCode.Sint32, Nullable = true });
            var value = new List<object> { new JsonNumber ("1") };
            var expected = codec.Encode (value, list, "x");
            var invalid = new List<object> { new JsonNumber ("1"), "abc" };
            Assert.Throws<RequestException> (() => codec.Encode (invalid, list, "x"));
            Assert.AreEqual (expected, codec.Encode (value, list, "x"));
        }
    }
}
