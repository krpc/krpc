using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using KRPC.Service.Attributes;
using KRPC.Service.Messages;
using KRPC.Utils;

namespace KRPC.Service
{
    static class TypeUtils
    {
        /// <summary>
        /// Returns true if the given type can be used as a kRPC type.
        /// </summary>
        public static bool IsAValidType (Type type)
        {
            // A Nullable<T> is valid wherever T is. It is T at a position that allows a null,
            // which is how a collection declares a nullable element
            var kind = TypeSpec.KindOf (System.Nullable.GetUnderlyingType (type) ?? type);
            return kind != TypeKind.Unknown && kind != TypeKind.UndeclaredEnum;
        }

        /// <summary>
        /// Returns true if a value of the given type can be null. A value type holds one only
        /// as a Nullable&lt;T&gt;.
        /// </summary>
        public static bool CanBeNull (Type type)
        {
            return !type.IsValueType || System.Nullable.GetUnderlyingType (type) != null;
        }

        /// <summary>
        /// Returns true if the given type can be used as a kRPC key type in dictionaries.
        /// </summary>
        public static bool IsAValidKeyType (Type type)
        {
            return
            type == typeof(int) ||
            type == typeof(long) ||
            type == typeof(uint) ||
            type == typeof(ulong) ||
            type == typeof(bool) ||
            type == typeof(string);
        }

        /// <summary>
        /// Returns true if the given type is a kRPC message type that the encoder carries.
        /// </summary>
        public static bool IsAMessageType (Type type)
        {
            return type == typeof(Messages.Services) || type == typeof(ProcedureCall) ||
                type == typeof(Messages.Stream);
        }

        /// <summary>
        /// Returns true if a value of the given type holds a stream or an event, at any position.
        /// </summary>
        public static bool HoldsAStream (Type type)
        {
            if (type == typeof(Messages.Stream) || type == typeof(Event))
                return true;
            return type.IsGenericType && type.GetGenericArguments ().Any (HoldsAStream);
        }

        /// <summary>
        /// Returns true if a value of the given type holds a call, at any position.
        /// </summary>
        public static bool HoldsACall (Type type)
        {
            if (type == typeof(Call))
                return true;
            return type.IsGenericType && type.GetGenericArguments ().Any (HoldsACall);
        }

        /// <summary>
        /// Returns true if the given type can be used as a kRPC class type.
        /// </summary>
        public static bool IsAClassType (ICustomAttributeProvider type)
        {
            return Reflection.HasAttribute<KRPCClassAttribute> (type);
        }

        /// <summary>
        /// Returns true if the given type can be used as a kRPC enum type.
        /// </summary>
        public static bool IsAnEnumType (Type type)
        {
            return Reflection.HasAttribute<KRPCEnumAttribute> (type) && Enum.GetUnderlyingType (type) == typeof(int);
        }

        /// <summary>
        /// Returns true if the given type can be used as a kRPC structure type.
        /// </summary>
        public static bool IsAStructType (ICustomAttributeProvider type)
        {
            return Reflection.HasAttribute<KRPCStructAttribute> (type);
        }

        /// <summary>
        /// The properties that make up the fields of the given kRPC structure type, in the
        /// order they are declared in. The fields are the public instance properties
        /// annotated with the KRPCProperty attribute that have both a getter and a setter.
        ///
        /// The order is the order the wire encoding puts the field values in, so it has to
        /// be the same every time it is asked for, whichever assembly the structure is in.
        /// Reflection does not promise an order for the properties of a type, so they are
        /// ordered by metadata token, which is assigned in declaration order.
        /// </summary>
        public static IList<PropertyInfo> GetStructFields (Type type)
        {
            lock (structFields) {
                IList<PropertyInfo> fields;
                if (structFields.TryGetValue (type, out fields))
                    return fields;
                fields = Reflection.GetPropertiesWith<KRPCPropertyAttribute> (type)
                    .Where (property => property.IsPublic () && !property.IsStatic () &&
                            property.GetGetMethod () != null && property.GetSetMethod () != null)
                    .OrderBy (property => property.MetadataToken)
                    .ToList ();
                structFields [type] = fields;
                return fields;
            }
        }

        /// <summary>
        /// The fields of every structure type they have been asked for. A structure is
        /// validated from its fields before the specs of its fields can be built.
        /// </summary>
        static readonly IDictionary<Type, IList<PropertyInfo>> structFields = new Dictionary<Type, IList<PropertyInfo>> ();

