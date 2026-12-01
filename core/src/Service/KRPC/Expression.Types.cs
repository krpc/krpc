using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using LinqExpression = System.Linq.Expressions.Expression;

namespace KRPC.Service.KRPC
{
    public partial class Expression
    {
        /// <summary>
        /// The spec of a value converted to the given type, nullable where the value is and
        /// the type can hold a null.
        /// </summary>
        static TypeSpec SpecAs (Expression value, System.Type type)
        {
            return SpecLike (type, value.Spec);
        }

        /// <summary>
        /// A spec for the given type, nullable where the given spec is. A null gives the type
        /// as it is declared.
        /// </summary>
        static TypeSpec SpecLike (System.Type type, TypeSpec like)
        {
            return like == null ? TypeSpec.Create (type) : TypeSpec.Create (type, like);
        }

        /// <summary>
        /// A spec for the given type, with the given specs for the values it contains. A
        /// null leaves that position as the type declares it.
        /// </summary>
        static TypeSpec SpecWith (System.Type type, params TypeSpec[] containedTypes)
        {
            var plain = TypeSpec.Create (type);
            if (plain.Types.Count != containedTypes.Length)
                return plain;
            var types = new TypeSpec [containedTypes.Length];
            for (int i = 0; i < types.Length; i++) {
                var position = plain.Types [i].DeclaredType;
                types [i] = containedTypes [i] == null
                    ? plain.Types [i] : TypeSpec.Create (position, containedTypes [i]);
            }
            return TypeSpec.Create (type, plain.Nullable, types);
        }

        /// <summary>
        /// The spec of the values a list, set or sequence holds, or of the values of a
        /// dictionary.
        /// </summary>
        static TypeSpec ElementSpec (Expression collection)
        {
            var types = collection.Spec.Types;
            if (types.Count > 0)
                return types [types.Count - 1];
            var arguments = collection.Type.IsGenericType ? collection.Type.GetGenericArguments () : null;
            return arguments == null ? null : TypeSpec.Create (arguments [arguments.Length - 1]);
        }

        /// <summary>
        /// Convert a value to the type of a position, as <see cref="ConvertElement"/> does,
        /// and check it holds no null the position cannot.
        /// </summary>
        static LinqExpression ConvertTo (Expression value, TypeSpec target, string position)
        {
            var converted = ConvertElement (value, target.DeclaredType, position);
            return CheckNulls (converted, SpecAs (value, converted.Type), target, position);
        }

        static bool IsNumericType (System.Type type)
        {
            return type == typeof (double) || type == typeof (float) || IsIntegerType (type);
        }

        static bool IsIntegerType (System.Type type)
        {
            return type == typeof (int) || type == typeof (long) || type == typeof (uint) || type == typeof (ulong);
        }

        /// <summary>
        /// The common type both operands are implicitly convertible to, following C#'s
        /// binary numeric promotion rules.
        /// </summary>
        static System.Type CommonNumericType (System.Type type0, System.Type type1)
        {
            var common = FindCommonNumericType (type0, type1);
            if (common == null)
                throw new InvalidOperationException (
                    "No implicit conversion between " + type0 + " and " + type1 + ". " +
                    "Use a cast to convert one of the operands.");
            return common;
        }

        /// <summary>
        /// The common type both operands are implicitly convertible to, or null when
        /// there is none. An unsigned 64 bit integer has no common type with a signed
        /// integer.
        /// </summary>
        static System.Type FindCommonNumericType (System.Type type0, System.Type type1)
        {
            return FindCommonNumericType (new [] { type0, type1 });
        }

        /// <summary>
        /// The narrowest numeric type that every one of a set of numeric types widens to,
        /// or null when there is none. For two types it is C#'s binary numeric promotion.
        /// </summary>
        static System.Type FindCommonNumericType (ICollection<System.Type> types)
        {
            if (types.Contains (typeof (double)))
                return typeof (double);
            if (types.Contains (typeof (float)))
                return typeof (float);
            if (types.Contains (typeof (ulong)))
                return types.All (x => x == typeof (uint) || x == typeof (ulong)) ? typeof (ulong) : null;
            if (types.Contains (typeof (long)) || (types.Contains (typeof (uint)) && types.Contains (typeof (int))))
                return typeof (long);
            if (types.Contains (typeof (uint)))
                return typeof (uint);
            return typeof (int);
        }

