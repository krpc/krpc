using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server.ProtocolBuffers;
using KRPC.Service;
using KRPC.Settings;
using NUnit.Framework;
using KRPCGameScene = KRPC.Service.KRPC.GameScene;
using ProcedureInfo = KRPC.Service.KRPC.ProcedureInfo;
using PropertyInfo = KRPC.Service.KRPC.PropertyInfo;
using TypeCode = KRPC.Service.KRPC.TypeCode;

namespace KRPC.Test.Service.KRPC
{
    [TestFixture]
    public class KRPCTest
    {
        [SetUp]
        public void SetUp ()
        {
            new Core (new SettingsStore (new Configuration ()));
        }

        [Test]
        public void GetVersion ()
        {
            Core.Instance.Version = null;
            var status = global::KRPC.Service.KRPC.KRPC.GetStatus ();
            Assert.AreEqual ("unknown", status.Version);

            Core.Instance.Version = "1.2.3";
            status = global::KRPC.Service.KRPC.KRPC.GetStatus ();
            Assert.AreEqual ("1.2.3", status.Version);
        }

        [Test]
        public void GetStatusSettings ()
        {
            var config = Core.Instance.Configuration;
            config.MaxCallWait = 1234;
            var settings = global::KRPC.Service.KRPC.KRPC.GetStatus ().Settings;
            Assert.AreEqual (1234, settings.MaxCallWait);
            Assert.AreEqual (config.MaxTimePerFrame, settings.MaxTimePerFrame);
            Assert.AreEqual (config.TargetFrameRate, settings.TargetFrameRate);
            Assert.AreEqual (config.TickHoldTimeout, settings.TickHoldTimeout);
        }

        // The services in the message GetServices encodes
        static Google.Protobuf.Collections.RepeatedField<Schema.KRPC.Service> ServicesMessage ()
        {
            return Schema.KRPC.Services.Parser.ParseFrom (
                global::KRPC.Service.KRPC.KRPC.GetServices ()).Services_;
        }

