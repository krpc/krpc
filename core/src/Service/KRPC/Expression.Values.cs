using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using KRPC.Service.Attributes;
using LinqExpression = System.Linq.Expressions.Expression;

namespace KRPC.Service.KRPC
{
    public partial class Expression
    {
        /// <summary>
        /// A tuple of the given elements. Throws an exception if there are no elements or more
        /// than seven.
        /// </summary>
        /// <returns>The tuple.</returns>
        /// <param name="elements">The elements.</param>
        [KRPCMethod]
        public static Expression CreateTuple (IList<Expression> elements)
        {
            if (elements.Count == 0)
                throw new ArgumentException ("A tuple must have at least one element");
            if (elements.Count > TypeUtils.MaxTupleElements)
                throw new ArgumentException (
                    "A tuple cannot have more than " + TypeUtils.MaxTupleElements + " elements");
            CheckNoNullElements (elements, "elements of a tuple");
            CheckEachHasValue (elements, "An element of a tuple");
            var values = elements.Select (x => AsCollectionInterface (x.internalExpression)).ToArray ();
            var call = LinqExpression.Call (TupleCreate (values.Select (x => x.Type).ToArray ()), values);
            return new Expression (call, SpecWith (
                call.Type, elements.Select ((x, i) => SpecAs (x, values [i].Type)).ToArray ()));
        }

        /// <summary>
        /// A structure with the given field values. Throws an exception if the field values do
        /// not match its fields.
        /// </summary>
        /// <returns>The structure.</returns>
        /// <param name="type">The type of the structure.</param>
        /// <param name="fieldValues">The values of the structure's fields,
        /// in the order the structure declares them.</param>
        [KRPCMethod]
        public static Expression CreateStruct (Type type, IList<Expression> fieldValues)
        {
            // A nullable structure type constructs the structure it holds
            var structType = type.Spec.Type;
            if (!TypeUtils.IsAStructType (structType))
                throw new ArgumentException (structType + " is not a structure type");
            var fields = TypeUtils.GetStructFields (structType);
            if (fieldValues.Count != fields.Count)
                throw new ArgumentException (
                    structType + " has " + fields.Count + " fields, got " +
                    fieldValues.Count + " field values");
            CheckNoNullElements (fieldValues, "field values of a structure");
            var bindings = new MemberBinding [fields.Count];
            for (var i = 0; i < fields.Count; i++) {
                var field = fields [i];
                var value = ConvertTo (
                    fieldValues [i], TypeUtils.GetStructFieldSpec (structType, field),
                    "The value of field " + field.Name);
                if (!field.PropertyType.IsAssignableFrom (value.Type))
                    throw new InvalidOperationException (
                        "Incorrect expression type for field " + field.Name + " of " +
                        structType + ". Expected an expression of type " +
                        field.PropertyType + ", got " + value.Type);
                bindings [i] = LinqExpression.Bind (field, value);
            }
            return new Expression (
                LinqExpression.MemberInit (LinqExpression.New (structType), bindings));
        }

        /// <summary>
        /// A list of the given values, with numbers widened to their common type. Throws an
        /// exception if there are no values.
        /// </summary>
        /// <returns>The list.</returns>
        /// <param name="values">The values.</param>
        [KRPCMethod]
        public static Expression CreateList (IList<Expression> values)
        {
            CheckHasValues (values, "list", "CreateEmptyList");
            CheckNoNullElements (values, "values of a list");
            CheckEachHasValue (values, ListValuePosition);
            var valueType = CommonType (values, "values of a list");
            var listType = typeof (List<>).MakeGenericType (valueType);
            var ctor = listType.GetConstructor (new [] { typeof (IEnumerable<>).MakeGenericType (valueType) });
            var args = LinqExpression.NewArrayInit (valueType, Widened (values, valueType));
            var list = AsCollectionInterface (LinqExpression.New (ctor, args));
            return new Expression (list, SpecWith (list.Type, CommonSpec (values, valueType)));
        }