        /// <summary>
        /// The type of the value a nullable value type holds, or null for any other type.
        /// </summary>
        static System.Type NullableValueType (System.Type type)
        {
            return Nullable.GetUnderlyingType (type);
        }

        /// <summary>
        /// The type of the value a nullable value type holds, or the given type for any
        /// other type.
        /// </summary>
        static System.Type NonNullableType (System.Type type)
        {
            return NullableValueType (type) ?? type;
        }

        /// <summary>
        /// The type a collection is used through, which is the type <see cref="Type"/>
        /// gives a variable of it: <c>IList</c> for a list and <c>IDictionary</c> for a
        /// dictionary. A list of lists built as <c>List&lt;IList&lt;T&gt;&gt;</c> can be
        /// assigned to a variable, whereas a <c>List&lt;List&lt;T&gt;&gt;</c> cannot.
        /// </summary>
        static System.Type CollectionInterfaceType (System.Type type)
        {
            if (!type.IsGenericType)
                return type;
            var definition = type.GetGenericTypeDefinition ();
            if (definition == typeof (List<>))
                return typeof (IList<>).MakeGenericType (type.GetGenericArguments ());
            if (definition == typeof (Dictionary<,>))
                return typeof (IDictionary<,>).MakeGenericType (type.GetGenericArguments ());
            return type;
        }

        static LinqExpression AsCollectionInterface (LinqExpression expression)
        {
            var type = CollectionInterfaceType (expression.Type);
            return type == expression.Type ? expression : LinqExpression.Convert (expression, type);
        }

        /// <summary>
        /// Convert a value to the type of the position it is used in: a collection's
        /// element, a structure's field or the variable it is assigned to. A numeric
        /// conversion that widens is implicit; one that narrows requires a cast. Position
        /// describes the value, for the error when a null goes to a plain value type.
        /// </summary>
        static LinqExpression ConvertElement (Expression value, System.Type type, string position)
        {
            CheckHasValue (value, position);
            LinqExpression expression = value;
            // A nullable position takes a plain or nullable value that widens to it
            var nullableValueType = NullableValueType (type);
            if (nullableValueType != null && expression.Type != type) {
                var valueType = NonNullableType (expression.Type);
                if (valueType == nullableValueType)
                    return LinqExpression.Convert (expression, type);
                if (IsNumericType (valueType) && IsNumericType (nullableValueType)) {
                    if (FindCommonNumericType (valueType, nullableValueType) != nullableValueType)
                        throw new InvalidOperationException (
                            "No implicit conversion from " + expression.Type + " to " + type + ". " +
                            "Use a cast to convert the value.");
                    return LinqExpression.Convert (expression, type);
                }
            }
            if (type.IsValueType && nullableValueType == null)
                expression = UnwrapNullable (expression, position);
            if (IsATupleOrCollection (expression.Type) && !type.IsAssignableFrom (expression.Type)) {
                var widened = WidenTuple (expression, type) ?? WidenCollection (expression, type);
                if (widened == null)
                    throw new InvalidOperationException (
                        "No implicit conversion from " + expression.Type + " to " + type +
                        NestedNullabilityHint (expression.Type, type));
                return widened;
            }
            if (expression.Type == type ||
                !IsNumericType (expression.Type) || !IsNumericType (type))
                return expression;
            if (FindCommonNumericType (expression.Type, type) != type)
                throw new InvalidOperationException (
                    "No implicit conversion from " + expression.Type + " to " + type + ". " +
                    "Use a cast to convert the value.");
            return LinqExpression.Convert (expression, type);
        }

        /// <summary>
        /// Throws an exception if an expression has no value, such as a statement.
        /// Position describes where the value is going, for the error.
        /// </summary>
        static void CheckHasValue (Expression value, string position)
        {
            if (value.Type == typeof (void))
                throw new ArgumentException (position + " is an expression with no value");
        }

