using System;
using System.Collections.Generic;
using Google.Protobuf;
using KRPC.Server.ProtocolBuffers;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Service.Messages;
using KRPC.Test.Service;
using NUnit.Framework;

namespace KRPC.Test.Server.ProtocolBuffers
{
    [TestFixture]
    public class EncoderTest
    {
        /// <summary>
        /// Encode a value as the type it is. A test with no declaration to take a spec from
        /// builds one from the value itself.
        /// </summary>
        static Google.Protobuf.ByteString Encode (object value)
        {
            return Encoder.Encode (value, TypeSpec.Create (value.GetType ()));
        }

        [Test]
        public void EncodeStream ()
        {
            var data = Encode (new KRPC.Service.Messages.Stream (300));
            Assert.AreEqual ("ac02", data.ToHexString ());
        }

        [Test]
        public void EncodeEvent ()
        {
            var data = Encode (new KRPC.Service.Event (
                new KRPC.Service.EventStream (() => false),
                new KRPC.Service.Messages.Stream (300)));
            Assert.AreEqual ("ac02", data.ToHexString ());
        }

        [Test]
        public void EncodeValue ()
        {
            var data = Encode (300u);
            Assert.AreEqual ("ac02", data.ToHexString ());
        }

        [Test]
        public void EncodeUnicodeString ()
        {
            var data = Encode ("\u2122");
            Assert.AreEqual ("03e284a2", data.ToHexString ());
        }

        [Test]
        public void EncodeEnum ()
        {
            var data = Encode (TestService.TestEnum.Z);
            Assert.AreEqual ("04", data.ToHexString ());
        }

        [Test]
        public void EncodeClass ()
        {
            var obj = new TestService.TestClass ("foo");
            var data = Encode (obj);
            var expected = new Schema.KRPC.Object { Id = ObjectStore.Instance.AddInstance (obj) };
            Assert.AreEqual (expected.ToByteString ().ToHexString (), data.ToHexString ());
        }

        // The Object message the server sends for an object of the given class, declared as
        // another class
        static Schema.KRPC.Object ObjectOfClass (object obj, Type cls)
        {
            var signature = KRPC.Service.Services.Instance.Signatures ["TestService3Name"];
            return new Schema.KRPC.Object {
                Id = ObjectStore.Instance.AddInstance (obj),
                ServiceId = signature.Id,
                ClassId = signature.Classes [cls.Name].Id
            };
        }

        [Test]
        public void EncodeClassAsItsBaseClass ()
        {
            var obj = new TestDerivedClass3 ();
            var data = Encoder.Encode (obj, TypeSpec.Create (typeof(TestBaseClass3)));
            Assert.AreEqual (ObjectOfClass (obj, typeof(TestDerivedClass3)).ToByteString ().ToHexString (), data.ToHexString ());
        }

        [Test]
        public void EncodeClassAsItsOwnClass ()
        {
            var obj = new TestDerivedClass3 ();
            var data = Encoder.Encode (obj, TypeSpec.Create (typeof(TestDerivedClass3)));
            var expected = new Schema.KRPC.Object { Id = ObjectStore.Instance.AddInstance (obj) };
            Assert.AreEqual (expected.ToByteString ().ToHexString (), data.ToHexString ());
        }

        [Test]
        public void EncodeObjectOfAnUnexposedClass ()
        {
            // The class of an object is its nearest class that is a KRPCClass
            var obj = new TestUnexposedDerivedClass3 ();
            var data = Encoder.Encode (obj, TypeSpec.Create (typeof(TestBaseClass3)));
            Assert.AreEqual (ObjectOfClass (obj, typeof(TestFlightDerivedClass3)).ToByteString ().ToHexString (), data.ToHexString ());
            data = Encoder.Encode (obj, TypeSpec.Create (typeof(TestFlightDerivedClass3)));
            var expected = new Schema.KRPC.Object { Id = ObjectStore.Instance.AddInstance (obj) };
            Assert.AreEqual (expected.ToByteString ().ToHexString (), data.ToHexString ());
        }

        [Test]
        public void EncodeNull ()
        {
            Assert.Throws<ArgumentNullException> (
                () => Encoder.Encode (null, TypeSpec.Create (typeof(string))));
        }

        [Test]
        public void DecodeMessage ()
        {
            var message = "0a0b5465737453657276696365121750726f6365647572654e6f417267734e6f52657475726e".ToByteString ();
            var call = (ProcedureCall)Encoder.Decode (message, TypeSpec.Create (typeof(ProcedureCall)));
            Assert.AreEqual ("TestService", call.Service);
            Assert.AreEqual ("ProcedureNoArgsNoReturn", call.Procedure);
        }

