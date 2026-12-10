using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using Google.Protobuf;
using KRPC.Client.Attributes;

namespace KRPC.Client
{
    /// <summary>
    /// The kinds of value the encoding carries that are not a number, a string or a block of
    /// bytes. Which one a type is decides how it is encoded and decoded.
    /// </summary>
    enum TypeKind
    {
        Unsupported,
        Bytes,
        Class,
        Struct,
        Tuple,
        List,
        Set,
        Dictionary,
        Message,
        Event,
        Procedure
    }

    /// <summary>
    /// What the encoding needs to know about a type, worked out once and kept.
    /// </summary>
    /// <remarks>
    /// Deciding which kind a type is means walking its interfaces and its base types, and
    /// building a value of it means finding a constructor, a property or a method by name.
    /// Neither answer changes over the life of a program, and both were being worked out again
    /// for every value encoded or decoded: a call returning a list of parts asked what a part is
    /// once per part, and a call returning a position asked what a tuple of three doubles is,
    /// and then which constructor builds one, on every call.
    ///
    /// The delegates below are compiled from expression trees, as the client already does to
    /// turn a call into a procedure to invoke.
    /// </remarks>
    sealed class TypeEncoding
    {
        static readonly ConcurrentDictionary<Type, TypeEncoding> cache =
            new ConcurrentDictionary<Type, TypeEncoding> ();

        /// <summary>
        /// What is known about the given type.
        /// </summary>
        public static TypeEncoding For (Type type)
        {
            TypeEncoding info;
            if (cache.TryGetValue (type, out info))
                return info;
            return cache.GetOrAdd (type, new TypeEncoding (type));
        }

        // The classes of each pair of a service id and a class id, found among the loaded
        // assemblies that can hold generated code. A lookup reads the current table without a
        // lock. After an assembly loads, or on a miss, the lookup scans the assemblies loaded
        // since the last scan into a new table, which adds any new copy of a class. A miss
        // records the pair with no classes, which holds until another assembly loads.
        sealed class ClassTable
        {
            public readonly Dictionary<ulong, Type[]> Classes;
            public readonly int Loads;

            public ClassTable (Dictionary<ulong, Type[]> classes, int loads)
            {
                Classes = classes;
                Loads = loads;
            }
        }

        static volatile ClassTable classTable = new ClassTable (new Dictionary<ulong, Type[]> (), -1);
        static readonly HashSet<Assembly> scanned = new HashSet<Assembly> ();
        static readonly object scanLock = new object ();
        static readonly Type[] noClasses = new Type[0];
        static int loads;

        static TypeEncoding ()
        {
            AppDomain.CurrentDomain.AssemblyLoad += (sender, args) => Interlocked.Increment (ref loads);
        }

        /// <summary>
        /// The classes with the given service id and class id, one for each loaded copy of the
        /// generated code, or an empty list if no loaded assembly defines one.
        /// </summary>
        public static IList<Type> ForClass (uint serviceId, uint classId)
        {
            var key = ClassKey (serviceId, classId);
            var table = classTable;
            Type[] result;
            if (table.Loads == Volatile.Read (ref loads) && table.Classes.TryGetValue (key, out result))
                return result;
            lock (scanLock) {
                table = classTable;
                var current = Volatile.Read (ref loads);
                if (table.Loads != current) {
                    // Read before the scan, so an assembly loaded during it triggers another
                    table = new ClassTable (ScanNewAssemblies (table.Classes, AppDomain.CurrentDomain.GetAssemblies ()), current);
                }
                if (!table.Classes.TryGetValue (key, out result)) {
                    result = noClasses;
                    table = new ClassTable (new Dictionary<ulong, Type[]> (table.Classes) { { key, noClasses } }, table.Loads);
                }
                classTable = table;
            }
            return result;
        }

        static ulong ClassKey (uint serviceId, uint classId)
        {
            return (ulong)serviceId << 32 | classId;
        }

        static Dictionary<ulong, Type[]> ScanNewAssemblies (
            Dictionary<ulong, Type[]> previous, Assembly[] assemblies)
        {
            // The misses are dropped, as a new assembly can hold their classes
            var result = previous.Where (x => x.Value.Length > 0).ToDictionary (x => x.Key, x => x.Value);
            var client = typeof(KRPCClassAttribute).Assembly;
            var clientName = client.GetName ().Name;
            foreach (var assembly in assemblies) {
                if (!scanned.Add (assembly))
                    continue;
                if (assembly != client && !References (assembly, clientName))
                    continue;
                Type[] types;
                try {
                    types = assembly.GetTypes ();
                } catch (ReflectionTypeLoadException exn) {
                    types = exn.Types;
                }
                foreach (var type in types) {
                    if (type == null)
                        continue;
                    KRPCClassAttribute attribute;
                    try {
                        attribute = (KRPCClassAttribute)Attribute.GetCustomAttribute (type, typeof(KRPCClassAttribute), false);
                    } catch (Exception exn) when (exn is TypeLoadException || exn is System.IO.FileNotFoundException ||
                                                  exn is System.IO.FileLoadException) {
                        continue;
                    }
                    if (attribute == null)
                        continue;
                    var key = ClassKey (attribute.ServiceId, attribute.ClassId);
                    Type[] existing;
                    result [key] = result.TryGetValue (key, out existing) ?
                        existing.Concat (new [] { type }).ToArray () : new [] { type };
                }
            }
            return result;
        }

