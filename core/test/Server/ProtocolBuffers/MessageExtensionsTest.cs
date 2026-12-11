using System.Collections.Generic;
using System.Linq;
using KRPC.Server.ProtocolBuffers;
using KRPC.Service;
using KRPC.Test.Service;
using KRPC.Service.Messages;
using NUnit.Framework;
using TypeCode = KRPC.Schema.KRPC.Type.Types.TypeCode;
using WireGameScene = KRPC.Schema.KRPC.Procedure.Types.GameScene;

namespace KRPC.Test.Server.ProtocolBuffers
{
    [TestFixture]
    public class MessageExtensionsTest
    {
        static IList<WireGameScene> Encode (GameScene scenes)
        {
            return MessageExtensions.ToProtobufMessage (global::KRPC.Service.KRPC.ProcedureInfo.GameScenesOf (scenes));
        }

        [Test]
        public void EncodeProcedureGameScenes ()
        {
            CollectionAssert.AreEqual (
                new [] { WireGameScene.Flight }, Encode (GameScene.Flight));
            CollectionAssert.AreEqual (
                new [] { WireGameScene.EditorVab, WireGameScene.EditorSph },
                Encode (GameScene.Editor));
            CollectionAssert.AreEqual (
                new [] { WireGameScene.SpaceCenter, WireGameScene.TrackingStation },
                Encode (GameScene.SpaceCenter | GameScene.TrackingStation));
            CollectionAssert.AreEqual (
                new [] { WireGameScene.SpaceCenter, WireGameScene.AstronautComplex },
                Encode (GameScene.SpaceCenter | GameScene.AstronautComplex));
        }

        static Schema.KRPC.Service EncodeService (string name)
        {
            return global::KRPC.Service.Services.Instance.Signatures [name].ToProtobufMessage ();
        }

        [Test]
        public void EncodeMultiTick ()
        {
            var service = EncodeService ("TestService");
            Assert.IsTrue (service.Procedures.Single (x => x.Name == "BlockingProcedureReturns").MultiTick);
            Assert.IsFalse (service.Procedures.Single (x => x.Name == "ProcedureNoArgsReturns").MultiTick);
            var property = service.Properties.Single (x => x.Name == "OperationProperty");
            Assert.IsTrue (property.Getter.MultiTick);
            Assert.IsTrue (property.Setter.MultiTick);
        }

        [Test]
        public void EncodeNotStreamable ()
        {
            var service = EncodeService ("TestServiceNotStreamable");
            Assert.IsTrue (service.Procedures.Single (x => x.Name == "NotStreamable").NotStreamable);
            Assert.IsFalse (service.Procedures.Single (x => x.Name == "Streamable").NotStreamable);
            var property = service.Properties.Single (x => x.Name == "GetterProperty");
            Assert.IsTrue (property.Getter.NotStreamable);
            Assert.IsFalse (property.Setter.NotStreamable);
            Assert.IsTrue (EncodeService ("TestService").Procedures.Single (x => x.Name == "CreateEvent").NotStreamable);
        }

        [TestCase ("Available", true, "")]
        [TestCase ("Number", true, "TestMod")]
        [TestCase ("AllModsProcedure", false, "TestMod and OtherTestMod")]
        [TestCase ("AnyModProcedure", false, "OtherTestMod or TestMod")]
        public void EncodeRequiredMods (string name, bool property, string mods)
        {
            var service = EncodeService ("TestServiceMod");
            var requirements = property
                ? service.Properties.Single (x => x.Name == name).Getter.RequiredMods
                : service.Procedures.Single (x => x.Name == name).RequiredMods;
            var wire = requirements.Select (x => string.Join (" and ", x.Mods.ToArray ())).ToArray ();
            Assert.AreEqual (mods, string.Join (" or ", wire));
        }

        [Test]
        public void EncodeIds ()
        {
            var service = EncodeService ("TestService3Name");
            Assert.AreEqual (1234, service.Id);
            var baseClass = service.Classes.Single (x => x.Name == "TestBaseClass3");
            Assert.AreEqual (10, baseClass.Methods.Single (x => x.Name == "BaseMethod").Id);
            Assert.AreEqual (20, service.Classes.Single (x => x.Name == "TestClassWithAnId3").Id);
            Assert.AreEqual (21, service.Enumerations.Single (x => x.Name == "TestEnumWithAnId3").Id);
            Assert.AreEqual (22, service.Structs.Single (x => x.Name == "TestStructWithAnId3").Id);
            Assert.AreEqual (23, service.Exceptions.Single (x => x.Name == "TestExceptionWithAnId3").Id);
            var error = new Error ("ServiceName", "ExceptionName", 12, 13, "Description", string.Empty).ToProtobufMessage ();
            Assert.AreEqual (12, error.ServiceId);
            Assert.AreEqual (13, error.ExceptionId);
        }