        /// <summary>
        /// A set of the given values, with numbers widened to their common type. Throws an
        /// exception if there are no values, or a value is null.
        /// </summary>
        /// <remarks>
        /// The values are evaluated in an unspecified order.
        /// </remarks>
        /// <returns>The set.</returns>
        /// <param name="values">The values.</param>
        [KRPCMethod]
        public static Expression CreateSet (HashSet<Expression> values)
        {
            CheckHasValues (values, "set", "CreateEmptySet");
            CheckNoNullElements (values, "values of a set");
            CheckEachHasValue (values, SetValuePosition);
            var valueType = NonNullableType (CommonType (values, "values of a set"));
            var element = CommonSpec (values, valueType).WithNullable (false);
            var args = LinqExpression.NewArrayInit (
                valueType, Widened (values, valueType, element, SetValuePosition));
            var set = SetOfCall (valueType, args);
            return new Expression (set, SpecWith (set.Type, element));
        }

        /// <summary>
        /// A dictionary of the given keys and corresponding values, with numbers widened to
        /// their common type. Throws an exception if there are no keys, the counts differ, the
        /// keys are not of a valid key type, or a key is null.
        /// </summary>
        /// <remarks>
        /// A repeated key takes the last of its values.
        /// </remarks>
        /// <returns>The dictionary.</returns>
        /// <param name="keys">The keys.</param>
        /// <param name="values">The values.</param>
        [KRPCMethod]
        public static Expression CreateDictionary (IList<Expression> keys, IList<Expression> values)
        {
            CheckHasValues (keys, "dictionary", "CreateEmptyDictionary");
            CheckHasValues (values, "dictionary", "CreateEmptyDictionary");
            if (keys.Count != values.Count)
                throw new ArgumentException (
                    "A dictionary needs as many values as keys, got " + keys.Count +
                    " keys and " + values.Count + " values");
            CheckNoNullElements (keys, "keys of a dictionary");
            CheckNoNullElements (values, "values of a dictionary");
            CheckEachHasValue (keys, DictionaryKeyPosition);
            CheckEachHasValue (values, DictionaryValuePosition);
            var keyType = NonNullableType (CommonType (keys, "keys of a dictionary"));
            var valueType = CommonType (values, "values of a dictionary");
            if (!TypeUtils.IsAValidKeyType (keyType))
                throw new ArgumentException (keyType + " is not a valid dictionary key type");
            var method = Helper (nameof (CreateDictionaryHelper), keyType, valueType);
            var keysArg = LinqExpression.NewArrayInit (
                keyType, Widened (keys, keyType, TypeSpec.Create (keyType), DictionaryKeyPosition));
            var valuesArg = LinqExpression.NewArrayInit (valueType, Widened (values, valueType));
            var call = LinqExpression.Call (method, keysArg, valuesArg);
            return new Expression (call, SpecWith (call.Type, null, CommonSpec (values, valueType)));
        }

        /// <summary>
        /// Check that a collection of expressions holds an expression at every position.
        /// The factories read the type and the built node of each one.
        /// </summary>
        static void CheckNoNullElements (IEnumerable<Expression> values, string what)
        {
            foreach (var value in values)
                if (ReferenceEquals (value, null))
                    throw new ArgumentException ("The " + what + " cannot be null");
        }

        static void CheckEachHasValue (IEnumerable<Expression> values, string position)
        {
            foreach (var value in values)
                CheckHasValue (value, position);
        }

        /// <summary>
        /// Check that a collection is being constructed from at least one value. The
        /// element type is taken from the values, so an empty collection has to be
        /// constructed by the factory that is given the type instead.
        /// </summary>
        static void CheckHasValues (
            ICollection<Expression> values, string kind, string emptyFactory)
        {
            if (values.Count == 0)
                throw new ArgumentException (
                    "Cannot determine the element type of an empty " + kind +
                    ". Use " + emptyFactory + " to construct one.");
        }

        const string ListValuePosition = "A value of a list";
        const string SetValuePosition = "A value of a set";
        const string DictionaryValuePosition = "A value of a dictionary";
        const string DictionaryKeyPosition = "A key of a dictionary";

        static IDictionary<TKey, TValue> CreateDictionaryHelper<TKey, TValue> (TKey[] keys, TValue[] values)
        {
            var dictionary = new Dictionary<TKey, TValue> ();
            for (int i = 0; i < keys.Length; i++)
                dictionary [keys [i]] = values [i];
            return dictionary;
        }