        /// <summary>
        /// Convert a value to a type it widens to: a number to a wider or nullable number, a
        /// value to a type it is assignable to, or a tuple or collection to one whose
        /// elements it widens to. Null if the value does not widen to the type. With cast, a
        /// number converts to any number, as <see cref="Cast"/> converts it.
        /// </summary>
        static LinqExpression Widen (LinqExpression expression, System.Type type, bool cast = false)
        {
            if (expression.Type == type)
                return expression;
            var valueType = NullableValueType (expression.Type);
            var targetType = NullableValueType (type);
            var from = valueType ?? expression.Type;
            var to = targetType ?? type;
            // A nullable number widens only to a nullable number
            var widensNumerically =
                IsNumericType (from) && IsNumericType (to) && (cast || FindCommonNumericType (from, to) == to) &&
                (valueType == null || targetType != null);
            if (type.IsAssignableFrom (expression.Type) || widensNumerically)
                return LinqExpression.Convert (expression, type);
            return WidenTuple (expression, type, cast) ?? WidenCollection (expression, type, cast);
        }

        /// <summary>
        /// Whether a type is a tuple, or a list, set or dictionary as
        /// <see cref="CollectionInterfaceType"/> gives it.
        /// </summary>
        static bool IsAJoinableType (System.Type type)
        {
            if (!type.IsGenericType)
                return false;
            var definition = type.GetGenericTypeDefinition ();
            return TypeUtils.IsATupleCollectionType (type) ||
                definition == typeof (IList<>) ||
                definition == typeof (HashSet<>) ||
                definition == typeof (IDictionary<,>);
        }

        static bool IsATupleOrCollection (System.Type type)
        {
            return IsAJoinableType (CollectionInterfaceType (type));
        }

        /// <summary>
        /// Whether a type is a lazily evaluated sequence, such as the result of Select, which
        /// is enumerable and is not a list, set or dictionary.
        /// </summary>
        static bool IsALazySequence (System.Type type)
        {
            return TypeSpec.SequenceElementType (type) != null &&
                !global::KRPC.Utils.Reflection.IsGenericType (type, typeof (IList<>)) &&
                !global::KRPC.Utils.Reflection.IsGenericType (type, typeof (ISet<>)) &&
                !global::KRPC.Utils.Reflection.IsGenericType (type, typeof (IDictionary<,>));
        }

        /// <summary>
        /// The end of the message for a tuple or collection that does not widen to a type,
        /// which explains the cause when a nullable value type inside it is going to a
        /// position that is not nullable. Empty otherwise.
        /// </summary>
        static string NestedNullabilityHint (System.Type from, System.Type to)
        {
            if (!HasNullableValueTypeWhereNotNullable (from, to))
                return string.Empty;
            return ". The nullability of a value type inside a collection or tuple must match. " +
                "Use Select to convert the values.";
        }