        [Test]
        public void DecodeValue ()
        {
            var value = (uint)Encoder.Decode ("ac02".ToByteString (), TypeSpec.Create (typeof(uint)));
            Assert.AreEqual (300, value);
        }

        [Test]
        public void DecodeUnicodeString ()
        {
            var value = (string)Encoder.Decode ("03e284a2".ToByteString (), TypeSpec.Create (typeof(string)));
            Assert.AreEqual ("\u2122", value);
        }

        [Test]
        public void DecodeEnum ()
        {
            var value = Encoder.Decode ("04".ToByteString (), TypeSpec.Create (typeof(TestService.TestEnum)));
            Assert.AreEqual (TestService.TestEnum.Z, value);
        }

        [Test]
        public void DecodeClass ()
        {
            var obj = new TestService.TestClass ("foo");
            var id = ObjectStore.Instance.AddInstance (obj);
            var data = new Schema.KRPC.Object { Id = id }.ToByteString ();
            var value = Encoder.Decode (data, TypeSpec.Create (typeof(TestService.TestClass)));
            Assert.AreEqual (obj, value);
        }

        [Test]
        public void DecodeClassIgnoresTheClassIds ()
        {
            // The server holds each object, so it uses its own record of the class
            var obj = new TestDerivedClass3 ();
            var data = new Schema.KRPC.Object {
                Id = ObjectStore.Instance.AddInstance (obj),
                ServiceId = 1,
                ClassId = 2
            }.ToByteString ();
            Assert.AreSame (obj, Encoder.Decode (data, TypeSpec.Create (typeof(TestBaseClass3))));
        }