        /// <summary>
        /// The fields of every structure type they have been asked for, paired with their
        /// specs. Encoding a value reads both, so one entry holds both and answers with one
        /// lookup.
        /// </summary>
        static readonly IDictionary<Type, KeyValuePair<IList<PropertyInfo>, IList<TypeSpec>>> structFieldSpecs =
            new Dictionary<Type, KeyValuePair<IList<PropertyInfo>, IList<TypeSpec>>> ();

        /// <summary>
        /// Returns true if the given type can be used as a kRPC collection type.
        /// </summary>
        public static bool IsACollectionType (Type type)
        {
            return IsATupleCollectionType (type) || IsAListCollectionType (type) || IsASetCollectionType (type) || IsADictionaryCollectionType (type);
        }

        // The CLR tuple types are flat up to seven elements, and nest a tuple in the
        // eighth position beyond that, which is not a shape kRPC can carry
        public const int MaxTupleElements = 7;

        /// <summary>
        /// Returns true if the given type can be used as a kRPC tuple collection type.
        /// </summary>
        public static bool IsATupleCollectionType (Type type)
        {
            return type.Name.StartsWith("Tuple`", StringComparison.Ordinal) &&
            type.GetGenericArguments().Length <= MaxTupleElements &&
            type.GetGenericArguments().All(IsAValidType);
        }

        /// <summary>
        /// The item of a tuple at the given index, counting from zero.
        /// </summary>
        public static object TupleItem (object tuple, int index)
        {
            return tuple.GetType ().GetProperty ("Item" + (index + 1)).GetValue (tuple, null);
        }

        /// <summary>
        /// Returns true if the given type can be used as a kRPC list collection type.
        /// </summary>
        public static bool IsAListCollectionType (Type type)
        {
            return Reflection.IsGenericType (type, typeof(IList<>)) &&
            type.GetGenericArguments ().Length == 1 &&
            IsAValidType (type.GetGenericArguments ().Single ());
        }

        /// <summary>
        /// Returns true if the given type can be used as a kRPC set collection type.
        /// </summary>
        public static bool IsASetCollectionType (Type type)
        {
            return Reflection.IsGenericType (type, typeof(HashSet<>)) &&
            type.GetGenericArguments ().Length == 1 &&
            // A set element cannot be nullable. A set of them holds at most one null, which is
            // rarely wanted, and hashing one costs every client something
            System.Nullable.GetUnderlyingType (type.GetGenericArguments ().Single ()) == null &&
            IsAValidType (type.GetGenericArguments ().Single ());
        }

        /// <summary>
        /// Returns true if the given type can be used as a kRPC dictionary collection type.
        /// </summary>
        public static bool IsADictionaryCollectionType (Type type)
        {
            return Reflection.IsGenericType (type, typeof(IDictionary<,>)) &&
            type.GetGenericArguments ().Length == 2 &&
            IsAValidKeyType (type.GetGenericArguments () [0]) &&
            IsAValidType (type.GetGenericArguments () [1]);
        }

        /// <summary>
        /// Returns true if the given method is a C# extension method.
        /// </summary>
        public static bool IsAnExtensionMethod (MethodBase method)
        {
            return Reflection.HasAttribute<ExtensionAttribute> (method);
        }

        /// <summary>
        /// Returns true if the given extension property accessor is a setter.
        /// </summary>
        public static bool IsAnExtensionPropertySetter (MethodInfo method)
        {
            return method.Name.StartsWith ("Set", StringComparison.Ordinal);
        }

        /// <summary>
        /// Get the name of the property that the given accessor implements, i.e. its name
        /// without the Get or Set prefix.
        /// </summary>
        public static string GetExtensionPropertyName (MethodInfo method)
        {
            return method.Name.Substring (3);
        }

        /// <summary>
        /// The nearest base class of the given class that is a KRPCClass, or null for none.
        /// </summary>
        public static Type GetClassBase (Type cls)
        {
            return cls.BaseType == null ? null : GetNearestClassType (cls.BaseType);
        }

        /// <summary>
        /// The given type, or its nearest base class, that is a KRPCClass, or null for none.
        /// </summary>
        public static Type GetNearestClassType (Type type)
        {
            while (type != null && !IsAClassType (type))
                type = type.BaseType;
            return type;
        }