        /// <summary>
        /// An empty list of the given value type.
        /// </summary>
        /// <returns>The empty list.</returns>
        /// <param name="valueType">The type of the values the list holds.</param>
        [KRPCMethod]
        public static Expression CreateEmptyList (Type valueType)
        {
            var listType = global::KRPC.Service.KRPC.Type.ListType (valueType);
            var list = AsCollectionInterface (LinqExpression.New (
                typeof (List<>).MakeGenericType (valueType.InternalType).GetConstructor (System.Type.EmptyTypes)));
            return new Expression (list, listType.Spec);
        }

        /// <summary>
        /// An empty set of the given value type. Throws an exception if the value type is
        /// nullable.
        /// </summary>
        /// <returns>The empty set.</returns>
        /// <param name="valueType">The type of the values the set holds.</param>
        [KRPCMethod]
        public static Expression CreateEmptySet (Type valueType)
        {
            var setType = global::KRPC.Service.KRPC.Type.SetType (valueType);
            var set = SetOfCall (valueType.InternalType, LinqExpression.NewArrayInit (valueType.InternalType));
            return new Expression (set, setType.Spec);
        }

        /// <summary>
        /// An empty dictionary of the given key and value types. Throws an exception if the
        /// key type is nullable or not a valid key type.
        /// </summary>
        /// <returns>The empty dictionary.</returns>
        /// <param name="keyType">The type of the dictionary's keys.</param>
        /// <param name="valueType">The type of the dictionary's values.</param>
        [KRPCMethod]
        public static Expression CreateEmptyDictionary (Type keyType, Type valueType)
        {
            var dictionaryType = global::KRPC.Service.KRPC.Type.DictionaryType (keyType, valueType);
            var dictionary = AsCollectionInterface (LinqExpression.New (
                typeof (Dictionary<,>).MakeGenericType (keyType.InternalType, valueType.InternalType)
                    .GetConstructor (System.Type.EmptyTypes)));
            return new Expression (dictionary, dictionaryType.Spec);
        }

        /// <summary>
        /// The value of a field of a structure. Throws an exception if the value is not a
        /// structure, or has no field of the given name.
        /// </summary>
        /// <returns>The value of the field.</returns>
        /// <param name="arg">The structure.</param>
        /// <param name="name">The name of the field to access.</param>
        [KRPCMethod]
        public static Expression GetField (Expression arg, string name)
        {
            var structure = StructOperand (arg);
            var field = TypeUtils.GetStructFields (structure.Type)
                .FirstOrDefault (property => property.Name == name);
            if (field == null)
                throw new ArgumentException (
                    structure.Type + " does not have a field called \"" + name + "\"");
            return GetField (structure, field);
        }

        /// <summary>
        /// The value of a field of a structure, named by its position. Throws an exception if
        /// the value is not a structure, or the index is out of range.
        /// </summary>
        /// <remarks>
        /// The fields are numbered from 0, in the order the structure defines them.
        /// </remarks>
        /// <returns>The value of the field.</returns>
        /// <param name="arg">The structure.</param>
        /// <param name="index">The position of the field to access.</param>
        [KRPCMethod]
        public static Expression GetFieldByIndex (Expression arg, int index)
        {
            var structure = StructOperand (arg);
            var fields = TypeUtils.GetStructFields (structure.Type);
            if (index < 0 || index >= fields.Count)
                throw new ArgumentOutOfRangeException (
                    structure.Type + " does not have a field at index " + index);
            return GetField (structure, fields [index]);
        }

        static LinqExpression StructOperand (Expression arg)
        {
            var structure = UnwrapNullable (arg, "The structure");
            if (!TypeUtils.IsAStructType (structure.Type))
                throw new ArgumentException (structure.Type + " is not a structure type");
            return structure;
        }

        static Expression GetField (LinqExpression structure, PropertyInfo field)
        {
            return new Expression (
                LinqExpression.Property (structure, field),
                TypeUtils.GetStructFieldSpec (structure.Type, field));
        }
    }
}