        [Test]
        public void EncodeTypeIds ()
        {
            var type = TypeSpec.Create (typeof(global::KRPC.Test.Service.TestClassWithAnId3)).ToProtobufMessage ();
            Assert.AreEqual ("TestService3Name", type.Service);
            Assert.AreEqual ("TestClassWithAnId3", type.Name);
            Assert.AreEqual (1234, type.ServiceId);
            Assert.AreEqual (20, type.Id);
            var list = TypeSpec.Create (typeof(System.Collections.Generic.IList<global::KRPC.Test.Service.TestEnumWithAnId3>)).ToProtobufMessage ();
            Assert.AreEqual (21, list.Types_ [0].Id);
            Assert.AreEqual (0, list.Id);
            Assert.AreEqual (0, TypeSpec.Create (typeof(int)).ToProtobufMessage ().ServiceId);
        }

        static IEnumerable<TestCaseData> TypeCodes ()
        {
            yield return new TestCaseData (typeof(double), TypeCode.Double);
            yield return new TestCaseData (typeof(float), TypeCode.Float);
            yield return new TestCaseData (typeof(int), TypeCode.Sint32);
            yield return new TestCaseData (typeof(long), TypeCode.Sint64);
            yield return new TestCaseData (typeof(uint), TypeCode.Uint32);
            yield return new TestCaseData (typeof(ulong), TypeCode.Uint64);
            yield return new TestCaseData (typeof(bool), TypeCode.Bool);
            yield return new TestCaseData (typeof(string), TypeCode.String);
            yield return new TestCaseData (typeof(byte[]), TypeCode.Bytes);
            yield return new TestCaseData (typeof(TestClassWithAnId3), TypeCode.Class);
            yield return new TestCaseData (typeof(TestEnumWithAnId3), TypeCode.Enumeration);
            yield return new TestCaseData (typeof(TestStructWithAnId3), TypeCode.Struct);
            yield return new TestCaseData (typeof(KRPC.Service.Event), TypeCode.Event);
            yield return new TestCaseData (typeof(KRPC.Service.Call), TypeCode.ProcedureCall);
            yield return new TestCaseData (typeof(System.Tuple<int, string>), TypeCode.Tuple);
            yield return new TestCaseData (typeof(IList<int>), TypeCode.List);
            yield return new TestCaseData (typeof(HashSet<int>), TypeCode.Set);
            yield return new TestCaseData (typeof(IDictionary<string, int>), TypeCode.Dictionary);
        }

        [TestCaseSource (nameof (TypeCodes))]
        public void EncodeTypeCode (System.Type type, TypeCode code)
        {
            var wire = TypeSpec.Create (type).ToProtobufMessage ();
            Assert.AreEqual (code, wire.Code);
            Assert.IsFalse (wire.Nullable);
        }

        [Test]
        public void EncodeTypeNames ()
        {
            var type = TypeSpec.Create (typeof(TestStructWithAnId3)).ToProtobufMessage ();
            Assert.AreEqual ("TestService3Name", type.Service);
            Assert.AreEqual ("TestStructWithAnId3", type.Name);
            Assert.AreEqual (22, type.Id);
            var enumeration = TypeSpec.Create (typeof(TestEnumWithAnId3)).ToProtobufMessage ();
            Assert.AreEqual ("TestService3Name", enumeration.Service);
            Assert.AreEqual ("TestEnumWithAnId3", enumeration.Name);
            Assert.AreEqual (string.Empty, TypeSpec.Create (typeof(int)).ToProtobufMessage ().Name);
        }

        [Test]
        public void EncodeCollectionTypes ()
        {
            var tuple = TypeSpec.Create (typeof(System.Tuple<int, string>)).ToProtobufMessage ();
            Assert.AreEqual (new [] { TypeCode.Sint32, TypeCode.String }, tuple.Types_.Select (x => x.Code));
            var dictionary = TypeSpec.Create (typeof(IDictionary<string, IList<double>>)).ToProtobufMessage ();
            Assert.AreEqual (TypeCode.String, dictionary.Types_ [0].Code);
            Assert.AreEqual (TypeCode.List, dictionary.Types_ [1].Code);
            Assert.AreEqual (TypeCode.Double, dictionary.Types_ [1].Types_ [0].Code);
            Assert.AreEqual (0, TypeSpec.Create (typeof(int)).ToProtobufMessage ().Types_.Count);
        }

