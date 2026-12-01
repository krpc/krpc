using System;
using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Scanner;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    static class MessageAssert
    {
        public static void HasNoParameters (ProcedureSignature procedure)
        {
            Assert.AreEqual (0, procedure.Parameters.Count);
        }

        public static void HasParameters (ProcedureSignature procedure, int count)
        {
            Assert.AreEqual (count, procedure.Parameters.Count);
        }

        public static void HasParameter (ProcedureSignature procedure, int position, Type type, string name)
        {
            Assert.Less (position, procedure.Parameters.Count);
            var parameter = procedure.Parameters [position];
            Assert.AreEqual (type, parameter.Spec.Type);
            Assert.AreEqual (name, parameter.Name);
            Assert.IsFalse (parameter.HasDefaultValue);
            Assert.IsNull (parameter.DefaultValue);
            Assert.IsFalse (parameter.Spec.Nullable);
        }

        public static void HasNullableParameter (ProcedureSignature procedure, int position, Type type, string name)
        {
            Assert.Less (position, procedure.Parameters.Count);
            var parameter = procedure.Parameters [position];
            Assert.AreEqual (type, parameter.Spec.Type);
            Assert.AreEqual (name, parameter.Name);
            Assert.IsFalse (parameter.HasDefaultValue);
            Assert.IsNull (parameter.DefaultValue);
            Assert.IsTrue (parameter.Spec.Nullable);
        }

        public static void HasNullableParameterWithDefaultValue (ProcedureSignature procedure, int position, Type type, string name, object defaultValue)
        {
            Assert.Less (position, procedure.Parameters.Count);
            var parameter = procedure.Parameters [position];
            Assert.AreEqual (type, parameter.Spec.Type);
            Assert.AreEqual (name, parameter.Name);
            Assert.IsTrue (parameter.HasDefaultValue);
            Assert.AreEqual (defaultValue, parameter.DefaultValue);
            Assert.IsTrue (parameter.Spec.Nullable);
        }

        public static void HasParameterWithDefaultValue (ProcedureSignature procedure, int position, Type type, string name, object defaultValue)
        {
            Assert.Less (position, procedure.Parameters.Count);
            var parameter = procedure.Parameters [position];
            Assert.AreEqual (type, parameter.Spec.Type);
            Assert.AreEqual (name, parameter.Name);
            Assert.IsTrue (parameter.HasDefaultValue);
            Assert.AreEqual (defaultValue, parameter.DefaultValue);
        }

        public static void HasNoReturnType (ProcedureSignature procedure)
        {
            Assert.IsFalse (procedure.HasReturnType);
            Assert.IsNull (procedure.ReturnSpec);
        }

        public static void HasReturnType (ProcedureSignature procedure, Type returnType, bool returnIsNullable = false)
        {
            Assert.IsTrue (procedure.HasReturnType);
            Assert.AreEqual (returnType, procedure.ReturnSpec.Type);
            Assert.AreEqual (returnIsNullable, procedure.ReturnSpec.Nullable);
        }

        /// <summary>
        /// Assert that the nullable positions inside the given type are exactly the ones
        /// holding the given types, in the order the spec reaches them.
        /// </summary>
        public static void HasNullableTypes (TypeSpec spec, params Type[] types)
        {
            var nullable = new List<Type> ();
            CollectNullableTypes (spec, nullable, false);
            CollectionAssert.AreEqual (types, nullable);
        }

        static void CollectNullableTypes (TypeSpec spec, IList<Type> nullable, bool includeSelf)
        {
            if (includeSelf && spec.Nullable)
                nullable.Add (spec.Type);
            foreach (var inner in spec.Types)
                CollectNullableTypes (inner, nullable, true);
        }

        public static void HasGameScene (ProcedureSignature procedure, GameScene gameScene)
        {
            Assert.AreEqual (gameScene, procedure.GameScene);
        }

        public static void HasNoDocumentation (ProcedureSignature procedure)
        {
            Assert.AreEqual (string.Empty, procedure.Documentation);
        }

        public static void HasDocumentation (ProcedureSignature procedure)
        {
            Assert.AreNotEqual (string.Empty, procedure.Documentation);
        }

        public static void HasDocumentation (ProcedureSignature procedure, string documentation)
        {
            Assert.AreEqual (documentation, procedure.Documentation);
        }

        public static void HasNoDocumentation (ClassSignature cls)
        {
            Assert.AreEqual (string.Empty, cls.Documentation);
        }

        public static void HasDocumentation (ClassSignature cls, string documentation)
        {
            Assert.AreEqual (documentation, cls.Documentation);
        }

        public static void HasNoDocumentation (StructSignature str)
        {
            Assert.AreEqual (string.Empty, str.Documentation);
        }

        public static void HasDocumentation (StructSignature str, string documentation)
        {
            Assert.AreEqual (documentation, str.Documentation);
        }

        public static void HasFields (StructSignature str, int count)
        {
            Assert.AreEqual (count, str.Fields.Count);
        }

        public static void HasField (StructSignature str, int position, string name, Type type)
        {
            HasField (str, position, name, type, string.Empty);
        }

        public static void HasField (StructSignature str, int position, string name, Type type, string documentation)
        {
            Assert.Less (position, str.Fields.Count);
            var field = str.Fields [position];
            Assert.AreEqual (name, field.Name);
            Assert.AreEqual (type, field.Spec.Type);
            Assert.AreEqual (documentation, field.Documentation);
            Assert.IsFalse (field.Spec.Nullable);
        }

        public static void HasNullableField (StructSignature str, int position, string name, Type type)
        {
            Assert.Less (position, str.Fields.Count);
            var field = str.Fields [position];
            Assert.AreEqual (name, field.Name);
            Assert.AreEqual (type, field.Spec.Type);
            Assert.IsTrue (field.Spec.Nullable);
        }

        public static void IsNotDeprecated (StructSignature str)
        {
            Assert.IsFalse (str.Deprecated);
            Assert.AreEqual (string.Empty, str.DeprecatedReason);
        }

        public static void HasValues (EnumerationSignature enumeration, int count)
        {
            Assert.AreEqual (count, enumeration.Values.Count);
        }

        public static void HasValue (EnumerationSignature enumeration, int position, string name, int value)
        {
            HasValue (enumeration, position, name, value, string.Empty);
        }

        public static void HasValue (EnumerationSignature enumeration, int position, string name, int value, string documentation)
        {
            Assert.Less (position, enumeration.Values.Count);
            var enumerationValue = enumeration.Values [position];
            Assert.AreEqual (name, enumerationValue.Name);
            Assert.AreEqual (value, enumerationValue.Value);
            Assert.AreEqual (documentation, enumerationValue.Documentation);
        }

        public static void ValueIsDeprecated (EnumerationSignature enumeration, int position, string reason)
        {
            Assert.Less (position, enumeration.Values.Count);
            var enumerationValue = enumeration.Values [position];
            Assert.IsTrue (enumerationValue.Deprecated);
            Assert.AreEqual (reason, enumerationValue.DeprecatedReason);
        }

        public static void ValueIsNotDeprecated (EnumerationSignature enumeration, int position)
        {
            Assert.Less (position, enumeration.Values.Count);
            var enumerationValue = enumeration.Values [position];
            Assert.IsFalse (enumerationValue.Deprecated);
            Assert.AreEqual (string.Empty, enumerationValue.DeprecatedReason);
        }

        public static void IsDeprecated (ProcedureSignature procedure, string reason)
        {
            Assert.IsTrue (procedure.Deprecated);
            Assert.AreEqual (reason, procedure.DeprecatedReason);
        }

        public static void IsNotDeprecated (ProcedureSignature procedure)
        {
            Assert.IsFalse (procedure.Deprecated);
            Assert.AreEqual (string.Empty, procedure.DeprecatedReason);
        }

        public static void IsDeprecated (ClassSignature cls, string reason)
        {
            Assert.IsTrue (cls.Deprecated);
            Assert.AreEqual (reason, cls.DeprecatedReason);
        }

        public static void IsNotDeprecated (ClassSignature cls)
        {
            Assert.IsFalse (cls.Deprecated);
            Assert.AreEqual (string.Empty, cls.DeprecatedReason);
        }

        public static void IsDeprecated (EnumerationSignature enumeration, string reason)
        {
            Assert.IsTrue (enumeration.Deprecated);
            Assert.AreEqual (reason, enumeration.DeprecatedReason);
        }

        public static void IsNotDeprecated (EnumerationSignature enumeration)
        {
            Assert.IsFalse (enumeration.Deprecated);
            Assert.AreEqual (string.Empty, enumeration.DeprecatedReason);
        }

        public static void IsDeprecated (ExceptionSignature exception, string reason)
        {
            Assert.IsTrue (exception.Deprecated);
            Assert.AreEqual (reason, exception.DeprecatedReason);
        }

        public static void IsNotDeprecated (ExceptionSignature exception)
        {
            Assert.IsFalse (exception.Deprecated);
            Assert.AreEqual (string.Empty, exception.DeprecatedReason);
        }

        public static void IsDeprecated (ServiceSignature service, string reason)
        {
            Assert.IsTrue (service.Deprecated);
            Assert.AreEqual (reason, service.DeprecatedReason);
        }

        public static void IsNotDeprecated (ServiceSignature service)
        {
            Assert.IsFalse (service.Deprecated);
            Assert.AreEqual (string.Empty, service.DeprecatedReason);
        }

        public static void HasDocumentation (EnumerationSignature enumeration, string documentation)
        {
            Assert.AreEqual (documentation, enumeration.Documentation);
        }

        public static void HasDocumentation (ExceptionSignature exception, string documentation)
        {
            Assert.AreEqual (documentation, exception.Documentation);
        }
    }
}