        static bool References (Assembly assembly, string name)
        {
            try {
                foreach (var reference in assembly.GetReferencedAssemblies ())
                    if (reference.Name == name)
                        return true;
            } catch (NotSupportedException) {
                // A dynamic assembly
            }
            return false;
        }

        /// <summary>
        /// The type the info describes.
        /// </summary>
        public Type Type { get; private set; }

        TypeEncoding (Type type)
        {
            Type = type;
            if (type.Equals (typeof(byte[]))) {
                Kind = TypeKind.Bytes;
            } else if (type.IsSubclassOf (typeof(RemoteObject))) {
                Kind = TypeKind.Class;
                NewObject = ObjectConstructor (type);
            } else if (type.IsDefined (typeof(KRPCStructAttribute), false)) {
                Kind = TypeKind.Struct;
                var fields = StructFields (type);
                var fieldTypes = Array.ConvertAll (fields, field => field.PropertyType);
                Types = Array.ConvertAll (fields, FieldSpec);
                Items = StructItems (type, fields);
                NewTuple = StructConstructor (type, fieldTypes);
            } else if (IsATupleType (type)) {
                Kind = TypeKind.Tuple;
                var itemTypes = type.GetGenericArguments ();
                Types = Array.ConvertAll (itemTypes, TypeSpec.For);
                Items = TupleItems (itemTypes);
                NewTuple = TupleConstructor (itemTypes);
            } else if (IsAGenericType (type, typeof(IList<>))) {
                Kind = TypeKind.List;
                var itemTypes = type.GetGenericArguments ();
                Types = Array.ConvertAll (itemTypes, TypeSpec.For);
                New = Constructor (typeof(List<>).MakeGenericType (itemTypes));
            } else if (IsAGenericType (type, typeof(ISet<>))) {
                Kind = TypeKind.Set;
                var itemTypes = type.GetGenericArguments ();
                Types = Array.ConvertAll (itemTypes, TypeSpec.For);
                New = Constructor (typeof(HashSet<>).MakeGenericType (itemTypes));
                Add = SetAdder (type, itemTypes [0]);
            } else if (IsAGenericType (type, typeof(IDictionary<,>))) {
                Kind = TypeKind.Dictionary;
                var itemTypes = type.GetGenericArguments ();
                Types = Array.ConvertAll (itemTypes, TypeSpec.For);
                New = Constructor (typeof(Dictionary<,>).MakeGenericType (itemTypes));
            } else if (typeof(IMessage).IsAssignableFrom (type)) {
                Kind = TypeKind.Message;
            } else if (type.Equals (typeof(Event))) {
                Kind = TypeKind.Event;
            } else if (typeof(Procedure).IsAssignableFrom (type)) {
                Kind = TypeKind.Procedure;
            } else {
                Kind = TypeKind.Unsupported;
            }
        }

        /// <summary>
        /// Which kind of value the type carries.
        /// </summary>
        public TypeKind Kind { get; private set; }

        /// <summary>
        /// The specs of the values the type holds: the items of a tuple, the fields of a
        /// structure, the element of a list or a set, or the key and value of a dictionary.
        /// </summary>
        public TypeSpec[] Types { get; private set; }

        /// <summary>
        /// Build a remote object of the type, given the connection it lives on and its
        /// identifier on the server.
        /// </summary>
        public Func<IConnection, ulong, RemoteObject> NewObject { get; private set; }

        /// <summary>
        /// Build an empty collection to decode a list, a set or a dictionary into.
        /// </summary>
        public Func<object> New { get; private set; }

        /// <summary>
        /// Add a value to a set built by <see cref="New"/>.
        /// </summary>
        public Action<object, object> Add { get; private set; }

        /// <summary>
        /// Build a tuple, or a structure, from its items, in the order <see cref="Types"/>
        /// names them.
        /// </summary>
        public Func<object[], object> NewTuple { get; private set; }

        /// <summary>
        /// Take the items out of a tuple, or the fields out of a structure, in the order
        /// <see cref="Types"/> names them.
        /// </summary>
        public Func<object, object>[] Items { get; private set; }

        static Func<IConnection, ulong, RemoteObject> ObjectConstructor (Type type)
        {
            var connection = Expression.Parameter (typeof(IConnection));
            var id = Expression.Parameter (typeof(ulong));
            var constructor = type.GetConstructor (new [] { typeof(IConnection), typeof(ulong) });
            return Expression.Lambda<Func<IConnection, ulong, RemoteObject>> (
                Expression.New (constructor, connection, id), connection, id).Compile ();
        }

        static Func<object> Constructor (Type type)
        {
            return Expression.Lambda<Func<object>> (
                Expression.Convert (Expression.New (type), typeof(object))).Compile ();
        }

