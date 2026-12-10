using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;
using NUnit.Framework;
using System.Text.Json;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class TypeUtilsTest
    {
        [TestCase ("IdentifierName")]
        [TestCase ("Foo123")]
        public void IsAValidIdentifier (string input)
        {
            Assert.IsTrue (ValidationUtils.IsAValidIdentifier (input));
        }

        [TestCase ("123Foo")]
        [TestCase ("")]
        [TestCase ("_Foo")]
        [TestCase ("Foo%")]
        [TestCase ("foo")]
        [TestCase ("Foo\n")]
        public void IsNotAValidIdentifier (string input)
        {
            Assert.IsFalse (ValidationUtils.IsAValidIdentifier (input));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(global::KRPC.Service.Event))]
        [TestCase (typeof(global::KRPC.Service.Messages.Services))]
        [TestCase (typeof(global::KRPC.Service.Messages.ProcedureCall))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(IDictionary<int,string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        [TestCase (typeof(IList<IDictionary<int,string>>))]
        [TestCase (typeof(IList<TestService.TestClass>))]
        [TestCase (typeof(IList<TestService.TestEnum>))]
        [TestCase (typeof(TestService.TestStruct))]
        [TestCase (typeof(TestService.TestNestedStruct))]
        [TestCase (typeof(IList<TestService.TestStruct>))]
        // A Nullable<T> is valid wherever T is, at a position that allows a null
        [TestCase (typeof(int?))]
        [TestCase (typeof(IList<int?>))]
        [TestCase (typeof(IDictionary<string,int?>))]
        [TestCase (typeof(Tuple<int?,string>))]
        [TestCase (typeof(IList<TestService.TestEnum?>))]
        public void IsAValidType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsAValidType (type));
        }

        [Test]
        public void SerializeNullableType ()
        {
            var spec = TypeSpec.Create (typeof(TestService.TestClass), true, null, null);
            Assert.AreEqual (
                "{\"code\":\"CLASS\",\"service\":\"TestService\",\"name\":\"TestClass\",\"nullable\":true}",
                JsonSerializer.Serialize (TypeUtils.SerializeType (spec)));
        }

        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IDictionary<double,string>))]
        [TestCase (typeof(IDictionary<TestService.TestClass,string>))]
        [TestCase (typeof(IList<TestService.TestEnumWithoutAttribute>))]
        [TestCase (typeof(IEnumerable<string>))]
        [TestCase (typeof(StructWithoutFields))]
        [TestCase (typeof(IList<StructWithoutFields>))]
        // A set element and a dictionary key are the two positions that cannot hold a null,
        // so a Nullable<T> at either one is not a type a service can declare
        [TestCase (typeof(HashSet<int?>))]
        [TestCase (typeof(IDictionary<int?,string>))]
        // Only the messages that the encoder carries are valid
        [TestCase (typeof(global::KRPC.Service.Messages.Argument))]
        [TestCase (typeof(global::KRPC.Service.Messages.Request))]
        [TestCase (typeof(IList<global::KRPC.Service.Messages.Response>))]
        public void IsNotAValidType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsAValidType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(int))]
        [TestCase (typeof(uint))]
        [TestCase (typeof(ulong))]
        [TestCase (typeof(long))]
        [TestCase (typeof(bool))]
        public void IsAValidKeyType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsAValidKeyType (type));
        }

        [TestCase (typeof(float))]
        [TestCase (typeof(double))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(IDictionary<int,string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        [TestCase (typeof(IList<IDictionary<int,string>>))]
        [TestCase (typeof(IList<TestService.TestClass>))]
        [TestCase (typeof(IList<TestService.TestEnum>))]
        [TestCase (typeof(IDictionary<double,string>))]
        [TestCase (typeof(IDictionary<TestService.TestClass,string>))]
        [TestCase (typeof(IList<TestService.TestEnumWithoutAttribute>))]
        [TestCase (typeof(IEnumerable<string>))]
        public void IsNotAValidKeyType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsAValidKeyType (type));
        }

        [TestCase (typeof(TestService.TestClass))]
        public void IsAClassType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsAClassType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(IDictionary<int,string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        public void IsNotAClassType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsAClassType (type));
        }

        [TestCase (typeof(TestService.TestEnum))]
        public void IsAnEnumType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsAnEnumType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(IDictionary<int,string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        public void IsNotAnEnumType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsAnEnumType (type));
        }

        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(IDictionary<int,string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        [TestCase (typeof(IList<IDictionary<int,string>>))]
        [TestCase (typeof(IList<TestService.TestClass>))]
        [TestCase (typeof(IList<TestService.TestEnum>))]
        public void IsACollectionType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsACollectionType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IDictionary<double,string>))]
        [TestCase (typeof(IDictionary<TestService.TestClass,string>))]
        [TestCase (typeof(IList<TestService.TestEnumWithoutAttribute>))]
        [TestCase (typeof(IEnumerable<string>))]
        public void IsNotACollectionType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsACollectionType (type));
        }

        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(IList<IDictionary<int,string>>))]
        [TestCase (typeof(IList<TestService.TestClass>))]
        [TestCase (typeof(IList<TestService.TestEnum>))]
        public void IsAListCollectionType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsAListCollectionType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IDictionary<int,string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        [TestCase (typeof(IDictionary<double,string>))]
        [TestCase (typeof(IDictionary<TestService.TestClass,string>))]
        [TestCase (typeof(IList<TestService.TestEnumWithoutAttribute>))]
        [TestCase (typeof(IEnumerable<string>))]
        public void IsNotAListCollectionType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsAListCollectionType (type));
        }

        [TestCase (typeof(IDictionary<int,string>))]
        public void IsADictionaryCollectionType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsADictionaryCollectionType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        [TestCase (typeof(IList<IDictionary<int,string>>))]
        [TestCase (typeof(IList<TestService.TestClass>))]
        [TestCase (typeof(IList<TestService.TestEnum>))]
        [TestCase (typeof(IDictionary<double,string>))]
        [TestCase (typeof(IDictionary<TestService.TestClass,string>))]
        [TestCase (typeof(IList<TestService.TestEnumWithoutAttribute>))]
        [TestCase (typeof(IEnumerable<string>))]
        public void IsNotADictionaryCollectionType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsADictionaryCollectionType (type));
        }

        [TestCase (typeof(Tuple<long>))]
        [TestCase (typeof(Tuple<long,int>))]
        [TestCase (typeof(Tuple<long,int,string>))]
        [TestCase (typeof(Tuple<int,int,int,int,int,int,int>))]
        public void IsATupleCollectionType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsATupleCollectionType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IList<string>))]
        [TestCase (typeof(IDictionary<int,string>))]
        [TestCase (typeof(HashSet<long>))]
        [TestCase (typeof(IList<IDictionary<int,string>>))]
        [TestCase (typeof(IList<TestService.TestClass>))]
        [TestCase (typeof(IList<TestService.TestEnum>))]
        [TestCase (typeof(IDictionary<double,string>))]
        [TestCase (typeof(IDictionary<TestService.TestClass,string>))]
        [TestCase (typeof(IList<TestService.TestEnumWithoutAttribute>))]
        [TestCase (typeof(IEnumerable<string>))]
        // Eight items nest a tuple in the last position
        [TestCase (typeof(Tuple<int,int,int,int,int,int,int,Tuple<int>>))]
        public void IsNotATupleCollectionType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsATupleCollectionType (type));
        }

        [TestCase (typeof(TestService), "TestService")]
        [TestCase (typeof(TestService2), "TestService2")]
        [TestCase (typeof(TestService3), "TestService3Name")]
        public void GetServiceName (Type type, string name)
        {
            Assert.AreEqual (name, AttributeUtils.GetServiceName (type));
        }

        [TestCase (typeof(TestService), 857051661)]
        [TestCase (typeof(TestService2), 333031042)]
        [TestCase (typeof(TestService3), 1234)]
        public void GetServiceId (Type type, int id)
        {
            Assert.AreEqual (id, AttributeUtils.GetServiceId(type));
        }

        [TestCase ("GetStatus", 0u, 2007570979u)]
        [TestCase ("SpaceCenter", 0u, 2640568483u)]
        [TestCase ("GetStatus", 42u, 42u)]
        public void GetId (string name, uint id, uint expected)
        {
            Assert.AreEqual (expected, AttributeUtils.GetId (name, id));
        }

        [Test]
        public void GetNullableOfAMemberWithoutAnAttribute ()
        {
            var exn = Assert.Throws<ArgumentException> (
                () => AttributeUtils.GetNullable (typeof(object).GetMethod ("ToString")));
            StringAssert.StartsWith ("member is not a kRPC procedure, method or property", exn.Message);
        }

        [Test]
        public void GetClassProcedureIds ()
        {
            var cls = typeof(ValidProcedureIds);
            Assert.DoesNotThrow (() => ValidationUtils.ValidateKRPCProcedureIds (cls));
            Assert.AreEqual (22, AttributeUtils.GetClassMethodId (cls, cls.GetMethod ("OwnMethod")));
            Assert.AreEqual (0, AttributeUtils.GetClassMethodId (cls, cls.GetMethod ("Method")));
            Assert.AreEqual (21, AttributeUtils.GetClassPropertyId (cls, cls.GetProperty ("Property"), false));
            Assert.AreEqual (0, AttributeUtils.GetClassPropertyId (cls, cls.GetProperty ("Property"), true));
        }

        [Test]
        public void GetClassMethodIdInheritedFromANonKRPCClass ()
        {
            var cls = typeof(ValidProcedureIds);
            var exn = Assert.Throws<ServiceException> (
                () => AttributeUtils.GetClassMethodId (cls, cls.GetMethod ("MethodWithAnId")));
            StringAssert.Contains ("is not a KRPCClass; set the id on", exn.Message);
        }

        [TestCase (typeof(ProcedureIdForAMissingMember), "for Missing does not name a member the class inherits")]
        [TestCase (typeof(ProcedureIdForAnOwnMethod), "for OwnMethod does not name a member the class inherits")]
        [TestCase (typeof(ProcedureIdForAMethodWithoutId), "for Method does not set Id")]
        [TestCase (typeof(ProcedureIdForAMethodWithGetterId), "for Method sets GetterId or SetterId, but the member is a method")]
        [TestCase (typeof(ProcedureIdForAPropertyWithId), "for Property sets Id, but the member is a property")]
        [TestCase (typeof(ProcedureIdForAPropertyWithoutIds), "for Property sets neither GetterId nor SetterId")]
        [TestCase (typeof(ProcedureIdForAMissingSetter), "for ReadOnlyProperty sets SetterId, but has no setter")]
        [TestCase (typeof(ProcedureIdOnABaseClass), "is applied to KRPC.Test.Service.ValidProcedureIds, a base of KRPC.Test.Service.ProcedureIdOnABaseClass that is not a KRPCClass")]
        [TestCase (typeof(ProcedureIdAppliedTwice), "for Method is applied more than once")]
        public void ValidateKRPCProcedureIds (Type cls, string message)
        {
            var exn = Assert.Throws<ServiceException> (() => ValidationUtils.ValidateKRPCProcedureIds (cls));
            StringAssert.Contains (message, exn.Message);
        }

        [TestCase (typeof(TestBaseClass3), null)]
        [TestCase (typeof(TestDerivedClass3), typeof(TestBaseClass3))]
        [TestCase (typeof(TestUnexposedDerivedClass3), typeof(TestFlightDerivedClass3))]
        [TestCase (typeof(TestGenericDerivedClass3), null)]
        public void GetClassBase (Type cls, Type baseType)
        {
            Assert.AreEqual (baseType, TypeUtils.GetClassBase (cls));
        }

        [TestCase (typeof(TestDerivedClass3))]
        [TestCase (typeof(TestGenericDerivedClass3))]
        public void ValidateKRPCClassInheritedMembers (Type cls)
        {
            Assert.DoesNotThrow (() => ValidationUtils.ValidateKRPCClassInheritedMembers (cls));
        }

        [TestCase (typeof(HidesABaseMethod), "KRPC.Test.Service.HidesABaseMethod.BaseMethod hides a member of the base class KRPC.Test.Service.TestBaseClass3; rename it")]
        [TestCase (typeof(HidesABaseProperty), "KRPC.Test.Service.HidesABaseProperty.BaseProperty hides a member")]
        [TestCase (typeof(HidesABasePropertyWithAMethod), "KRPC.Test.Service.HidesABasePropertyWithAMethod.BaseProperty hides a member")]
        [TestCase (typeof(HidesAVirtualMethod), "KRPC.Test.Service.HidesAVirtualMethod.VirtualMethod hides a member")]
        [TestCase (typeof(OverridesAMethod), "KRPC.Test.Service.OverridesAMethod.VirtualMethod overrides a member of the base class KRPC.Test.Service.TestBaseClass3; an exposed member cannot be overridden")]
        [TestCase (typeof(OverridesAMethodWithoutTheAttribute), "OverridesAMethodWithoutTheAttribute.VirtualMethod overrides a member")]
        [TestCase (typeof(OverridesAProperty), "OverridesAProperty.VirtualProperty overrides a member")]
        [TestCase (typeof(OverridesAPropertyWithoutTheAttribute), "OverridesAPropertyWithoutTheAttribute.VirtualProperty overrides a member")]
        [TestCase (typeof(HidesABasePropertyWithoutTheAttribute), "HidesABasePropertyWithoutTheAttribute.BaseProperty hides a member")]
        [TestCase (typeof(DerivesFromAClassThatOverridesAMethod), "OverridesAMethodInAnIntermediateClass.VirtualMethod overrides a member of the base class KRPC.Test.Service.TestBaseClass3")]
        [TestCase (typeof(OverridesAMethodOfTheBaseOfItsBase), "OverridesAMethodOfTheBaseOfItsBase.VirtualMethod overrides a member of the base class KRPC.Test.Service.TestDerivedClass3")]
        [TestCase (typeof(SharesTheNameOfABaseStaticMethod), "KRPC.Test.Service.SharesTheNameOfABaseStaticMethod.BaseStaticMethod shares its name with a static method of the base class KRPC.Test.Service.TestBaseClass3; rename it")]
        [TestCase (typeof(SharesTheNameOfABaseStaticMethodInAnIntermediateClass), "SharesTheNameOfABaseStaticMethod.BaseStaticMethod shares its name")]
        public void ValidateKRPCClassInheritedMembersHidden (Type cls, string message)
        {
            var exn = Assert.Throws<ServiceException> (() => ValidationUtils.ValidateKRPCClassInheritedMembers (cls));
            StringAssert.Contains (message, exn.Message);
        }

        [TestCase (typeof(TestService), GameScene.Flight)]
        [TestCase (typeof(TestService2), GameScene.All)]
        [TestCase (typeof(TestService3), GameScene.Editor)]
        public void GetServiceGameScene (Type type, GameScene gameScene)
        {
            Assert.AreEqual (gameScene, AttributeUtils.GetServiceGameScene (type));
        }

        [TestCase (typeof(TestService), "ProcedureAvailableInInheritedGameScene", GameScene.Flight)]
        [TestCase (typeof(TestService), "ProcedureAvailableInSpecifiedGameScene", GameScene.EditorVAB)]
        public void GetProcedureGameScene (Type service, string name, GameScene gameScene)
        {
            var serviceGameScene = AttributeUtils.GetServiceGameScene (service);
            var method = service.GetMethod(name);
            Assert.AreEqual (gameScene, AttributeUtils.GetProcedureGameScene (method, serviceGameScene));
        }

        [TestCase (typeof(TestService), "PropertyAvailableInInheritedGameScene", GameScene.Flight)]
        [TestCase (typeof(TestService), "PropertyAvailableInSpecifiedGameScene", GameScene.EditorVAB)]
        public void GetPropertyGameScene (Type service, string name, GameScene gameScene)
        {
            var serviceGameScene = AttributeUtils.GetServiceGameScene (service);
            var property = service.GetProperty(name);
            Assert.AreEqual (gameScene, AttributeUtils.GetPropertyGameScene (property, serviceGameScene));
        }

        [TestCase (typeof(TestService.TestClass), "TestService")]
        [TestCase (typeof(TestClass3), "TestService3Name")]
        [TestCase (typeof(TestTopLevelClass), "TestService")]
        public void GetClassServiceName (Type type, string name)
        {
            Assert.AreEqual (name, AttributeUtils.GetClassServiceName (type));
        }

        [TestCase (typeof(TestService), typeof(TestService.TestClass), GameScene.Flight | GameScene.SpaceCenter)]
        [TestCase (typeof(TestService3), typeof(TestClass3), GameScene.Editor)]
        public void GetClassGameScene (Type service, Type cls, GameScene gameScene)
        {
            Assert.AreEqual (gameScene, ClassGameScene (service, cls));
        }

        static GameScene ClassGameScene (Type service, Type cls)
        {
            var signatures = new Dictionary<string, ServiceSignature> ();
            var signature = new ServiceSignature (service, 0);
            signatures [signature.Name] = signature;
            return global::KRPC.Service.Scanner.Scanner.ResolveClassGameScene (signatures, cls);
        }

        [TestCase (typeof(TestService), typeof(TestService.TestClass), "MethodAvailableInInheritedGameScene", GameScene.Flight | GameScene.SpaceCenter)]
        [TestCase (typeof(TestService), typeof(TestService.TestClass), "MethodAvailableInSpecifiedGameScene", GameScene.EditorVAB)]
        public void GetClassMethodGameScene (Type service, Type cls, string name, GameScene gameScene)
        {
            var classGameScene = ClassGameScene (service, cls);
            var method = cls.GetMethod(name);
            Assert.AreEqual (gameScene, AttributeUtils.GetMethodGameScene (method, classGameScene));
        }

        [TestCase (typeof(TestService), typeof(TestService.TestClass), "ClassPropertyAvailableInInheritedGameScene", GameScene.Flight | GameScene.SpaceCenter)]
        [TestCase (typeof(TestService), typeof(TestService.TestClass), "ClassPropertyAvailableInSpecifiedGameScene", GameScene.EditorVAB)]
        public void GetClassPropertyGameScene (Type service, Type cls, string name, GameScene gameScene)
        {
            var classGameScene = ClassGameScene (service, cls);
            var property = cls.GetProperty(name);
            Assert.AreEqual (gameScene, AttributeUtils.GetPropertyGameScene (property, classGameScene));
        }

        [TestCase (typeof(TestService.TestEnum), "TestService")]
        public void GetEnumServiceName (Type type, string name)
        {
            Assert.AreEqual (name, AttributeUtils.GetEnumServiceName (type));
        }

        [TestCase (typeof(TestService.TestStruct))]
        [TestCase (typeof(TestService.TestNestedStruct))]
        public void IsAStructType (Type type)
        {
            Assert.IsTrue (TypeUtils.IsAStructType (type));
        }

        [TestCase (typeof(string))]
        [TestCase (typeof(long))]
        [TestCase (typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase (typeof(TestService.TestClass))]
        [TestCase (typeof(TestService.TestEnum))]
        [TestCase (typeof(StructWithoutFields))]
        [TestCase (typeof(IList<TestService.TestStruct>))]
        public void IsNotAStructType (Type type)
        {
            Assert.IsFalse (TypeUtils.IsAStructType (type));
        }

        [TestCase (typeof(TestService.TestStruct), "TestService")]
        [TestCase (typeof(TestService.TestNestedStruct), "TestService")]
        public void GetStructServiceName (Type type, string name)
        {
            Assert.AreEqual (name, AttributeUtils.GetStructServiceName (type));
        }

        [Test]
        public void GetStructFields ()
        {
            CollectionAssert.AreEqual (
                new [] { "IntField", "StringField", "EnumField", "ObjectField", "ListField" },
                TypeUtils.GetStructFields (typeof(TestService.TestStruct)).Select (x => x.Name).ToList ());
            CollectionAssert.AreEqual (
                new [] { "StructField", "IntField" },
                TypeUtils.GetStructFields (typeof(TestService.TestNestedStruct)).Select (x => x.Name).ToList ());
        }

        [TestCase (typeof(TestService.TestStruct))]
        [TestCase (typeof(TestService.TestNestedStruct))]
        public void ValidKRPCStruct (Type type)
        {
            Assert.DoesNotThrow (() => ValidationUtils.ValidateKRPCStruct (type));
        }

        [Test]
        public void ValidateKRPCStructWithoutTheAttribute ()
        {
            Assert.Throws<ArgumentException> (
                () => ValidationUtils.ValidateKRPCStruct (typeof(StructWithoutFields)));
        }

        // Structures whose fields break one of the rules. They do not carry the KRPCStruct
        // attribute, as the scanner finds every type that does and would report them for
        // every test in this assembly

        public struct StructWithoutFields
        {
            public int NotAField { get; set; }
        }

        public struct StructWithAnInvalidFieldType
        {
            [KRPCProperty]
            public TestService.TestEnumWithoutAttribute Field { get; set; }
        }

        public struct StructWithAFieldWithoutASetter
        {
            [KRPCProperty]
            public int Field {
                get { return 0; }
            }
        }

        public struct StructWithAStreamField
        {
            [KRPCProperty]
            public global::KRPC.Service.Messages.Stream Field { get; set; }
        }

        public struct StructWithStreamsInAListField
        {
            [KRPCProperty]
            public IList<global::KRPC.Service.Messages.Stream> Field { get; set; }
        }

        public struct StructWithAnEventField
        {
            [KRPCProperty]
            public global::KRPC.Service.Event Field { get; set; }
        }

        public struct StructWithACallField
        {
            [KRPCProperty]
            public Call Field { get; set; }
        }

        public struct StructWithAGameSceneField
        {
            [KRPCProperty (GameScene = GameScene.Flight)]
            public int Field { get; set; }
        }

        public struct StructWithANullableFieldThatCannotBeNull
        {
            [KRPCProperty (Nullable = true)]
            public int Field { get; set; }
        }

        public struct StructWithANullableEnumFieldThatCannotBeNull
        {
            [KRPCProperty (Nullable = true)]
            public TestService.TestEnum Field { get; set; }
        }

        [TestCase (typeof(StructWithoutFields))]
        [TestCase (typeof(StructWithAnInvalidFieldType))]
        [TestCase (typeof(StructWithAFieldWithoutASetter))]
        [TestCase (typeof(StructWithAGameSceneField))]
        [TestCase (typeof(StructWithAStreamField))]
        [TestCase (typeof(StructWithStreamsInAListField))]
        [TestCase (typeof(StructWithAnEventField))]
        [TestCase (typeof(StructWithACallField))]
        public void InvalidStructFields (Type type)
        {
            Assert.Throws<ServiceException> (() => ValidationUtils.ValidateStructFields (type));
        }

        // A field marked nullable whose type holds no null of its own

        [TestCase (typeof(StructWithANullableFieldThatCannotBeNull))]
        [TestCase (typeof(StructWithANullableEnumFieldThatCannotBeNull))]
        public void NullableStructFieldThatCannotBeNull (Type type)
        {
            Assert.Throws<ServiceException> (
                () => TypeUtils.GetStructFieldSpec (type, type.GetProperty ("Field")));
        }

        [TestCase (typeof(TestService.TestStruct))]
        [TestCase (typeof(TestService.TestNestedStruct))]
        [TestCase (typeof(TestService.TestNullableStruct))]
        [TestCase (typeof(TestService.TestTreeStruct))]
        [TestCase (typeof(TestService.TestObjectTreeStruct))]
        public void ValidStructFields (Type type)
        {
            Assert.DoesNotThrow (() => ValidationUtils.ValidateStructFields (type));
        }

        // Structures that hold themselves. They do not carry the KRPCStruct attribute, so the
        // check is given the structure types

        public struct RecursiveThroughAList
        {
            [KRPCProperty]
            public IList<RecursiveThroughAList> Field { get; set; }
        }

        public struct RecursiveThroughAListOfLists
        {
            [KRPCProperty]
            public IList<IList<RecursiveThroughAListOfLists>> Field { get; set; }
        }

        public struct RecursiveThroughATupleOfAList
        {
            [KRPCProperty]
            public Tuple<int, IList<RecursiveThroughATupleOfAList>> Field { get; set; }
        }

        public struct RecursiveThroughAListInAnotherStruct
        {
            [KRPCProperty]
            public RecursiveThroughAListInAnotherStructInner Field { get; set; }
        }

        public struct RecursiveThroughAListInAnotherStructInner
        {
            [KRPCProperty]
            public IList<RecursiveThroughAListInAnotherStruct> Field { get; set; }
        }

        public struct RecursiveThroughATuple
        {
            [KRPCProperty]
            public Tuple<int, RecursiveThroughATuple> Field { get; set; }
        }

        public struct RecursiveThroughASet
        {
            [KRPCProperty]
            public HashSet<RecursiveThroughASet> Field { get; set; }
        }

        public struct RecursiveThroughADictionary
        {
            [KRPCProperty]
            public IDictionary<string, RecursiveThroughADictionary> Field { get; set; }
        }

        public struct RecursiveThroughAListOfDictionaries
        {
            [KRPCProperty]
            public IList<IDictionary<string, RecursiveThroughAListOfDictionaries>> Field { get; set; }
        }

        public struct RecursiveThroughAListOfTuples
        {
            [KRPCProperty]
            public IList<Tuple<int, RecursiveThroughAListOfTuples>> Field { get; set; }
        }

        public struct RecursiveThroughATupleInAnotherStruct
        {
            [KRPCProperty]
            public IList<RecursiveThroughATupleInAnotherStructInner> Field { get; set; }
        }

        public struct RecursiveThroughATupleInAnotherStructInner
        {
            [KRPCProperty]
            public Tuple<int, RecursiveThroughATupleInAnotherStruct> Field { get; set; }
        }

        public struct RecursiveThroughAnotherStructInATuple
        {
            [KRPCProperty]
            public Tuple<int, RecursiveThroughAnotherStructInATupleInner> Field { get; set; }
        }

        public struct RecursiveThroughAnotherStructInATupleInner
        {
            [KRPCProperty]
            public RecursiveThroughAnotherStructInATuple Field { get; set; }
        }

        static bool IsARecursiveStruct (Type type)
        {
            return type.Name.StartsWith ("Recursive", StringComparison.Ordinal);
        }

        [TestCase (typeof(RecursiveThroughAList))]
        [TestCase (typeof(RecursiveThroughAListOfLists))]
        [TestCase (typeof(RecursiveThroughATupleOfAList))]
        [TestCase (typeof(RecursiveThroughAListInAnotherStruct))]
        [TestCase (typeof(RecursiveThroughATupleInAnotherStruct))]
        public void StructHoldsItselfThroughAList (Type type)
        {
            Assert.DoesNotThrow (() => ValidationUtils.CheckStructIsNotRecursive (type, IsARecursiveStruct));
        }

        [TestCase (typeof(RecursiveThroughATuple))]
        [TestCase (typeof(RecursiveThroughASet))]
        [TestCase (typeof(RecursiveThroughADictionary))]
        [TestCase (typeof(RecursiveThroughAListOfDictionaries))]
        [TestCase (typeof(RecursiveThroughAListOfTuples))]
        [TestCase (typeof(RecursiveThroughAnotherStructInATuple))]
        public void StructHoldsItselfOtherThanThroughAList (Type type)
        {
            Assert.Throws<ServiceException> (() => ValidationUtils.CheckStructIsNotRecursive (type, IsARecursiveStruct));
        }

        static MethodInfo Extension (Type type, string name)
        {
            return type.GetMethod (name, BindingFlags.Public | BindingFlags.Static);
        }

        [TestCase ("ExtensionMethod")]
        [TestCase ("ExtensionNullableMethod")]
        [TestCase ("DeprecatedExtensionMethod")]
        [TestCase ("ExtensionMethodOnOtherServicesClass")]
        public void ValidExtensionMethod (string name)
        {
            Assert.DoesNotThrow (
                () => ValidationUtils.ValidateKRPCExtensionMethod (Extension (typeof(TestServiceExtensions), name)));
        }

        [TestCase ("MethodWithoutThis")]
        [TestCase ("MethodExtendingAValueType")]
        [TestCase ("MethodExtendingAStruct")]
        [TestCase ("lowerCaseMethod")]
        public void InvalidExtensionMethod (string name)
        {
            Assert.Throws<ServiceException> (
                () => ValidationUtils.ValidateKRPCExtensionMethod (Extension (typeof(InvalidExtensions), name)));
        }

        [TestCase ("GetExtensionProperty")]
        [TestCase ("GetExtensionReadWriteProperty")]
        [TestCase ("SetExtensionReadWriteProperty")]
        [TestCase ("GetExtensionNullableProperty")]
        [TestCase ("SetExtensionNullableProperty")]
        public void ValidExtensionProperty (string name)
        {
            Assert.DoesNotThrow (
                () => ValidationUtils.ValidateKRPCExtensionProperty (Extension (typeof(TestServiceExtensions), name)));
        }

        [TestCase ("PropertyWithoutAnAccessorPrefix")]
        [TestCase ("GetPropertyWithTooManyParameters")]
        [TestCase ("GetPropertyWithNoReturnValue")]
        [TestCase ("SetPropertyWithAReturnValue")]
        [TestCase ("SetPropertyWithNoValue")]
        public void InvalidExtensionProperty (string name)
        {
            Assert.Throws<ServiceException> (
                () => ValidationUtils.ValidateKRPCExtensionProperty (Extension (typeof(InvalidExtensions), name)));
        }

        [TestCase ("ExtensionMethod", typeof(TestService.TestClass))]
        [TestCase ("GetExtensionProperty", typeof(TestService.TestClass))]
        [TestCase ("ExtensionMethodOnOtherServicesClass", typeof(TestClass3))]
        public void GetExtensionTargetClass (string name, Type target)
        {
            Assert.AreEqual (target, TypeUtils.GetExtensionTargetClass (Extension (typeof(TestServiceExtensions), name)));
        }

        [TestCase ("GetExtensionProperty", false, "ExtensionProperty")]
        [TestCase ("SetExtensionReadWriteProperty", true, "ExtensionReadWriteProperty")]
        public void ExtensionPropertyName (string name, bool isSetter, string propertyName)
        {
            var method = Extension (typeof(TestServiceExtensions), name);
            Assert.AreEqual (isSetter, TypeUtils.IsAnExtensionPropertySetter (method));
            Assert.AreEqual (propertyName, TypeUtils.GetExtensionPropertyName (method));
        }

        [TestCase ("IdentifierName")]
        [TestCase ("Foo123")]
        public void ValidIdentifier (string identifier)
        {
            Assert.DoesNotThrow (() => ValidationUtils.ValidateIdentifier (identifier));
            Assert.DoesNotThrow (() => ValidationUtils.ValidateIdentifier (identifier));
        }

        [TestCase ("123Foo")]
        [TestCase ("")]
        [TestCase ("_Foo")]
        [TestCase ("Foo%")]
        public void InvalidIdentifier (string identifier)
        {
            Assert.Throws<ServiceException> (() => ValidationUtils.ValidateIdentifier (identifier));
        }

        [TestCase ("{\"code\":\"STRING\"}", typeof(string))]
        [TestCase ("{\"code\":\"SINT64\"}", typeof(long))]
        [TestCase ("{\"code\":\"DOUBLE\"}", typeof(double))]
        [TestCase ("{\"code\":\"FLOAT\"}", typeof(float))]
        [TestCase ("{\"code\":\"SINT32\"}", typeof(int))]
        [TestCase ("{\"code\":\"UINT32\"}", typeof(uint))]
        [TestCase ("{\"code\":\"UINT64\"}", typeof(ulong))]
        [TestCase ("{\"code\":\"BOOL\"}", typeof(bool))]
        [TestCase ("{\"code\":\"BYTES\"}", typeof(byte[]))]
        [TestCase ("{\"code\":\"SINT32\",\"nullable\":true}", typeof(int?))]
        [TestCase ("{\"code\":\"LIST\",\"types\":[{\"code\":\"DOUBLE\",\"nullable\":true}]}",
                   typeof(IList<double?>))]
        [TestCase ("{\"code\":\"STREAM\"}", typeof(global::KRPC.Service.Messages.Stream))]
        [TestCase ("{\"code\":\"PROCEDURE_CALL\"}", typeof(global::KRPC.Service.Messages.ProcedureCall))]
        [TestCase ("{\"code\":\"SERVICES\"}", typeof(global::KRPC.Service.Messages.Services))]
        [TestCase ("{\"code\":\"EVENT\"}", typeof(global::KRPC.Service.Event))]
        [TestCase ("{\"code\":\"CLASS\",\"service\":\"TestService\",\"name\":\"TestClass\"}",
                   typeof(TestService.TestClass))]
        [TestCase ("{\"code\":\"ENUMERATION\",\"service\":\"TestService\",\"name\":\"TestEnum\"}",
                   typeof(TestService.TestEnum))]
        [TestCase ("{\"code\":\"LIST\",\"types\":[{\"code\":\"STRING\"}]}", typeof(IList<string>))]
        [TestCase ("{\"code\":\"DICTIONARY\",\"types\":[{\"code\":\"SINT32\"},{\"code\":\"STRING\"}]}",
                   typeof(IDictionary<int,string>))]
        [TestCase ("{\"code\":\"SET\",\"types\":[{\"code\":\"SINT64\"}]}", typeof(HashSet<long>))]
        [TestCase ("{\"code\":\"TUPLE\",\"types\":[{\"code\":\"SINT64\"}]}", typeof(Tuple<long>))]
        [TestCase ("{\"code\":\"TUPLE\",\"types\":[{\"code\":\"SINT64\"},{\"code\":\"SINT32\"}]}",
                   typeof(Tuple<long,int>))]
        [TestCase ("{\"code\":\"TUPLE\",\"types\":[{\"code\":\"SINT64\"}," +
                   "{\"code\":\"SINT32\"},{\"code\":\"STRING\"}]}",
                   typeof(Tuple<long,int,string>))]
        [TestCase ("{\"code\":\"LIST\",\"types\":[" +
                   "{\"code\":\"DICTIONARY\",\"types\":[{\"code\":\"SINT32\"},{\"code\":\"STRING\"}]}" +
                   "]}", typeof(IList<IDictionary<int,string>>))]
        [TestCase ("{\"code\":\"LIST\",\"types\":[" +
                   "{\"code\":\"CLASS\",\"service\":\"TestService\",\"name\":\"TestClass\"}" +
                   "]}", typeof(IList<TestService.TestClass>))]
        [TestCase ("{\"code\":\"LIST\",\"types\":[" +
                   "{\"code\":\"ENUMERATION\",\"service\":\"TestService\",\"name\":\"TestEnum\"}" +
                   "]}", typeof(IList<TestService.TestEnum>))]
        [TestCase ("{\"code\":\"STRUCT\",\"service\":\"TestService\",\"name\":\"TestStruct\"}",
                   typeof(TestService.TestStruct))]
        [TestCase ("{\"code\":\"LIST\",\"types\":[" +
                   "{\"code\":\"STRUCT\",\"service\":\"TestService\",\"name\":\"TestStruct\"}" +
                   "]}", typeof(IList<TestService.TestStruct>))]
        public void SerializeType (string name, Type type)
        {
            Assert.AreEqual (name, JsonSerializer.Serialize (TypeUtils.SerializeType (TypeSpec.Create (type))));
        }

        [TestCase (typeof(TestService.TestEnumWithoutAttribute))]
        [TestCase (typeof(TestService))]
        [TestCase (typeof(IDictionary<double,string>))]
        public void InvalidSerializeType (Type type)
        {
            Assert.Throws<ArgumentException> (() => TypeUtils.SerializeType (TypeSpec.Create (type)));
        }
    }
}