        [Test]
        public void EncodeNullableType ()
        {
            var wire = TypeSpec.Create (typeof(string), true, null, "x").ToProtobufMessage ();
            Assert.AreEqual (TypeCode.String, wire.Code);
            Assert.IsTrue (wire.Nullable);
        }

        [Test]
        public void EncodeClassBase ()
        {
            var classes = EncodeService ("TestService3Name").Classes;
            Assert.IsNull (classes.Single (x => x.Name == "TestBaseClass3").Base);
            var derived = classes.Single (x => x.Name == "TestDerivedClass3").Base;
            Assert.AreEqual ("TestService3Name", derived.Service);
            Assert.AreEqual ("TestBaseClass3", derived.Name);
        }

        [Test]
        public void EncodeProcedureGameScenesAll ()
        {
            CollectionAssert.IsEmpty (Encode (GameScene.All));
        }

        [Test]
        public void EncodeProcedureResultWithValue ()
        {
            var result = new ProcedureResult ();
            result.Spec = TypeSpec.Create (typeof(int));
            result.Value = 42;
            var wire = result.ToProtobufMessage ();
            Assert.IsFalse (wire.IsNull);
            Assert.Greater (wire.Value.Length, 0);
        }

        [Test]
        public void EncodeProcedureResultWithEncodedValue ()
        {
            var result = new ProcedureResult ();
            result.Spec = TypeSpec.Create (typeof(int));
            result.Value = 42;
            result.EncodedValue = Encoder.Encode (43, result.Spec);
            Assert.AreEqual (result.EncodedValue, result.ToProtobufMessage ().Value);
            result.Value = 44;
            Assert.AreEqual (Encoder.Encode (44, result.Spec), result.ToProtobufMessage ().Value);
        }

        [Test]
        public void EncodeProcedureResultWithNullValue ()
        {
            var result = new ProcedureResult ();
            result.Value = null;
            var wire = result.ToProtobufMessage ();
            Assert.IsTrue (wire.IsNull);
            Assert.AreEqual (0, wire.Value.Length);
        }

        static Schema.KRPC.Parameter EncodeParameter (string procedure, int position)
        {
            return EncodeService ("TestService").Procedures.Single (x => x.Name == procedure).Parameters [position];
        }

        [Test]
        public void EncodeParameterWithNoDefault ()
        {
            var wire = EncodeParameter ("ProcedureThreeOptionalArgsNoReturn", 0);
            Assert.IsFalse (wire.HasDefaultValue);
            Assert.IsFalse (wire.DefaultValueIsNull);
            Assert.AreEqual (0, wire.DefaultValue.Length);
        }

        [Test]
        public void EncodeParameterWithValueDefault ()
        {
            var wire = EncodeParameter ("ProcedureThreeOptionalArgsNoReturn", 2);
            Assert.IsTrue (wire.HasDefaultValue);
            Assert.IsFalse (wire.DefaultValueIsNull);
            Assert.AreEqual (
                Encoder.Encode (42, TypeSpec.Create (typeof(int))), wire.DefaultValue);
        }

        [Test]
        public void EncodeParameterWithNullDefault ()
        {
            var wire = EncodeParameter ("ProcedureOptionalNullArg", 0);
            Assert.IsTrue (wire.HasDefaultValue);
            Assert.IsTrue (wire.DefaultValueIsNull);
            Assert.AreEqual (0, wire.DefaultValue.Length);
        }

        [Test]
        public void DecodeArgumentWithValue ()
        {
            var argument = new Schema.KRPC.Argument ();
            argument.Position = 0;
            argument.Value = Encoder.Encode ("foo", TypeSpec.Create (typeof(string)));
            var message = argument.ToMessage (TypeSpec.Create (typeof(string)));
            Assert.AreEqual ("foo", message.Value);
        }

        [Test]
        public void DecodeArgumentWithNull ()
        {
            var argument = new Schema.KRPC.Argument ();
            argument.Position = 0;
            argument.IsNull = true;
            var message = argument.ToMessage (TypeSpec.Create (typeof(string)));
            Assert.IsNull (message.Value);
        }

        static Schema.KRPC.Request Request (string procedure, params object[] values)
        {
            var services = global::KRPC.Service.Services.Instance;
            var signature = services.GetProcedureSignature (new ProcedureCall ("TestService", procedure));
            var call = new Schema.KRPC.ProcedureCall { Service = "TestService", Procedure = procedure };
            for (int i = 0; i < values.Length; i++)
                call.Arguments.Add (new Schema.KRPC.Argument {
                    Position = (uint)i,
                    Value = Encoder.Encode (values [i], signature.Parameters [i].Spec)
                });
            var request = new Schema.KRPC.Request { Id = 3 };
            request.Calls.Add (call);
            return request;
        }