        /// <summary>
        /// Get the kRPC class that the given extension member adds a member to, which is the
        /// type of its instance parameter.
        /// </summary>
        public static Type GetExtensionTargetClass (MethodInfo method)
        {
            ValidationUtils.ValidateExtensionTarget (method);
            var target = method.GetParameters () [0].ParameterType;
            ValidationUtils.ValidateKRPCClass (target);
            return target;
        }

        /// <summary>
        /// The spec for a structure field, naming the field and the structure it is in when a
        /// nullable position cannot be reached.
        /// </summary>
        public static TypeSpec GetStructFieldSpec (Type type, PropertyInfo field)
        {
            return TypeSpec.Create (
                field.PropertyType, Reflection.GetAttribute<KRPCPropertyAttribute> (field).Nullable,
                AttributeUtils.GetNullablePaths (field),
                type.Name + " field " + field.Name);
        }

        /// <summary>
        /// The fields of the given structure type and their specs, in the order their values
        /// are encoded in. Built once per structure, as encoding a value reads both for every
        /// value.
        /// </summary>
        public static void GetStructFieldsAndSpecs (
            Type type, out IList<PropertyInfo> fields, out IList<TypeSpec> specs)
        {
            lock (structFieldSpecs) {
                KeyValuePair<IList<PropertyInfo>, IList<TypeSpec>> entry;
                if (!structFieldSpecs.TryGetValue (type, out entry)) {
                    var typeFields = GetStructFields (type);
                    entry = new KeyValuePair<IList<PropertyInfo>, IList<TypeSpec>> (
                        typeFields,
                        typeFields.Select (field => GetStructFieldSpec (type, field)).ToList ());
                    structFieldSpecs [type] = entry;
                }
                fields = entry.Key;
                specs = entry.Value;
            }
        }

        /// <summary>
        /// Serialize a type into a dictionary for use in a service definition, from the spec
        /// that carries the nullability of every position inside it.
        /// </summary>
        public static object SerializeType (TypeSpec spec)
        {
            var type = spec.Type;
            var result = new OrderedDictionary ();
            switch (spec.Kind) {
            case TypeKind.Double:
                result["code"] = "DOUBLE";
                break;
            case TypeKind.Single:
                result["code"] = "FLOAT";
                break;
            case TypeKind.Int32:
                result["code"] = "SINT32";
                break;
            case TypeKind.Int64:
                result["code"] = "SINT64";
                break;
            case TypeKind.UInt32:
                result["code"] = "UINT32";
                break;
            case TypeKind.UInt64:
                result["code"] = "UINT64";
                break;
            case TypeKind.Boolean:
                result["code"] = "BOOL";
                break;
            case TypeKind.String:
                result["code"] = "STRING";
                break;
            case TypeKind.Bytes:
                result["code"] = "BYTES";
                break;
            case TypeKind.Class:
                result["code"] = "CLASS";
                result["service"] = AttributeUtils.GetClassServiceName (type);
                result["name"] = type.Name;
                break;
            case TypeKind.Enum:
                result["code"] = "ENUMERATION";
                result["service"] = AttributeUtils.GetEnumServiceName (type);
                result["name"] = type.Name;
                break;
            case TypeKind.Struct:
                result["code"] = "STRUCT";
                result["service"] = AttributeUtils.GetStructServiceName (type);
                result["name"] = type.Name;
                break;
            case TypeKind.Tuple:
                result["code"] = "TUPLE";
                break;
            case TypeKind.List:
                result["code"] = "LIST";
                break;
            case TypeKind.Set:
                result["code"] = "SET";
                break;
            case TypeKind.Dictionary:
                result["code"] = "DICTIONARY";
                break;
            case TypeKind.Event:
                result["code"] = "EVENT";
                break;
            case TypeKind.Call:
                result["code"] = "PROCEDURE_CALL";
                break;
            case TypeKind.Stream:
            case TypeKind.Message:
                result["code"] = Naming.UpperSnakeCase (type.Name);
                break;
            default:
                throw new ArgumentException ("Type " + type + " is not a valid kRPC type");
            }
            // The types a collection holds, and none for any other type
            if (spec.Types.Count > 0)
                result["types"] = spec.Types.Select (SerializeType).ToList ();
            if (spec.Nullable)
                result["nullable"] = true;
            return result;
        }
    }
}