        [Test]
        public void GetServices ()
        {
            Assert.AreEqual (10, ServicesMessage ().Count);

            var service = global::KRPC.Service.Services.Instance.Signatures ["KRPC"];
            Assert.AreEqual (183, service.Procedures.Count);
            Assert.AreEqual (2, service.Classes.Count);
            Assert.AreEqual (2, service.Enumerations.Count);

            int foundProcedures = 0;
            foreach (var proc in service.Procedures.Values) {
                if (proc.Name == "GetClientID") {
                    MessageAssert.HasReturnType (proc, typeof(byte[]));
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "GetClientName") {
                    MessageAssert.HasReturnType (proc, typeof(string));
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "GetStatus") {
                    MessageAssert.HasReturnType (proc, typeof(global::KRPC.Service.KRPC.ServerStatus));
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "GetServices") {
                    MessageAssert.HasReturnType (proc, typeof(byte[]));
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "AddStream") {
                    MessageAssert.HasReturnType (proc, typeof(ulong));
                    MessageAssert.HasParameters (proc, 1);
                    MessageAssert.HasParameter (proc, 0, typeof (global::KRPC.Service.Call), "call");
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "SetStreamRate") {
                    MessageAssert.HasNoReturnType(proc);
                    MessageAssert.HasParameters(proc, 2);
                    MessageAssert.HasParameter(proc, 0, typeof(ulong), "id");
                    MessageAssert.HasParameter(proc, 1, typeof(float), "rate");
                    MessageAssert.HasDocumentation(proc);
                } else if (proc.Name == "RemoveStream") {
                    MessageAssert.HasNoReturnType (proc);
                    MessageAssert.HasParameters (proc, 1);
                    MessageAssert.HasParameter (proc, 0, typeof(ulong), "id");
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "HoldTick") {
                    MessageAssert.HasNoReturnType (proc);
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "ReleaseTick") {
                    MessageAssert.HasNoReturnType (proc);
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "NextTick") {
                    MessageAssert.HasNoReturnType (proc);
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "get_Clients") {
                    MessageAssert.HasReturnType (proc, typeof(IList<global::KRPC.Service.KRPC.ClientInfo>));
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "get_GameScene") {
                    MessageAssert.HasReturnType (proc, typeof(global::KRPC.Service.KRPC.GameScene));
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "set_GameScene") {
                    MessageAssert.HasNoReturnType (proc);
                    MessageAssert.HasParameters (proc, 1);
                    MessageAssert.HasParameter (proc, 0, typeof(global::KRPC.Service.KRPC.GameScene), "value");
                    MessageAssert.HasDocumentation (proc);
                } else if (proc.Name == "get_GameStateLoads") {
                    MessageAssert.HasReturnType (proc, typeof(uint));
                    MessageAssert.HasNoParameters (proc);
                    MessageAssert.HasDocumentation (proc);
                } else {
                    foundProcedures--;
                }
                foundProcedures++;
            }
            Assert.AreEqual (14, foundProcedures);

            bool foundEnumeration = false;
            foreach (var enumeration in service.Enumerations.Values) {
                if (enumeration.Name == "GameScene") {
                    foundEnumeration = true;
                    MessageAssert.HasDocumentation (enumeration,
                        "<doc>\n<summary>\nThe game scene. See <see cref=\"M:KRPC.GameScene\" />.\n</summary>\n</doc>");
                    MessageAssert.HasValues (enumeration, 10);
                    MessageAssert.HasValue (enumeration, 0, "SpaceCenter", 0,
                        "<doc>\n<summary>\nThe game scene showing the Kerbal Space Center buildings.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 1, "Flight", 1,
                        "<doc>\n<summary>\nThe game scene showing a vessel in flight (or on the launchpad/runway).\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 2, "TrackingStation", 2,
                        "<doc>\n<summary>\nThe tracking station.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 3, "EditorVAB", 3,
                        "<doc>\n<summary>\nThe Vehicle Assembly Building.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 4, "EditorSPH", 4,
                        "<doc>\n<summary>\nThe Space Plane Hangar.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 5, "MissionBuilder", 5,
                        "<doc>\n<summary>\nThe mission builder.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 6, "AstronautComplex", 6,
                        "<doc>\n<summary>\nThe astronaut complex. This is a pseudo-scene, shown when the\nastronaut complex facility is open within the space center scene.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 7, "MissionControl", 7,
                        "<doc>\n<summary>\nMission control. This is a pseudo-scene, shown when the\nmission control facility is open within the space center scene.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 8, "ResearchAndDevelopment", 8,
                        "<doc>\n<summary>\nResearch and development. This is a pseudo-scene, shown when the\nresearch and development facility is open within the space center scene.\n</summary>\n</doc>");
                    MessageAssert.HasValue (enumeration, 9, "Administration", 9,
                        "<doc>\n<summary>\nThe administration facility. This is a pseudo-scene, shown when the\nadministration facility is open within the space center scene.\n</summary>\n</doc>");
                }
            }
            Assert.IsTrue (foundEnumeration);

            int foundExceptions = 0;
            foreach (var exception in service.Exceptions.Values) {
                if (exception.Name == "InvalidOperationException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA method call was made to a method that is invalid\ngiven the current state of the object.\n</summary>\n</doc>");
                } else if (exception.Name == "ArgumentException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA method was invoked where at least one of the passed arguments does not\nmeet the parameter specification of the method.\n</summary>\n</doc>");
                } else if (exception.Name == "ArgumentNullException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA null reference was passed to a method that does not accept it as a valid argument.\n</summary>\n</doc>");
                } else if (exception.Name == "ArgumentOutOfRangeException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nThe value of an argument is outside the allowable range of values as defined by the invoked method.\n</summary>\n</doc>");
                } else if (exception.Name == "NullReferenceException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA value was null where its type does not allow one.\n</summary>\n</doc>");
                } else if (exception.Name == "KeyNotFoundException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA key was not found in a dictionary.\n</summary>\n</doc>");
                } else if (exception.Name == "IndexOutOfRangeException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nAn index was outside the bounds of a collection, string or array.\n</summary>\n</doc>");
                } else if (exception.Name == "DivideByZeroException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nAn integer was divided by zero.\n</summary>\n</doc>");
                } else if (exception.Name == "NotSupportedException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA method was invoked that is not supported.\n</summary>\n</doc>");
                } else if (exception.Name == "TimeoutException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nAn operation did not complete in the time allotted to it.\n</summary>\n</doc>");
                } else if (exception.Name == "OverflowException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nAn arithmetic or conversion operation overflowed.\n</summary>\n</doc>");
                } else if (exception.Name == "Error") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA general error, described by its message.\n</summary>\n</doc>");
                } else if (exception.Name == "ObjectDestroyedException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nThe game object that a service object refers to no longer exists,\nso the object cannot be used. For example, the part it represents\nwas destroyed, or the vessel it belongs to was recovered.\n</summary>\n<remarks>\nSee <see cref=\"T:KRPC.ObjectNotLoadedException\" /> for a game object that exists but is not\nloaded.\n</remarks>\n</doc>");
                } else if (exception.Name == "ObjectNotLoadedException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nThe game object that a service object refers to exists, but is not loaded.\nFor example, the game is loading, or the vessel carrying the part is unloaded.\n</summary>\n<remarks>\nSee <see cref=\"T:KRPC.ObjectDestroyedException\" /> for a game object that no longer exists.\n</remarks>\n</doc>");
                } else if (exception.Name == "UnsupportedSceneException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nThe procedure is not available in the current game scene.\n</summary>\n</doc>");
                } else if (exception.Name == "StreamRemovedException") {
                    MessageAssert.HasDocumentation (exception,
                        "<doc>\n<summary>\nA stream was removed by the server, e.g. an event that has finished.\n</summary>\n</doc>");
                }
                foundExceptions++;
            }
            Assert.AreEqual (16, foundExceptions);
        }

        [Test]
        public void GetServicesBuildsTheDefinitionsOnce ()
        {
            var services = global::KRPC.Service.KRPC.KRPC.GetServices ();
            Assert.AreSame (services, global::KRPC.Service.KRPC.KRPC.GetServices ());
            Assert.AreNotSame (services, new global::KRPC.Service.Services ().EncodedDefinitions);
        }

        [Test]
        public void GetServicesExceptionMappedTypes ()
        {
            var exceptions = global::KRPC.Service.Services.Instance.Signatures ["KRPC"].Exceptions.Values;
            Assert.AreEqual ("System.ArgumentException", exceptions.First (x => x.Name == "ArgumentException").MappedType);
            Assert.AreEqual ("System.Collections.Generic.KeyNotFoundException", exceptions.First (x => x.Name == "KeyNotFoundException").MappedType);
            Assert.AreEqual (string.Empty, exceptions.First (x => x.Name == "Error").MappedType);
            Assert.AreEqual (11, exceptions.Count (x => x.MappedType.Length > 0));
        }

        [Test]
        public void GetServicesIds ()
        {
            var services = ServicesMessage ();
            var krpc = services.First (x => x.Name == "KRPC");
            Assert.AreEqual (1, krpc.Id);
            Assert.AreEqual (2007570979, krpc.Procedures.First (x => x.Name == "GetStatus").Id);
            Assert.AreEqual (1234, services.First (x => x.Name == "TestService3Name").Id);
            var testService = services.First (x => x.Name == "TestService");
            Assert.AreEqual (global::KRPC.Service.AttributeUtils.GetId ("TestService", 0), testService.Id);
            var testClass = testService.Classes.First (x => x.Name == "TestClass");
            Assert.AreEqual (3, testClass.Methods.First (x => x.Name == "ObjectToString").Id);
            var signatures = global::KRPC.Service.Services.Instance.Signatures;
            foreach (var service in services)
                Assert.AreEqual (signatures [service.Name].Id, service.Id);
        }

        [Test]
        public void GetServicesTypeIds ()
        {
            var services = ServicesMessage ();
            var service3 = services.First (x => x.Name == "TestService3Name");
            Assert.AreEqual (20, service3.Classes.First (x => x.Name == "TestClassWithAnId3").Id);
            Assert.AreEqual (21, service3.Enumerations.First (x => x.Name == "TestEnumWithAnId3").Id);
            Assert.AreEqual (22, service3.Structs.First (x => x.Name == "TestStructWithAnId3").Id);
            Assert.AreEqual (23, service3.Exceptions.First (x => x.Name == "TestExceptionWithAnId3").Id);
            var signatures = global::KRPC.Service.Services.Instance.Signatures;
            foreach (var service in services) {
                var signature = signatures [service.Name];
                foreach (var cls in service.Classes)
                    Assert.AreEqual (signature.Classes [cls.Name].Id, cls.Id);
                foreach (var enumeration in service.Enumerations)
                    Assert.AreEqual (signature.Enumerations [enumeration.Name].Id, enumeration.Id);
                foreach (var str in service.Structs)
                    Assert.AreEqual (signature.Structs [str.Name].Id, str.Id);
                foreach (var exception in service.Exceptions)
                    Assert.AreEqual (signature.Exceptions [exception.Name].Id, exception.Id);
            }
        }

        // The id of each procedure, by the name a call gives it
        static IEnumerable<KeyValuePair<string, uint>> ProcedureIds (IList<ProcedureInfo> procedures, IList<PropertyInfo> properties)
        {
            return procedures.Select (x => new KeyValuePair<string, uint> (x.Procedure, x.Id)).Concat (properties.SelectMany (x => {
                var ids = new List<KeyValuePair<string, uint>> ();
                if (x.Getter.HasValue)
                    ids.Add (new KeyValuePair<string, uint> (x.Getter.Value.Procedure, x.Getter.Value.Id));
                if (x.Setter.HasValue)
                    ids.Add (new KeyValuePair<string, uint> (x.Setter.Value.Procedure, x.Setter.Value.Id));
                return ids;
            }));
        }

        [Test]
        public void ServicesMatchTheSignatures ()
        {
            var services = global::KRPC.Service.KRPC.KRPC.Services;
            var signatures = global::KRPC.Service.Services.Instance.Signatures;
            CollectionAssert.AreEqual (
                signatures.Keys.OrderBy (x => x, StringComparer.Ordinal), services.Select (x => x.Name));
            foreach (var service in services) {
                var signature = signatures [service.Name];
                Assert.AreEqual (signature.Id, service.Id);
                // Each procedure appears once, as a member of the service or of a class
                var ids = ProcedureIds (service.Procedures, service.Properties).Concat (
                    service.Classes.SelectMany (x => ProcedureIds (
                        x.Methods.Concat (x.StaticMethods).ToList (), x.Properties))).ToList ();
                CollectionAssert.AreEquivalent (signature.Procedures.Keys, ids.Select (x => x.Key));
                foreach (var id in ids)
                    Assert.AreEqual (signature.Procedures [id.Key].Id, id.Value);
                CollectionAssert.AreEqual (
                    signature.Classes.Keys.OrderBy (x => x, StringComparer.Ordinal), service.Classes.Select (x => x.Name));
                CollectionAssert.AreEqual (
                    signature.Enumerations.Keys.OrderBy (x => x, StringComparer.Ordinal), service.Enumerations.Select (x => x.Name));
                CollectionAssert.AreEqual (
                    signature.Structs.Keys.OrderBy (x => x, StringComparer.Ordinal), service.Structs.Select (x => x.Name));
                CollectionAssert.AreEqual (
                    signature.Exceptions.Keys.OrderBy (x => x, StringComparer.Ordinal), service.Exceptions.Select (x => x.Name));
            }
        }

        [Test]
        public void ServicesMembers ()
        {
            var service = global::KRPC.Service.KRPC.KRPC.Services.Single (x => x.Name == "TestService");
            CollectionAssert.IsOrdered (service.Procedures.Select (x => x.Name).ToList (), StringComparer.Ordinal);
            var procedure = service.Procedures.Single (x => x.Name == "ProcedureThreeArgsNoReturn");
            Assert.AreEqual ("ProcedureThreeArgsNoReturn", procedure.Procedure);
            CollectionAssert.AreEqual (new [] { "x", "y", "z" }, procedure.Parameters.Select (x => x.Name));
            Assert.AreEqual (TypeCode.SInt32, procedure.Parameters [1].Type.Kind);
            Assert.IsFalse (procedure.ReturnType.HasValue);
            Assert.AreEqual (TypeCode.String,
                service.Procedures.Single (x => x.Name == "ProcedureNoArgsReturns").ReturnType.Value.Kind);

            var both = service.Properties.Single (x => x.Name == "PropertyWithGetAndSet");
            Assert.AreEqual (TypeCode.String, both.Type.Kind);
            Assert.AreEqual ("get_PropertyWithGetAndSet", both.Getter.Value.Procedure);
            Assert.AreEqual (1, both.Getter.Value.Id);
            Assert.AreEqual ("set_PropertyWithGetAndSet", both.Setter.Value.Procedure);
            Assert.AreEqual (2, both.Setter.Value.Id);
            var getOnly = service.Properties.Single (x => x.Name == "PropertyWithGet");
            Assert.IsTrue (getOnly.Getter.HasValue);
            Assert.IsFalse (getOnly.Setter.HasValue);
            var setOnly = service.Properties.Single (x => x.Name == "PropertyWithSet");
            Assert.IsFalse (setOnly.Getter.HasValue);
            Assert.IsTrue (setOnly.Setter.HasValue);
            Assert.AreEqual (TypeCode.String, setOnly.Type.Kind);

            var cls = service.Classes.Single (x => x.Name == "TestClass");
            Assert.IsFalse (cls.Base.HasValue);
            CollectionAssert.AreEquivalent (
                new [] { KRPCGameScene.SpaceCenter, KRPCGameScene.Flight },
                cls.Methods.Single (x => x.Name == "FloatToString").GameScenes);
            // A method has no parameter for its instance
            var method = cls.Methods.Single (x => x.Name == "FloatToString");
            Assert.AreEqual ("TestClass_FloatToString", method.Procedure);
            CollectionAssert.AreEqual (new [] { "x" }, method.Parameters.Select (x => x.Name));
            var withDefault = cls.Methods.Single (x => x.Name == "IntToString").Parameters.Single ();
            Assert.IsTrue (withDefault.HasDefaultValue);
            Assert.IsFalse (withDefault.DefaultValueIsNull);
            Assert.AreEqual (42, Encoder.Decode (
                Google.Protobuf.ByteString.CopyFrom (withDefault.DefaultValue), TypeSpec.Create (typeof (int))));
            CollectionAssert.AreEqual (
                new [] { "StaticMethod", "StaticNullableMethod" }, cls.StaticMethods.Select (x => x.Name));

            var objectType = service.Procedures.Single (x => x.Name == "CreateTestObject").ReturnType.Value;
            Assert.AreEqual (TypeCode.Class, objectType.Kind);
            Assert.AreEqual ("TestService", objectType.Service);
            Assert.AreEqual ("TestClass", objectType.Name);
            Assert.AreEqual (service.Id, objectType.ServiceId);
            Assert.AreEqual (cls.Id, objectType.Id);
            var list = service.Procedures.Single (x => x.Name == "EchoNullableList");
            Assert.AreEqual (TypeCode.List, list.ReturnType.Value.Kind);
            Assert.AreEqual (TypeCode.String, list.ReturnType.Value.Types.Single ().Kind);
            Assert.AreEqual (TypeCode.Event,
                service.Procedures.Single (x => x.Name == "CreateEvent").ReturnType.Value.Kind);
        }

        [TestCase (GameScene.SpaceCenter, KRPCGameScene.SpaceCenter)]
        [TestCase (GameScene.Flight, KRPCGameScene.Flight)]
        [TestCase (GameScene.TrackingStation, KRPCGameScene.TrackingStation)]
        [TestCase (GameScene.EditorVAB, KRPCGameScene.EditorVAB)]
        [TestCase (GameScene.EditorSPH, KRPCGameScene.EditorSPH)]
        [TestCase (GameScene.MissionBuilder, KRPCGameScene.MissionBuilder)]
        [TestCase (GameScene.SpaceCenter | GameScene.AstronautComplex, KRPCGameScene.AstronautComplex)]
        [TestCase (GameScene.SpaceCenter | GameScene.MissionControl, KRPCGameScene.MissionControl)]
        [TestCase (GameScene.SpaceCenter | GameScene.ResearchAndDevelopment,
                   KRPCGameScene.ResearchAndDevelopment)]
        [TestCase (GameScene.SpaceCenter | GameScene.Administration, KRPCGameScene.Administration)]
        public void GetGameScene (GameScene scene, KRPCGameScene expected)
        {
            var previous = CallContext.GameScene;
            try {
                CallContext.GameScene = scene;
                Assert.AreEqual (expected, global::KRPC.Service.KRPC.KRPC.GameScene);
            } finally {
                CallContext.GameScene = previous;
            }
        }

        [Test]
        public void GetGameSceneWithNoScene ()
        {
            var previous = CallContext.GameScene;
            try {
                CallContext.GameScene = GameScene.None;
                var exn = Assert.Throws<global::KRPC.Service.KRPC.InvalidOperationException> (() => {
                    var unused = global::KRPC.Service.KRPC.KRPC.GameScene;
                });
                Assert.AreEqual ("Unknown game scene", exn.Message);
            } finally {
                CallContext.GameScene = previous;
            }
        }

        [Test]
        public void PauseUnpause ()
        {
            bool paused = false;
            global::KRPC.Service.CallContext.IsPaused = () => paused;
            global::KRPC.Service.CallContext.Pause = () => paused = true;
            global::KRPC.Service.CallContext.Unpause = () => paused = false;

            global::KRPC.Service.KRPC.KRPC.Paused = true;
            Assert.True (paused);
            Assert.True (global::KRPC.Service.KRPC.KRPC.Paused);

            global::KRPC.Service.KRPC.KRPC.Paused = false;
            Assert.False (paused);
            Assert.False (global::KRPC.Service.KRPC.KRPC.Paused);
        }
    }
}
