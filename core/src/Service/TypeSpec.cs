using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service
{
    /// <summary>
    /// A type, with the positions inside it that can hold null. Nullability belongs to the
    /// positions a value is made of. The spec carries it wherever a value is encoded, decoded
    /// or described.
    /// </summary>
    public sealed class TypeSpec : Equatable<TypeSpec>
    {
        readonly TypeSpec[] types;

        TypeSpec (Type type, Type declaredType, bool nullable, TypeSpec[] containedTypes)
        {
            Type = type;
            DeclaredType = declaredType;
            Nullable = nullable;
            types = containedTypes;
            Kind = KindOf (type);
            if (Kind == TypeKind.Enum) {
                EnumValues = EnumValuesOf (type);
                if (Enumerations.IsFlags (type))
                    EnumMask = Enumerations.Mask (type);
            }
        }

        /// <summary>
        /// The type of the value, with Nullable&lt;T&gt; unwrapped to the type it wraps.
        /// </summary>
        public Type Type { get; private set; }

        /// <summary>
        /// The type the value is declared with, which a Nullable&lt;T&gt; keeps. A collection
        /// is built from the declared types of the values it holds, so that a position that
        /// can be null is able to hold one.
        /// </summary>
        public Type DeclaredType { get; private set; }

        /// <summary>
        /// Whether the position this value sits in can hold null.
        /// </summary>
        public bool Nullable { get; private set; }

        /// <summary>
        /// What the type is on the wire. It is computed once, when the spec is built, as it
        /// costs reflection.
        /// </summary>
        public TypeKind Kind { get; private set; }

        /// <summary>
        /// The boxed value of an enumeration for each number it declares, or null for any other
        /// kind of type. Decoding looks a value up here, which costs no reflection or allocation.
        /// </summary>
        internal IDictionary<int,object> EnumValues { get; private set; }

        /// <summary>
        /// The union of the values of a flags enumeration, or null for any other type. A number
        /// that holds no bit outside it is a value of the enumeration.
        /// </summary>
        internal int? EnumMask { get; private set; }

        /// <summary>
        /// Whether a value of the type holds no object of a class and no message, at any
        /// position inside it. Such a value decodes off the game thread, as decoding it needs no
        /// lookup in the object store and builds a value only the call refers to.
        /// </summary>
        internal bool HoldsOnlyValues {
            get {
                // Worked out on first use, as a structure's fields come from reflection. Two
                // threads that race here store the same answer.
                if (holdsOnlyValues == 0)
                    holdsOnlyValues = WorkOutHoldsOnlyValues (new HashSet<Type> ()) ? 1 : 2;
                return holdsOnlyValues == 1;
            }
        }

        int holdsOnlyValues;

        // Visiting holds the structures the check is inside of, as a structure can hold
        // itself through a list
        bool WorkOutHoldsOnlyValues (ISet<Type> visiting)
        {
            if (holdsOnlyValues != 0)
                return holdsOnlyValues == 1;
            switch (Kind) {
            case TypeKind.Enum:
            case TypeKind.Double:
            case TypeKind.Single:
            case TypeKind.Int32:
            case TypeKind.Int64:
            case TypeKind.UInt32:
            case TypeKind.UInt64:
            case TypeKind.Boolean:
            case TypeKind.String:
            case TypeKind.Bytes:
                return true;
            case TypeKind.Struct:
                // A structure inside itself holds nothing the outer one does not
                if (!visiting.Add (Type))
                    return true;
                IList<System.Reflection.PropertyInfo> fields;
                IList<TypeSpec> fieldSpecs;
                TypeUtils.GetStructFieldsAndSpecs (Type, out fields, out fieldSpecs);
                var result = fieldSpecs.All (x => x.WorkOutHoldsOnlyValues (visiting));
                visiting.Remove (Type);
                return result;
            case TypeKind.Tuple:
            case TypeKind.List:
            case TypeKind.Set:
            case TypeKind.Dictionary:
                return types.All (x => x.WorkOutHoldsOnlyValues (visiting));
            default:
                return false;
            }
        }

        static readonly IDictionary<Type,IDictionary<int,object>> enumValues =
            new Dictionary<Type,IDictionary<int,object>> ();

        static IDictionary<int,object> EnumValuesOf (Type type)
        {
            lock (enumValues) {
                return enumValues.GetOrAdd (type, t => {
                    var values = new Dictionary<int,object> ();
                    foreach (var value in Enum.GetValues (t))
                        values [(int)value] = value;
                    return values;
                });
            }
        }

        /// <summary>
        /// The values this one contains, in the order the wire type names them: the element of
        /// a list or a set, the key and value of a dictionary, or the items of a tuple. The
        /// fields of a structure are declared by the structure itself, so it contains none.
        /// </summary>
        public IList<TypeSpec> Types {
            get { return types; }
        }

        /// <summary>
        /// A spec for the given type, with no nullable position anywhere inside it.
        /// </summary>
        public static TypeSpec Create (Type type)
        {
            return Create (type, false, null, null);
        }

        /// <summary>
        /// A spec for the given type. Each path names a nullable position, a step at a time
        /// from the outside in, and an empty path is the value itself. Location names what the
        /// spec is being built for, and is reported with any error.
        /// </summary>
        public static TypeSpec Create (
            Type type, bool nullable, IEnumerable<IList<Position>> paths, string location)
        {
            var pathList = paths == null ? new List<IList<Position>> () : paths.ToList ();
            return Build (type, nullable, pathList, location);
        }

        /// <summary>
        /// A spec for the given type, built from the specs of the values it contains, in the
        /// order <see cref="Types"/> gives them. The declared type of each must be the type
        /// its position holds.
        /// </summary>
        public static TypeSpec Create (Type type, bool nullable, IList<TypeSpec> containedTypes)
        {
            var declaredType = type;
            var underlyingType = System.Nullable.GetUnderlyingType (type);
            if (underlyingType != null) {
                type = underlyingType;
                nullable = true;
            }
            if (nullable && !TypeUtils.CanBeNull (declaredType))
                throw new ArgumentException (declaredType + " cannot be null");
            var positions = PositionsOf (type);
            if (positions.Count != containedTypes.Count)
                throw new ArgumentException (
                    type + " contains " + positions.Count + " values, not " + containedTypes.Count);
            for (int i = 0; i < positions.Count; i++) {
                if (positions [i].Value != containedTypes [i].DeclaredType)
                    throw new ArgumentException (
                        type + " holds a " + positions [i].Value + " where " +
                        containedTypes [i].DeclaredType + " was given");
            }
            return new TypeSpec (type, declaredType, nullable, containedTypes.ToArray ());
        }

        /// <summary>
        /// A spec for the given type, nullable at each position where the given spec is and
        /// the type can hold a null. The two need not be the same type, so a value converted
        /// to another type keeps the nullability of the positions the conversion leaves alone.
        /// </summary>
        internal static TypeSpec Create (Type type, TypeSpec like)
        {
            var positions = PositionsOf (System.Nullable.GetUnderlyingType (type) ?? type);
            var containedTypes = new TypeSpec [positions.Count];
            for (int i = 0; i < positions.Count; i++) {
                var position = positions [i].Value;
                containedTypes [i] = like.types.Length == positions.Count
                    ? Create (position, like.types [i])
                    : Create (position);
            }
            var nullable = like.Nullable && TypeUtils.CanBeNull (type);
            return Create (type, nullable, containedTypes);
        }

        /// <summary>
        /// The same type, nullable or not at the outermost position. A value type moves
        /// between T and Nullable&lt;T&gt;.
        /// </summary>
        internal TypeSpec WithNullable (bool nullable)
        {
            if (nullable == Nullable)
                return this;
            var declaredType = Type;
            if (nullable && Type.IsValueType)
                declaredType = typeof(Nullable<>).MakeGenericType (Type);
            return new TypeSpec (Type, declaredType, nullable, types);
        }

        /// <summary>
        /// A spec nullable at each position where either of the given ones is. Both must
        /// describe the same type, apart from a value type nullable in only one of them.
        /// </summary>
        internal static TypeSpec Join (TypeSpec a, TypeSpec b)
        {
            if (a.Type != b.Type || a.types.Length != b.types.Length)
                throw new ArgumentException ("Cannot join " + a.DeclaredType + " and " + b.DeclaredType);
            if (a.Equals (b))
                return a;
            var containedTypes = new TypeSpec [a.types.Length];
            for (int i = 0; i < containedTypes.Length; i++)
                containedTypes [i] = Join (a.types [i], b.types [i]);
            var nullable = a.Nullable || b.Nullable;
            var declaredType = nullable ? (a.Nullable ? a.DeclaredType : b.DeclaredType) : a.DeclaredType;
            return Create (declaredType, nullable, containedTypes);
        }

        /// <summary>
        /// Whether no position is nullable in this spec that is not nullable in the given one.
        /// </summary>
        internal bool IsNoMoreNullableThan (TypeSpec other)
        {
            return (!Nullable || other.Nullable) && ContainsNoMoreNullableThan (other);
        }

        /// <summary>
        /// Whether no position inside this spec is nullable that is not nullable in the given
        /// one. The specs themselves can differ.
        /// </summary>
        internal bool ContainsNoMoreNullableThan (TypeSpec other)
        {
            if (types.Length != other.types.Length)
                return true;
            for (int i = 0; i < types.Length; i++) {
                if (!types [i].IsNoMoreNullableThan (other.types [i]))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Visit a value and each value inside it, with the spec of its position: the elements
        /// of a list or set, the keys then values of a dictionary and the items of a tuple. A
        /// null is visited and not entered. The state is passed to each visit unchanged, so
        /// the visit function needs no captured variables.
        /// </summary>
        internal void VisitValues<TState> (object value, TState state, Action<object, TypeSpec, TState> visit)
        {
            visit (value, this, state);
            if (value == null)
                return;
            switch (Kind) {
            case TypeKind.List:
            case TypeKind.Set:
                foreach (var item in (IEnumerable)value)
                    types [0].VisitValues (item, state, visit);
                break;
            case TypeKind.Dictionary:
                foreach (DictionaryEntry entry in (IDictionary)value) {
                    types [0].VisitValues (entry.Key, state, visit);
                    types [1].VisitValues (entry.Value, state, visit);
                }
                break;
            case TypeKind.Tuple:
                for (int i = 0; i < types.Length; i++)
                    types [i].VisitValues (TypeUtils.TupleItem (value, i), state, visit);
                break;
            }
        }

        /// <summary>
        /// Whether the given spec is for the same type, nullable at the same positions.
        /// </summary>
        public override bool Equals (TypeSpec other)
        {
            if (ReferenceEquals (other, null) || DeclaredType != other.DeclaredType ||
                Nullable != other.Nullable || types.Length != other.types.Length)
                return false;
            for (int i = 0; i < types.Length; i++) {
                if (!types [i].Equals (other.types [i]))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// A hash of the type and the positions that are nullable.
        /// </summary>
        public override int GetHashCode ()
        {
            var hash = Hash.Of (DeclaredType).And (Nullable);
            foreach (var type in types)
                hash = hash.And (type);
            return hash;
        }

        static TypeSpec Build (
            Type type, bool nullable, IList<IList<Position>> paths, string location)
        {
            var declaredType = type;
            var underlyingType = System.Nullable.GetUnderlyingType (type);
            if (underlyingType != null) {
                type = underlyingType;
                nullable = true;
            }
            if (paths.Any (path => path.Count == 0))
                nullable = true;
            if (nullable && !TypeUtils.CanBeNull (declaredType))
                throw new ServiceException (
                    declaredType + " cannot be null, in " + location);
            var positions = PositionsOf (type);
            foreach (var path in paths) {
                if (path.Count > 0 && !positions.Any (x => x.Key == path [0]))
                    throw new ServiceException (
                        type + " has no position " + path [0] + ", in " + location);
            }
            var containedTypes = new TypeSpec [positions.Count];
            for (int i = 0; i < positions.Count; i++) {
                var position = positions [i];
                var innerPaths = paths
                    .Where (path => path.Count > 0 && path [0] == position.Key)
                    .Select (path => (IList<Position>)path.Skip (1).ToList ())
                    .ToList ();
                containedTypes [i] = Build (position.Value, false, innerPaths, location);
            }
            return new TypeSpec (type, declaredType, nullable, containedTypes);
        }

        /// <summary>
        /// What the given type is on the wire.
        /// </summary>
        internal static TypeKind KindOf (Type type)
        {
            if (type.IsEnum)
                return TypeUtils.IsAnEnumType (type) ? TypeKind.Enum : TypeKind.UndeclaredEnum;
            switch (Type.GetTypeCode (type)) {
            case TypeCode.Double:
                return TypeKind.Double;
            case TypeCode.Single:
                return TypeKind.Single;
            case TypeCode.Int32:
                return TypeKind.Int32;
            case TypeCode.Int64:
                return TypeKind.Int64;
            case TypeCode.UInt32:
                return TypeKind.UInt32;
            case TypeCode.UInt64:
                return TypeKind.UInt64;
            case TypeCode.Boolean:
                return TypeKind.Boolean;
            case TypeCode.String:
                return TypeKind.String;
            }
            if (type == typeof(byte[]))
                return TypeKind.Bytes;
            if (TypeUtils.IsAClassType (type))
                return TypeKind.Class;
            if (TypeUtils.IsAStructType (type))
                return TypeKind.Struct;
            if (TypeUtils.IsATupleCollectionType (type))
                return TypeKind.Tuple;
            if (TypeUtils.IsAListCollectionType (type))
                return TypeKind.List;
            if (TypeUtils.IsASetCollectionType (type))
                return TypeKind.Set;
            if (TypeUtils.IsADictionaryCollectionType (type))
                return TypeKind.Dictionary;
            if (type == typeof (Messages.Stream))
                return TypeKind.Stream;
            if (type == typeof (Event))
                return TypeKind.Event;
            if (type == typeof (Call))
                return TypeKind.Call;
            if (TypeUtils.IsAMessageType (type))
                return TypeKind.Message;
            return TypeKind.Unknown;
        }

        /// <summary>
        /// The types the given type contains, in the order the wire type names them, each with
        /// the position a path names it by. A dictionary key and a set element have no name,
        /// and are given one no path can spell.
        /// </summary>
        static IList<KeyValuePair<Position?, Type>> PositionsOf (Type type)
        {
            var result = new List<KeyValuePair<Position?, Type>> ();
            var arguments = type.IsGenericType ? type.GetGenericArguments () : new Type [0];
            if (TypeUtils.IsAListCollectionType (type)) {
                result.Add (At (Position.Element, arguments [0]));
            } else if (TypeUtils.IsASetCollectionType (type)) {
                result.Add (At (null, arguments [0]));
            } else if (TypeUtils.IsADictionaryCollectionType (type)) {
                result.Add (At (null, arguments [0]));
                result.Add (At (Position.Value, arguments [1]));
            } else if (TypeUtils.IsATupleCollectionType (type)) {
                for (int i = 0; i < arguments.Length; i++) {
                    // A tuple longer than the positions Item1 to Item7 name has no name for its
                    // remaining items, which no path can then reach
                    var position = i < 7 ? (Position?)(Position.Item1 + i) : null;
                    result.Add (At (position, arguments [i]));
                }
            } else {
                // A lazily evaluated sequence, which a function holds until a collection is
                // built from it, has the positions of a list
                var element = SequenceElementType (type);
                if (element != null)
                    result.Add (At (Position.Element, element));
            }
            return result;
        }

        internal static Type SequenceElementType (Type type)
        {
            if (type.IsArray || type == typeof(string))
                return null;
            if (type.IsGenericType && type.GetGenericTypeDefinition () == typeof(IEnumerable<>))
                return type.GetGenericArguments () [0];
            foreach (var iface in type.GetInterfaces ()) {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition () == typeof(IEnumerable<>))
                    return iface.GetGenericArguments () [0];
            }
            return null;
        }

        static KeyValuePair<Position?, Type> At (Position? position, Type type)
        {
            return new KeyValuePair<Position?, Type> (position, type);
        }
    }
}