        static bool HasNullableValueTypeWhereNotNullable (System.Type from, System.Type to)
        {
            from = CollectionInterfaceType (NonNullableType (from));
            to = CollectionInterfaceType (NonNullableType (to));
            if (!IsAJoinableType (from) || !IsAJoinableType (to))
                return false;
            var fromArguments = from.GetGenericArguments ();
            var toArguments = to.GetGenericArguments ();
            if (fromArguments.Length != toArguments.Length)
                return false;
            for (int i = 0; i < fromArguments.Length; i++) {
                if ((NullableValueType (fromArguments [i]) != null &&
                     toArguments [i].IsValueType && NullableValueType (toArguments [i]) == null) ||
                    HasNullableValueTypeWhereNotNullable (fromArguments [i], toArguments [i]))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Rebuild a list, set or dictionary with each element widened to the matching
        /// element type of another collection type of the same kind. Null if either is not
        /// such a collection, or an element does not widen.
        /// </summary>
        static LinqExpression WidenCollection (LinqExpression collection, System.Type type, bool cast = false)
        {
            var source = CollectionInterfaceType (collection.Type);
            if (TypeUtils.IsATupleCollectionType (type) ||
                !IsAJoinableType (source) || !IsAJoinableType (type) ||
                source.GetGenericTypeDefinition () != type.GetGenericTypeDefinition ())
                return null;
            var sourceArguments = source.GetGenericArguments ();
            var arguments = type.GetGenericArguments ();
            var helperArguments = new List<LinqExpression> { AsCollectionInterface (collection) };
            for (int i = 0; i < arguments.Length; i++) {
                var element = LinqExpression.Parameter (sourceArguments [i]);
                var widened = Widen (element, arguments [i], cast);
                if (widened == null)
                    return null;
                helperArguments.Add (LinqExpression.Lambda (widened, element));
            }
            var definition = type.GetGenericTypeDefinition ();
            var helper = definition == typeof (IDictionary<,>) ? nameof (WidenDictionary)
                : definition == typeof (HashSet<>) ? nameof (WidenSet) : nameof (WidenList);
            var method = Helper (helper, sourceArguments.Concat (arguments).ToArray ());
            var call = LinqExpression.Call (method, helperArguments);
            return call.Type == type ? (LinqExpression)call : LinqExpression.Convert (call, type);
        }

        static IList<TTo> WidenList<TFrom, TTo> (IList<TFrom> values, Func<TFrom, TTo> widen)
        {
            return values == null ? null : values.Select (widen).ToList ();
        }

        static HashSet<TTo> WidenSet<TFrom, TTo> (HashSet<TFrom> values, Func<TFrom, TTo> widen)
        {
            return values == null ? null : SetOf (values.Select (widen));
        }

        static IDictionary<TKeyTo, TValueTo> WidenDictionary<TKeyFrom, TValueFrom, TKeyTo, TValueTo> (
            IDictionary<TKeyFrom, TValueFrom> values, Func<TKeyFrom, TKeyTo> widenKey,
            Func<TValueFrom, TValueTo> widenValue)
        {
            return values == null ? null : values.ToDictionary (
                x => widenKey (x.Key), x => widenValue (x.Value));
        }

        /// <summary>
        /// Rebuild a tuple with each element widened to the matching element type of
        /// another tuple type, with a null kept. Null if either is not a tuple, or an element
        /// does not widen.
        /// </summary>
        static LinqExpression WidenTuple (LinqExpression tuple, System.Type type, bool cast = false)
        {
            if (!TypeUtils.IsATupleCollectionType (tuple.Type) ||
                !TypeUtils.IsATupleCollectionType (type))
                return null;
            var elementTypes = type.GetGenericArguments ();
            if (tuple.Type.GetGenericArguments ().Length != elementTypes.Length)
                return null;
            return RebuildTuple (tuple, (item, i) => Widen (item, elementTypes [i], cast));
        }

        /// <summary>
        /// A tuple of the elements a function maps each item of a tuple to, with a null
        /// kept. Null if the function gives null for an item.
        /// </summary>
        static LinqExpression RebuildTuple (
            LinqExpression tuple, Func<LinqExpression, int, LinqExpression> element)
        {
            var variable = LinqExpression.Variable (tuple.Type);
            var elements = new LinqExpression [tuple.Type.GetGenericArguments ().Length];
            for (int i = 0; i < elements.Length; i++) {
                elements [i] = element (LinqExpression.Property (variable, "Item" + (i + 1)), i);
                if (elements [i] == null)
                    return null;
            }
            var rebuilt = TupleOf (elements);
            return LinqExpression.Block (
                new [] { variable },
                LinqExpression.Assign (variable, tuple),
                LinqExpression.Condition (
                    LinqExpression.Equal (variable, LinqExpression.Constant (null, tuple.Type)),
                    LinqExpression.Constant (null, rebuilt.Type), rebuilt));
        }

        /// <summary>
        /// A call of Tuple.Create with the given elements.
        /// </summary>
        static LinqExpression TupleOf (LinqExpression[] elements)
        {
            var method = typeof (Tuple)
                .GetMethods ()
                .First (m => m.Name == "Create" && m.GetGenericArguments ().Length == elements.Length)
                .MakeGenericMethod (elements.Select (x => x.Type).ToArray ());
            return LinqExpression.Call (method, elements);
        }

        /// <summary>
        /// The common type of the values a collection is being constructed from. Throws
        /// when there is none.
        /// </summary>
        static System.Type CommonType (IEnumerable<Expression> values, string what)
        {
            return CommonType (values.Select (x => x.Type).ToList (), what);
        }

        static System.Type CommonType (IList<System.Type> types, string what)
        {
            var common = FindCommonType (types);
            if (common == null) {
                // Sorted, so the message does not depend on the order of a set's values
                var names = types.Select (x => CollectionInterfaceType (x).ToString ())
                    .Distinct ().OrderBy (x => x, StringComparer.Ordinal);
                throw new InvalidOperationException (
                    "The " + what + " must all be of the same type, or numbers with a " +
                    "common type, got " + string.Join (", ", names.ToArray ()));
            }
            return common;
        }

        /// <summary>
        /// The common type of a set of types, or null when there is none. It depends only
        /// on which types are present: it is nullable wherever any type is, the widest of
        /// a set of numbers, and tuples and collections join position by position.
        /// </summary>
        static System.Type FindCommonType (IEnumerable<System.Type> types)
        {
            var distinct = types.Select (CollectionInterfaceType).Distinct ().ToList ();
            if (distinct.Count == 1)
                return distinct [0];
            var nullable = distinct.Any (x => NullableValueType (x) != null);
            var values = distinct.Select (NonNullableType).Distinct ().ToList ();
            System.Type common = null;
            if (values.Count == 1)
                common = values [0];
            else if (values.All (IsNumericType))
                common = FindCommonNumericType (values);
            else
                common = CommonContainedType (values);
            if (common == null || !nullable)
                return common;
            return typeof (Nullable<>).MakeGenericType (common);
        }

        /// <summary>
        /// The common type of a set of tuples, or of collections of one kind, with the
        /// common type at each position. Null when there is none.
        /// </summary>
        static System.Type CommonContainedType (IList<System.Type> types)
        {
            if (!types.All (IsAJoinableType))
                return null;
            var definition = types [0].GetGenericTypeDefinition ();
            if (types.Any (x => x.GetGenericTypeDefinition () != definition))
                return null;
            var common = new System.Type [definition.GetGenericArguments ().Length];
            for (int i = 0; i < common.Length; i++) {
                var position = i;
                common [i] = FindCommonType (types.Select (x => x.GetGenericArguments () [position]));
                if (common [i] == null)
                    return null;
            }
            return definition.MakeGenericType (common);
        }

        static IEnumerable<LinqExpression> Widened (IEnumerable<Expression> values, System.Type type)
        {
            return values.Select (x => Widen (x.internalExpression, type));
        }

        /// <summary>
        /// The values a collection is constructed from, widened to its element type and
        /// checked to hold no null the element type cannot.
        /// </summary>
        static IEnumerable<LinqExpression> Widened (
            IEnumerable<Expression> values, System.Type type, TypeSpec element, string position)
        {
            return values.Select (x => CheckNulls (
                Widen (UnwrapNotNull (x.internalExpression, type, position), type),
                SpecAs (x, type), element, position));
        }

        /// <summary>
        /// The value a nullable value type holds, when going to a position of the given type
        /// that cannot hold null. Throws when evaluated if the value is null.
        /// </summary>
        static LinqExpression UnwrapNotNull (LinqExpression value, System.Type type, string position)
        {
            if (NullableValueType (type) != null)
                return value;
            return UnwrapNullable (value, position);
        }

        /// <summary>
        /// The spec of the element type of a collection being constructed from the given
        /// values, nullable wherever one of the values is.
        /// </summary>
        static TypeSpec CommonSpec (IEnumerable<Expression> values, System.Type type)
        {
            return CommonSpec (values.Select (x => x.Spec), type);
        }

        /// <summary>
        /// The spec of a value of the given type that is a value of one of the given specs,
        /// nullable wherever one of them is. Null when there are no specs.
        /// </summary>
        static TypeSpec CommonSpec (IEnumerable<TypeSpec> specs, System.Type type)
        {
            TypeSpec result = null;
            foreach (var spec in specs) {
                var valueSpec = SpecLike (type, spec);
                result = result == null ? valueSpec : TypeSpec.Join (result, valueSpec);
            }
            return result;
        }
    }
}