        static Action<object, object> SetAdder (Type type, Type valueType)
        {
            var set = Expression.Parameter (typeof(object));
            var item = Expression.Parameter (typeof(object));
            // The result of Add says whether the set already held the value, and is discarded.
            return Expression.Lambda<Action<object, object>> (
                Expression.Block (
                    Expression.Call (Expression.Convert (set, type), type.GetMethod ("Add"),
                                     Expression.Convert (item, valueType)),
                    Expression.Empty ()),
                set, item).Compile ();
        }

        /// <summary>
        /// The properties that carry the fields of a structure type, in the order the type
        /// declares them, which is the order their values are encoded in. Reflection does not
        /// promise an order for the properties of a type, so they are ordered by metadata token,
        /// which is assigned in declaration order.
        /// </summary>
        static PropertyInfo[] StructFields (Type type)
        {
            var fields = type.GetProperties (BindingFlags.Public | BindingFlags.Instance);
            Array.Sort (fields, (x, y) => x.MetadataToken.CompareTo (y.MetadataToken));
            return fields;
        }

        /// <summary>
        /// The spec of a field of a structure. A field whose type is Nullable&lt;T&gt; declares
        /// its own nullability; a reference-typed one is marked with KRPCNullable.
        /// </summary>
        static TypeSpec FieldSpec (PropertyInfo field)
        {
            if (field.IsDefined (typeof(KRPCNullableAttribute), false))
                return TypeSpec.Null (field.PropertyType);
            return TypeSpec.For (field.PropertyType);
        }

        static Func<object[], object> StructConstructor (Type type, Type[] fieldTypes)
        {
            var values = Expression.Parameter (typeof(object[]));
            var items = new Expression [fieldTypes.Length];
            for (var i = 0; i < fieldTypes.Length; i++)
                items [i] = Expression.Convert (
                    Expression.ArrayIndex (values, Expression.Constant (i)), fieldTypes [i]);
            return Expression.Lambda<Func<object[], object>> (
                Expression.Convert (
                    Expression.New (type.GetConstructor (fieldTypes), items), typeof(object)),
                values).Compile ();
        }

        static Func<object, object>[] StructItems (Type type, PropertyInfo[] fields)
        {
            var items = new Func<object, object> [fields.Length];
            for (var i = 0; i < fields.Length; i++) {
                var value = Expression.Parameter (typeof(object));
                items [i] = Expression.Lambda<Func<object, object>> (
                    Expression.Convert (
                        Expression.Property (Expression.Convert (value, type), fields [i]),
                        typeof(object)),
                    value).Compile ();
            }
            return items;
        }

        static Type TupleType (Type[] valueTypes)
        {
            var generic = Type.GetType (
                "System.Tuple`" + valueTypes.Length.ToString (CultureInfo.InvariantCulture));
            return generic.MakeGenericType (valueTypes);
        }

        static Func<object[], object> TupleConstructor (Type[] valueTypes)
        {
            var values = Expression.Parameter (typeof(object[]));
            var items = new Expression [valueTypes.Length];
            for (var i = 0; i < valueTypes.Length; i++)
                items [i] = Expression.Convert (
                    Expression.ArrayIndex (values, Expression.Constant (i)), valueTypes [i]);
            return Expression.Lambda<Func<object[], object>> (
                Expression.Convert (
                    Expression.New (TupleType (valueTypes).GetConstructor (valueTypes), items),
                    typeof(object)),
                values).Compile ();
        }

        static Func<object, object>[] TupleItems (Type[] valueTypes)
        {
            var tupleType = TupleType (valueTypes);
            var items = new Func<object, object> [valueTypes.Length];
            for (var i = 0; i < valueTypes.Length; i++) {
                var tuple = Expression.Parameter (typeof(object));
                var name = "Item" + (i + 1).ToString (CultureInfo.InvariantCulture);
                items [i] = Expression.Lambda<Func<object, object>> (
                    Expression.Convert (
                        Expression.Property (Expression.Convert (tuple, tupleType),
                                             tupleType.GetProperty (name)),
                        typeof(object)),
                    tuple).Compile ();
            }
            return items;
        }

        static bool IsATupleType (Type type)
        {
            return
            IsAGenericType (type, typeof(Tuple<>)) ||
            IsAGenericType (type, typeof(Tuple<,>)) ||
            IsAGenericType (type, typeof(Tuple<,,>)) ||
            IsAGenericType (type, typeof(Tuple<,,,>)) ||
            IsAGenericType (type, typeof(Tuple<,,,,>)) ||
            IsAGenericType (type, typeof(Tuple<,,,,,>)) ||
            IsAGenericType (type, typeof(Tuple<,,,,,,>)) ||
            IsAGenericType (type, typeof(Tuple<,,,,,,,>));
        }

        static bool IsAGenericType (Type type, Type genericType)
        {
            while (!ReferenceEquals (type, null)) {
                if (type.IsGenericType && type.GetGenericTypeDefinition ().Equals (genericType))
                    return true;
                foreach (var intType in type.GetInterfaces())
                    if (IsAGenericType (intType, genericType))
                        return true;
                type = type.BaseType;
            }
            return false;
        }
    }
}