        [Test]
        public void DecodeClassWithAnUnknownField ()
        {
            var obj = new TestService.TestClass ("foo");
            var data = new Schema.KRPC.Object { Id = ObjectStore.Instance.AddInstance (obj) }.ToByteString ().ToHexString () + "2001";
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(TestService.TestClass))));
        }

        [Test]
        public void DecodeClassIdOfTheWrongWireType ()
        {
            // Field 1 as a length-delimited field of length 5
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode ("0a05".ToByteString (), TypeSpec.Create (typeof(TestService.TestClass))));
        }

        [Test]
        public void DecodeClassIdZero ()
        {
            // Identifiers are allocated from 1, so 0 names no object. A null is carried by
            // the position holding the value, never by the value itself
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode ("0800".ToByteString (), TypeSpec.Create (typeof(TestService.TestClass))));
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (ByteString.Empty, TypeSpec.Create (typeof(TestService.TestClass))));
        }

        [Test]
        public void DecodeLeftOverBytes ()
        {
            // A string encoded at the wrong type reads as its length, followed by its bytes
            var spec = TypeSpec.Create (typeof(int));
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (Encode ("foo"), spec));
        }

        [Test]
        public void DecodeLeftOverBytesInAnItem ()
        {
            var data = Encode (new List<string> { "foo" });
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data, TypeSpec.Create (typeof(IList<int>))));
            data = Encoder.Encode (
                new List<int?> { 1, null }, TypeSpec.Create (typeof(IList<int?>), false, null, "test"));
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data, TypeSpec.Create (typeof(IList<int>))));
        }

        [Test]
        public void DecodeLeftOverBytesInASetItem ()
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (Encode (new HashSet<string> { "foo" }), TypeSpec.Create (typeof(HashSet<int>))));
        }

        [Test]
        public void DecodeLeftOverBytesInADictionaryKey ()
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (
                    Encode (new Dictionary<string,int> { { "foo", 1 } }),
                    TypeSpec.Create (typeof(IDictionary<int,int>))));
        }

        [Test]
        public void DecodeLeftOverBytesInANullableItem ()
        {
            var spec = TypeSpec.Create (typeof(IList<int?>), false, null, "test");
            var list = new Schema.KRPC.List ();
            // Present, then the value 1
            list.Items.Add (ByteString.CopyFrom (new byte [] { 1, 2 }));
            Assert.AreEqual (new int? [] { 1 }, Encoder.Decode (list.ToByteString (), spec));
            list.Items [0] = ByteString.CopyFrom (new byte [] { 1, 2, 0 });
            Assert.Throws<ArgumentException> (() => Encoder.Decode (list.ToByteString (), spec));
        }

        [TestCase (false)]
        [TestCase (true)]
        public void DecodeTruncatedItemNamesTheItemType (bool nullable)
        {
            var spec = nullable ?
                TypeSpec.Create (typeof(IList<int?>), false, null, "test") :
                TypeSpec.Create (typeof(IList<int>));
            var list = new Schema.KRPC.List ();
            // A varint cut short, after the presence bool of a nullable item
            list.Items.Add (ByteString.CopyFrom (nullable ? new byte [] { 1, 0x80 } : new byte [] { 0x80 }));
            var exn = Assert.Throws<ArgumentException> (() => Encoder.Decode (list.ToByteString (), spec));
            StringAssert.StartsWith ("The value of type " + spec.Types [0].Type + " cannot be decoded", exn.Message);
        }

        [TestCase (typeof(int), "8080808010")]
        [TestCase (typeof(int), "8180808010")]
        [TestCase (typeof(uint), "8080808010")]
        [TestCase (typeof(TestService.TestEnum), "8080808010")]
        public void DecodeOutOfRange (Type type, string data)
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data.ToByteString (), TypeSpec.Create (type)));
        }

        [TestCase (typeof(double), "00000000")]
        [TestCase (typeof(float), "0000")]
        [TestCase (typeof(int), "")]
        [TestCase (typeof(int), "80")]
        [TestCase (typeof(string), "03")]
        public void DecodeTruncatedValue (Type type, string data)
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data.ToByteString (), TypeSpec.Create (type)));
        }

        // A field other than the items, an item as a varint, and an entry with a third field
        [TestCase (typeof(IList<int>), "1001")]
        [TestCase (typeof(IList<int>), "0801")]
        [TestCase (typeof(HashSet<int>), "1001")]
        [TestCase (typeof(IDictionary<int,int>), "1001")]
        [TestCase (typeof(IDictionary<int,int>), "0a080a01021201021801")]
        [TestCase (typeof(Tuple<int,int>), "0a01020a01021001")]
        public void DecodeUnknownField (Type type, string data)
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data.ToByteString (), TypeSpec.Create (type)));
        }

        [Test]
        public void DecodeUnknownFieldInAStruct ()
        {
            var value = new TestService.TestStruct {
                IntField = 1,
                StringField = "abc",
                EnumField = TestService.TestEnum.X,
                ListField = new List<string> (),
                ObjectField = new TestService.TestClass ("foo")
            };
            var data = Encode (value).ToHexString () + "1001";
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(TestService.TestStruct))));
        }

        [Test]
        public void DecodeEmptyDictionaryValueWrittenExplicitly ()
        {
            // An entry holding the key "a", and an empty list as a field of no bytes
            var result = (IDictionary<string,IList<int>>)Encoder.Decode (
                "0a060a0201611200".ToByteString (), TypeSpec.Create (typeof(IDictionary<string,IList<int>>)));
            CollectionAssert.IsEmpty (result ["a"]);
        }

        [Test]
        public void DecodeTruncatedValueInAnItem ()
        {
            var list = new Schema.KRPC.List ();
            list.Items.Add (ByteString.CopyFrom (new byte [] { 0x80 }));
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (list.ToByteString (), TypeSpec.Create (typeof(IList<int>))));
        }

        [Test]
        public void EnumValuesAreSharedBetweenSpecs ()
        {
            Assert.AreSame (
                TypeSpec.Create (typeof(TestService.TestEnum)).EnumValues,
                TypeSpec.Create (typeof(TestService.TestEnum?)).EnumValues);
        }

        [Test]
        public void DecodeUndeclaredEnumValue ()
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode ("0e".ToByteString (), TypeSpec.Create (typeof(TestService.TestEnum))));
        }

        [TestCase ("00", TestService.TestFlags.None)]
        [TestCase ("06", TestService.TestFlags.AB)]
        [TestCase ("0a", TestService.TestFlags.A | TestService.TestFlags.C)]
        [TestCase ("0e", TestService.TestFlags.AB | TestService.TestFlags.C)]
        public void DecodeFlags (string data, TestService.TestFlags expected)
        {
            var value = Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(TestService.TestFlags)));
            Assert.AreEqual (expected, value);
        }

        [TestCase ("10")]
        [TestCase ("01")]
        public void DecodeUndeclaredFlagsBit (string data)
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(TestService.TestFlags))));
        }

        [Test]
        public void DecodeBoolOutOfRange ()
        {
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode ("02".ToByteString (), TypeSpec.Create (typeof(bool))));
        }

        [Test]
        public void DecodePresenceBoolOutOfRange ()
        {
            var spec = TypeSpec.Create (typeof(IList<int?>), false, null, "test");
            var list = new Schema.KRPC.List ();
            list.Items.Add (ByteString.CopyFrom (new byte [] { 2, 2 }));
            Assert.Throws<ArgumentException> (() => Encoder.Decode (list.ToByteString (), spec));
        }

        [Test]
        public void DecodeTupleOfAnotherSize ()
        {
            var spec = TypeSpec.Create (typeof(Tuple<int,int>));
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (Encode (Tuple.Create (1, 2, 3)), spec));
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (Encode (Tuple.Create (1)), spec));
        }

        [TestCase (typeof(int), "feffffff0f", int.MaxValue)]
        [TestCase (typeof(int), "ffffffff0f", int.MinValue)]
        [TestCase (typeof(uint), "ffffffff0f", uint.MaxValue)]
        public void DecodeExtremes (Type type, string data, object expected)
        {
            Assert.AreEqual (expected, Encoder.Decode (data.ToByteString (), TypeSpec.Create (type)));
        }

        [TestCase (3.14159265359f, "db0f4940")]
        [TestCase (-1.0f, "000080bf")]
        [TestCase (0.0f, "00000000")]
        [TestCase (float.PositiveInfinity, "0000807f")]
        [TestCase (float.NegativeInfinity, "000080ff")]
        [TestCase (float.NaN, "0000c0ff")]
        public void FloatValue (float value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (float)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(float)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase (0.0, "0000000000000000")]
        [TestCase (-1.0, "000000000000f0bf")]
        [TestCase (3.14159265359, "ea2e4454fb210940")]
        [TestCase (double.PositiveInfinity, "000000000000f07f")]
        [TestCase (double.NegativeInfinity, "000000000000f0ff")]
        [TestCase (double.NaN, "000000000000f8ff")]
        public void DoubleValue (double value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (double)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(double)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase (0, "00")]
        [TestCase (1, "02")]
        [TestCase (42, "54")]
        [TestCase (300, "d804")]
        [TestCase (-33, "41")]
        [TestCase (2147483647, "feffffff0f")]
        [TestCase (-2147483648, "ffffffff0f")]
        public void Int32Value (int value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (int)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(int)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase (0, "00")]
        [TestCase (1, "02")]
        [TestCase (42, "54")]
        [TestCase (300, "d804")]
        [TestCase (1234567890000L, "a091d89fee47")]
        [TestCase (-33, "41")]
        public void Int64Value (long value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (long)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(long)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase (0u, "00")]
        [TestCase (1u, "01")]
        [TestCase (42u, "2a")]
        [TestCase (300u, "ac02")]
        [TestCase (uint.MaxValue, "ffffffff0f")]
        public void UInt32Value (uint value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (uint)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(uint)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase (0u, "00")]
        [TestCase (1u, "01")]
        [TestCase (42u, "2a")]
        [TestCase (300u, "ac02")]
        [TestCase (1234567890000ul, "d088ec8ff723")]
        [TestCase (ulong.MaxValue, "ffffffffffffffffff01")]
        public void UInt64Value (ulong value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (ulong)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(ulong)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase (true, "01")]
        [TestCase (false, "00")]
        public void BooleanValue (bool value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (bool)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(bool)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase ("", "00")]
        [TestCase ("testing", "0774657374696e67")]
        [TestCase ("The quick brown fox jumps over!", "1f54686520717569636b2062726f776e20666f78206a756d7073206f76657221")]
        [TestCase ("\u2122", "03e284a2")]
        [TestCase ("Mystery Goo\u2122 Containment Unit", "1f4d79737465727920476f6fe284a220436f6e7461696e6d656e7420556e6974")]
        public void StringValue (string value, string data)
        {
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (string)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(string)));
            Assert.AreEqual (value, decodeResult);
        }

        [TestCase ("", "00")]
        [TestCase ("bada55", "03bada55")]
        [TestCase ("deadbeef", "04deadbeef")]
        public void BytesValue (string value, string data)
        {
            var encodeResult = Encode (value.ToByteString ().ToByteArray ());
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (byte[])Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(byte[])));
            Assert.AreEqual (value.ToByteString (), decodeResult);
        }

        [TestCase (new uint[] { }, "")]
        [TestCase (new uint[] { 1 }, "0a0101")]
        [TestCase (new uint[] { 1, 2, 3, 4 }, "0a01010a01020a01030a0104")]
        public void ListCollection (IList<uint> values, string data)
        {
            IList<uint> value = new List<uint> (values);
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (IList<uint>)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(IList<uint>)));
            CollectionAssert.AreEqual (value, decodeResult);
        }

        [TestCase (new string[] { }, new uint[]{ }, "")]
        [TestCase (new [] { "" }, new uint[]{ 0 }, "0a060a0100120100")]
        [TestCase (new [] { "foo", "bar", "baz" }, new []{ 42u, 365u, 3u }, "0a0a0a04036261721202ed020a090a040362617a1201030a090a0403666f6f12012a")]
        public void DictionaryCollection (IList<string> keys, IList<uint> values, string data)
        {
            IDictionary<string,uint> value = new Dictionary<string,uint> ();
            for (int i = 0; i < keys.Count; i++)
                value [keys [i]] = values [i];
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (IDictionary<string,uint>)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(IDictionary<string,uint>)));
            CollectionAssert.AreEquivalent (value, decodeResult);
        }

        [Test]
        public void DictionariesWithTheSameEntriesEncodeTheSame ()
        {
            var x = new Dictionary<string,uint> { { "a", 1 }, { "b", 2 }, { "c", 3 } };
            var y = new Dictionary<string,uint> { { "c", 3 }, { "a", 1 }, { "b", 2 } };
            CollectionAssert.AreNotEqual (new List<string> (x.Keys), new List<string> (y.Keys));
            Assert.AreEqual (Encode (x), Encode (y));
        }

        [TestCase (new uint[] { }, "")]
        [TestCase (new [] { 1u }, "0a0101")]
        [TestCase (new [] { 1u, 2u, 3u, 4u }, "0a01010a01020a01030a0104")]
        public void SetCollection (IList<uint> values, string data)
        {
            ISet<uint> value = new HashSet<uint> (values);
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (ISet<uint>)Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(HashSet<uint>)));
            CollectionAssert.AreEqual (value, decodeResult);
        }

        [Test]
        public void SetsWithTheSameElementsEncodeTheSame ()
        {
            var x = new HashSet<string> { "a", "b", "c" };
            var y = new HashSet<string> { "c", "a", "b" };
            CollectionAssert.AreNotEqual (x, y);
            Assert.AreEqual (Encode (x), Encode (y));
        }

        [Test]
        public void NestedSetsWithTheSameElementsEncodeTheSame ()
        {
            var x = new Dictionary<string,HashSet<int>> {
                { "a", new HashSet<int> { 1, 2 } },
                { "b", new HashSet<int> { 3, 4 } }
            };
            var y = new Dictionary<string,HashSet<int>> {
                { "b", new HashSet<int> { 4, 3 } },
                { "a", new HashSet<int> { 2, 1 } }
            };
            Assert.AreEqual (Encode (x), Encode (y));
        }

        [Test]
        public void TupleCollection1 ()
        {
            var value = new Tuple<uint> (1);
            const string data = "0a0101";
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (Tuple<uint>)Encoder.Decode (data.ToByteString (), TypeSpec.Create (value.GetType ()));
            Assert.AreEqual (value.Item1, decodeResult.Item1);
        }

        [Test]
        public void TupleCollection2 ()
        {
            var value = new Tuple<uint,string,bool> (1, "abc", false);
            const string data = "0a01010a04036162630a0100";
            var encodeResult = Encode (value);
            Assert.AreEqual (data, encodeResult.ToHexString ());
            var decodeResult = (Tuple<uint,string,bool>)Encoder.Decode (data.ToByteString (), TypeSpec.Create (value.GetType ()));
            Assert.AreEqual (value.Item1, decodeResult.Item1);
            Assert.AreEqual (value.Item2, decodeResult.Item2);
            Assert.AreEqual (value.Item3, decodeResult.Item3);
        }

        [Test]
        public void Struct ()
        {
            var obj = new TestService.TestClass ("foo");
            var value = new TestService.TestStruct {
                IntField = 42,
                StringField = "abc",
                EnumField = TestService.TestEnum.Z,
                ObjectField = obj,
                ListField = new List<string> { "a", "b" }
            };
            var data = Encode (value).ToHexString ();
            var decodeResult = (TestService.TestStruct)Encoder.Decode (
                data.ToByteString (), TypeSpec.Create (typeof(TestService.TestStruct)));
            Assert.AreEqual (value.IntField, decodeResult.IntField);
            Assert.AreEqual (value.StringField, decodeResult.StringField);
            Assert.AreEqual (value.EnumField, decodeResult.EnumField);
            Assert.AreSame (obj, decodeResult.ObjectField);
            CollectionAssert.AreEqual (value.ListField, decodeResult.ListField);
        }

        [Test]
        public void StructIsEncodedAsATupleOfItsFields ()
        {
            var value = new TestService.TestNestedStruct {
                StructField = new TestService.TestStruct {
                    IntField = 1,
                    StringField = "abc",
                    EnumField = TestService.TestEnum.X,
                    ObjectField = new TestService.TestClass ("foo"),
                    ListField = new List<string> ()
                },
                IntField = 2
            };
            var expected = Encode (Tuple.Create (value.StructField, value.IntField)).ToHexString ();
            Assert.AreEqual (expected, Encode (value).ToHexString ());
        }

        [Test]
        public void NestedStruct ()
        {
            var value = new TestService.TestNestedStruct {
                StructField = new TestService.TestStruct {
                    IntField = 1,
                    StringField = "abc",
                    EnumField = TestService.TestEnum.Y,
                    ObjectField = new TestService.TestClass ("foo"),
                    ListField = new List<string> { "a" }
                },
                IntField = 2
            };
            var data = Encode (value).ToHexString ();
            var decodeResult = (TestService.TestNestedStruct)Encoder.Decode (
                data.ToByteString (), TypeSpec.Create (typeof(TestService.TestNestedStruct)));
            Assert.AreEqual (1, decodeResult.StructField.IntField);
            Assert.AreEqual ("abc", decodeResult.StructField.StringField);
            Assert.AreEqual (2, decodeResult.IntField);
        }

        [Test]
        public void ListWithNullableElements ()
        {
            var spec = TypeSpec.Create (typeof(IList<int?>), false, null, "test");
            var value = new List<int?> { 1, null, 3 };
            var data = Encoder.Encode (value, spec).ToHexString ();
            var decodeResult = (IList<int?>)Encoder.Decode (data.ToByteString (), spec);
            CollectionAssert.AreEqual (value, decodeResult);
        }

        [Test]
        public void NullableElementIsAPresenceBoolFollowedByTheValue ()
        {
            var spec = TypeSpec.Create (typeof(IList<int?>), false, null, "test");
            var data = Encoder.Encode (new List<int?> { 1, null }, spec).ToHexString ();
            var items = Schema.KRPC.List.Parser.ParseFrom (data.ToByteString ()).Items;
            Assert.AreEqual (
                Encode (true).ToHexString () + Encode (1).ToHexString (),
                items [0].ToHexString ());
            Assert.AreEqual (Encode (false).ToHexString (), items [1].ToHexString ());
        }

        [Test]
        public void ListWithElementsThatAreNotNullable ()
        {
            // A collection whose elements are not nullable carries no presence bool, so the
            // interface it is declared with encodes as the type it is
            var spec = TypeSpec.Create (typeof(IList<int>));
            var value = new List<int> { 1, 2, 3 };
            Assert.AreEqual (
                Encode (value).ToHexString (), Encoder.Encode (value, spec).ToHexString ());
        }

        [Test]
        public void NullableElementsAreFoundInTheTypeAlone ()
        {
            // A List<int?> holds a nullable element whatever the spec was built from, so one
            // built from the type alone writes the presence bool
            var spec = TypeSpec.Create (typeof(IList<int?>), false, null, "test");
            var value = new List<int?> { 1, null };
            Assert.AreEqual (
                Encoder.Encode (value, spec).ToHexString (), Encode (value).ToHexString ());
        }

        [Test]
        public void DictionaryWithNullableValues ()
        {
            var spec = TypeSpec.Create (
                typeof(IDictionary<string,TestService.TestClass>), false,
                new [] { new [] { Position.Value } }, "test");
            var obj = new TestService.TestClass ("foo");
            var value = new Dictionary<string,TestService.TestClass> {
                { "a", obj }, { "b", null }
            };
            var data = Encoder.Encode (value, spec).ToHexString ();
            var decodeResult =
                (IDictionary<string,TestService.TestClass>)Encoder.Decode (data.ToByteString (), spec);
            Assert.AreSame (obj, decodeResult ["a"]);
            Assert.IsNull (decodeResult ["b"]);
        }

        [Test]
        public void TupleWithANullableItem ()
        {
            var spec = TypeSpec.Create (
                typeof(Tuple<int,TestService.TestClass>), false,
                new [] { new [] { Position.Item2 } }, "test");
            var data = Encoder.Encode (
                Tuple.Create (42, (TestService.TestClass)null), spec).ToHexString ();
            var decodeResult =
                (Tuple<int,TestService.TestClass>)Encoder.Decode (data.ToByteString (), spec);
            Assert.AreEqual (42, decodeResult.Item1);
            Assert.IsNull (decodeResult.Item2);
        }

        [Test]
        public void NestedListWithNullableElements ()
        {
            var spec = TypeSpec.Create (
                typeof(IList<IList<TestService.TestClass>>), false,
                new [] { new [] { Position.Element, Position.Element } }, "test");
            var obj = new TestService.TestClass ("foo");
            var value = new List<IList<TestService.TestClass>> {
                new List<TestService.TestClass> { obj, null }
            };
            var data = Encoder.Encode (value, spec).ToHexString ();
            var decodeResult =
                (IList<IList<TestService.TestClass>>)Encoder.Decode (data.ToByteString (), spec);
            Assert.AreSame (obj, decodeResult [0] [0]);
            Assert.IsNull (decodeResult [0] [1]);
        }

        [Test]
        public void StructWithNullableFields ()
        {
            var obj = new TestService.TestClass ("foo");
            var value = new TestService.TestNullableStruct {
                IntField = 42,
                NullableIntField = 3,
                NullableEnumField = TestService.TestEnum.Y,
                NullableStringField = "abc",
                NullableObjectField = obj
            };
            var data = Encode (value).ToHexString ();
            var decodeResult = (TestService.TestNullableStruct)Encoder.Decode (
                data.ToByteString (), TypeSpec.Create (typeof(TestService.TestNullableStruct)));
            Assert.AreEqual (42, decodeResult.IntField);
            Assert.AreEqual (3, decodeResult.NullableIntField);
            Assert.AreEqual (TestService.TestEnum.Y, decodeResult.NullableEnumField);
            Assert.AreEqual ("abc", decodeResult.NullableStringField);
            Assert.AreSame (obj, decodeResult.NullableObjectField);
        }

        [Test]
        public void StructWithNullFields ()
        {
            var value = new TestService.TestNullableStruct { IntField = 42 };
            var data = Encode (value).ToHexString ();
            var decodeResult = (TestService.TestNullableStruct)Encoder.Decode (
                data.ToByteString (), TypeSpec.Create (typeof(TestService.TestNullableStruct)));
            Assert.AreEqual (42, decodeResult.IntField);
            Assert.IsNull (decodeResult.NullableIntField);
            Assert.IsNull (decodeResult.NullableEnumField);
            Assert.IsNull (decodeResult.NullableStringField);
            Assert.IsNull (decodeResult.NullableObjectField);
        }

        [Test]
        public void NullableFieldIsAPresenceBoolFollowedByTheValue ()
        {
            var value = new TestService.TestNullableStruct { IntField = 42, NullableIntField = 3 };
            var data = Encode (value).ToHexString ();
            var items = Schema.KRPC.Tuple.Parser.ParseFrom (data.ToByteString ()).Items;
            Assert.AreEqual (Encode (42).ToHexString (), items [0].ToHexString ());
            Assert.AreEqual (
                Encode (true).ToHexString () + Encode (3).ToHexString (),
                items [1].ToHexString ());
            Assert.AreEqual (Encode (false).ToHexString (), items [2].ToHexString ());
        }

        [Test]
        public void EncodeStructWithNullField ()
        {
            var value = new TestService.TestStruct {
                IntField = 42,
                StringField = null,
                EnumField = TestService.TestEnum.X,
                ObjectField = new TestService.TestClass ("foo"),
                ListField = new List<string> ()
            };
            Assert.Throws<ServiceException> (() => Encode (value));
        }

        [Test]
        public void EncodeNullListElementThatIsNotNullable ()
        {
            var spec = TypeSpec.Create (typeof(IList<string>));
            var value = new List<string> { "abc", null };
            var exn = Assert.Throws<ServiceException> (() => Encoder.Encode (value, spec));
            StringAssert.Contains ("An element", exn.Message);
            StringAssert.Contains ("the element is not nullable", exn.Message);
        }

        [Test]
        public void EncodeNullSetElement ()
        {
            var value = new HashSet<string> { "abc", null };
            var exn = Assert.Throws<ServiceException> (() => Encode (value));
            StringAssert.Contains ("a set element cannot be null", exn.Message);
        }

        [Test]
        public void EncodeNullDictionaryValueThatIsNotNullable ()
        {
            var value = new Dictionary<string,string> { { "a", null } };
            var exn = Assert.Throws<ServiceException> (() => Encode (value));
            StringAssert.Contains ("A value", exn.Message);
            StringAssert.Contains ("the value is not nullable", exn.Message);
        }

        [Test]
        public void EncodeNullTupleItemThatIsNotNullable ()
        {
            var value = Tuple.Create (42, (string)null);
            var exn = Assert.Throws<ServiceException> (() => Encode (value));
            StringAssert.Contains ("Item 2", exn.Message);
            StringAssert.Contains ("the item is not nullable", exn.Message);
        }

        [Test]
        public void EncodeAfterAFailedEncode ()
        {
            // The presence bool of the inner list is written before the inner list fails
            var spec = TypeSpec.Create (
                typeof(IList<IList<string>>), false, new [] { new [] { Position.Element } }, "test");
            var value = new List<IList<string>> { new List<string> { "abc" } };
            var expected = Encoder.Encode (value, spec).ToHexString ();
            var invalid = new List<IList<string>> { new List<string> { "abc", null } };
            Assert.Throws<ServiceException> (() => Encoder.Encode (invalid, spec));
            Assert.AreEqual (expected, Encoder.Encode (value, spec).ToHexString ());
        }

        [Test]
        public void DecodeClassIdZeroInsideAValue ()
        {
            // A class value of id 0 is rejected at every position, so a null reaches a
            // service only where the position holding it declares one
            var list = new Schema.KRPC.List ();
            list.Items.Add (IdZero);
            AssertIdZeroRejected (list.ToByteString (), typeof(IList<TestService.TestClass>));
            var set = new Schema.KRPC.Set ();
            set.Items.Add (IdZero);
            AssertIdZeroRejected (set.ToByteString (), typeof(HashSet<TestService.TestClass>));
            var dictionary = new Schema.KRPC.Dictionary ();
            dictionary.Entries.Add (new Schema.KRPC.DictionaryEntry { Key = Encode ("a"), Value = IdZero });
            AssertIdZeroRejected (dictionary.ToByteString (), typeof(IDictionary<string,TestService.TestClass>));
            AssertIdZeroRejected (Items (Encode (42), IdZero), typeof(Tuple<int,TestService.TestClass>));
        }

        // An object whose id is 0, written explicitly
        static readonly ByteString IdZero = "0800".ToByteString ();

        static ByteString Items (params ByteString[] items)
        {
            var tuple = new Schema.KRPC.Tuple ();
            tuple.Items.Add (items);
            return tuple.ToByteString ();
        }

        static void AssertIdZeroRejected (Google.Protobuf.ByteString data, Type type)
        {
            var exn = Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data, TypeSpec.Create (type)));
            StringAssert.Contains ("0 is not an object identifier", exn.Message);
        }

        [Test]
        public void DecodeStructWithMissingFields ()
        {
            var data = Encode (Tuple.Create (42, "abc")).ToHexString ();
            Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data.ToByteString (), TypeSpec.Create (typeof(TestService.TestStruct))));
        }

        [Test]
        public void DecodeStructWithAnObjectFieldOfIdZero ()
        {
            var data = Items (
                Encode (42), Encode ("abc"), Encode (TestService.TestEnum.Z), IdZero, Encode (new List<string> ()));
            var exn = Assert.Throws<ArgumentException> (
                () => Encoder.Decode (data, TypeSpec.Create (typeof(TestService.TestStruct))));
            StringAssert.Contains ("0 is not an object identifier", exn.Message);
        }

        [Test]
        public void DecodeStructWithExtraFields ()
        {
            // A client generated against a newer definition of the structure sends the
            // fields that were appended to it, which are ignored
            var value = new TestService.TestStruct {
                IntField = 42,
                StringField = "abc",
                EnumField = TestService.TestEnum.Z,
                ObjectField = new TestService.TestClass ("foo"),
                ListField = new List<string> { "a" }
            };
            var extended = Tuple.Create (
                value.IntField, value.StringField, value.EnumField, value.ObjectField,
                value.ListField, "an appended field");
            var data = Encode (extended).ToHexString ();
            var decodeResult = (TestService.TestStruct)Encoder.Decode (
                data.ToByteString (), TypeSpec.Create (typeof(TestService.TestStruct)));
            Assert.AreEqual (value.IntField, decodeResult.IntField);
            Assert.AreEqual (value.StringField, decodeResult.StringField);
            Assert.AreEqual (value.EnumField, decodeResult.EnumField);
            CollectionAssert.AreEqual (value.ListField, decodeResult.ListField);
        }
    }
}