        [Test]
        public void DecodeValuesOffTheGameThread ()
        {
            var list = new List<string> { "a", "b", "c" };
            var request = Request ("EchoList", list).ToMessageOffGameThread ();
            Assert.AreEqual (3, request.Id);
            var argument = request.Calls [0].Arguments [0];
            Assert.IsNull (argument.Encoded);
            CollectionAssert.AreEqual (list, (IList<string>)argument.Value);
            Assert.IsNull (request.Calls [0].Encoded);
        }

        [Test]
        public void LeaveObjectsForTheGameThread ()
        {
            var obj = new TestService.TestClass ("foo");
            var request = Request ("EchoTestObject", obj).ToMessageOffGameThread ();
            var argument = request.Calls [0].Arguments [0];
            Assert.IsNotNull (argument.Encoded);
            Assert.IsNull (argument.Value);
            request.DecodeRemaining ();
            Assert.AreSame (obj, request.Calls [0].Arguments [0].Value);
            Assert.IsNull (request.Calls [0].Encoded);
        }

        [Test]
        public void DecodeAFailedCallAgainOnTheGameThread ()
        {
            var request = Request ("BlockingProcedureNoReturn", 1);
            request.Calls [0].Arguments [0].Value = Google.Protobuf.ByteString.CopyFrom (0xff);
            var decoded = request.ToMessageOffGameThread ();
            Assert.IsTrue (decoded.Calls [0].DecodeFailed);
            decoded.DecodeRemaining ();
            Assert.IsNotNull (decoded.Calls [0].DecodeException);
            Assert.AreEqual (
                request.ToMessage ().Calls [0].DecodeException.Message,
                decoded.Calls [0].DecodeException.Message);
        }

        // The message fields of the structure fields whose names differ
        static readonly IDictionary<string, string> messageFields = new Dictionary<string, string> {
            { "ProcedureInfo.Procedure", "Procedure_" },
            { "TypeInfo.Kind", "Code" },
            { "TypeInfo.Types", "Types_" }
        };

        [Test]
        public void TreeAgreesWithKRPCServices ()
        {
            var signatures = global::KRPC.Service.Services.Instance.Signatures;
            foreach (var service in global::KRPC.Service.KRPC.KRPC.Services)
                AssertAgree (service, signatures [service.Name].ToProtobufMessage (), service.Name);
        }

        // Assert that a structure value and a message hold the same values, field by field
        static void AssertAgree (object info, Google.Protobuf.IMessage message, string path)
        {
            var infoType = info.GetType ();
            var fields = new HashSet<string> ();
            foreach (var property in infoType.GetProperties ()) {
                string name;
                if (!messageFields.TryGetValue (infoType.Name + "." + property.Name, out name))
                    name = property.Name;
                fields.Add (name);
                var messageProperty = message.GetType ().GetProperty (name);
                Assert.IsNotNull (messageProperty, path + ": no message field for " + property.Name);
                AssertValuesAgree (property.GetValue (info), messageProperty.GetValue (message), path + "." + property.Name);
            }
            // Every field of the tree has a structure field
            foreach (var field in message.Descriptor.Fields.InDeclarationOrder ())
                Assert.IsTrue (fields.Contains (field.PropertyName), path + ": no structure field for " + field.Name);
        }

        static void AssertValuesAgree (object value, object messageValue, string path)
        {
            if (value == null) {
                Assert.IsTrue (messageValue == null || messageValue as string == string.Empty, path);
                return;
            }
            var bytes = value as byte[];
            if (bytes != null) {
                CollectionAssert.AreEqual (bytes, ((Google.Protobuf.ByteString)messageValue).ToByteArray (), path);
                return;
            }
            var list = value as System.Collections.IList;
            if (list != null) {
                var messageList = ((System.Collections.IEnumerable)messageValue).Cast<object> ().ToList ();
                Assert.AreEqual (list.Count, messageList.Count, path);
                for (int i = 0; i < list.Count; i++)
                    AssertValuesAgree (list [i], messageList [i], path + "[" + i + "]");
                return;
            }
            var message = messageValue as Google.Protobuf.IMessage;
            if (message != null) {
                AssertAgree (value, message, path);
                return;
            }
            // The type codes agree by value, and the game scenes by name, such as EditorVAB and
            // the generated EditorVab
            if (value is global::KRPC.Service.KRPC.TypeCode)
                Assert.AreEqual ((int)value, (int)(TypeCode)messageValue, path);
            else if (value.GetType ().IsEnum)
                Assert.That (messageValue.ToString (), Is.EqualTo (value.ToString ()).IgnoreCase, path);
            else
                Assert.AreEqual (value, messageValue, path);
        }
    }
}
