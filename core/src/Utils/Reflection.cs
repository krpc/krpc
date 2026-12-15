using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace KRPC.Utils
{
    static class Reflection
    {
        /// <summary>
        /// The assemblies that can declare an attribute of the given assembly.
        /// </summary>
        static IEnumerable<Assembly> Referencing (Assembly referenced)
        {
            return AppDomain.CurrentDomain.GetAssemblies ().Where (x => CanDeclare (x, referenced));
        }

        /// <summary>
        /// The types of the assemblies that can declare an attribute of the given assembly. An
        /// assembly whose types fail to load is skipped, as reading an attribute of one of its
        /// types can throw, and GetUnloadableAssemblies reports it.
        /// </summary>
        static IEnumerable<Type> AllTypes (Assembly referenced)
        {
            foreach (var assembly in Referencing (referenced)) {
                Type[] types;
                try {
                    types = assembly.GetTypes ();
                } catch (ReflectionTypeLoadException) {
                    continue;
                }
                foreach (var type in types)
                    yield return type;
            }
        }

        static readonly Dictionary<Assembly, KeyValuePair<int, Dictionary<string, Type>>> typeIndexes =
            new Dictionary<Assembly, KeyValuePair<int, Dictionary<string, Type>>> ();

        /// <summary>
        /// Returns the type with the specified full name, from the assemblies that can declare
        /// an attribute of the given assembly, or null if no such type exists. A nested type's
        /// name separates it from the declaring type with either '+' or '.'.
        /// </summary>
        /// <remarks>
        /// The index of the types by name is built on the first call, and rebuilt when an
        /// assembly loads.
        /// </remarks>
        public static Type GetType (string name, Assembly referenced)
        {
            Type result;
            GetTypeIndex (referenced).TryGetValue (name.Replace ('+', '.'), out result);
            return result;
        }

        static Dictionary<string, Type> GetTypeIndex (Assembly referenced)
        {
            var assemblyCount = AppDomain.CurrentDomain.GetAssemblies ().Length;
            KeyValuePair<int, Dictionary<string, Type>> entry;
            if (typeIndexes.TryGetValue (referenced, out entry) && entry.Key == assemblyCount)
                return entry.Value;
            var index = new Dictionary<string, Type> ();
            foreach (var type in AllTypes (referenced)) {
                if (type.FullName == null)
                    continue;
                var name = type.FullName.Replace ('+', '.');
                if (!index.ContainsKey (name))
                    index [name] = type;
            }
            typeIndexes [referenced] = new KeyValuePair<int, Dictionary<string, Type>> (assemblyCount, index);
            return index;
        }

        /// <summary>
        /// Returns all types with the specified attribute, from all assemblies.
        /// </summary>
        public static IEnumerable<Type> GetTypesWith<TAttribute> ()
            where TAttribute : Attribute
        {
            var attributeAssembly = typeof(TAttribute).Assembly;
            foreach (var type in AllTypes (attributeAssembly)) {
                if (type.IsDefined (typeof(TAttribute), false))
                    yield return type;
            }
        }

        /// <summary>
        /// Returns all methods within a given type that have the specified attribute.
        /// </summary>
        public static IEnumerable<MethodInfo> GetMethodsWith<TAttribute> (Type cls)
            where TAttribute : Attribute
        {
            foreach (var method in cls.GetMethods ()) {
                if (method.IsDefined (typeof(TAttribute), false)) {
                    yield return method;
                }
            }
        }

        /// <summary>
        /// Whether the given assembly can declare the given attribute, which it can only do by
        /// being, or by referencing, the assembly the attribute comes from.
        /// </summary>
        internal static bool CanDeclare (Assembly assembly, Assembly attributeAssembly)
        {
            if (assembly == attributeAssembly)
                return true;
            var name = attributeAssembly.GetName ().Name;
            foreach (var reference in assembly.GetReferencedAssemblies ()) {
                if (reference.Name == name)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// The assemblies that reference the given assembly and have types that fail to load,
        /// such as from a missing dependency, each with the reason. The attribute searches skip
        /// them.
        /// </summary>
        public static IEnumerable<KeyValuePair<Assembly, string>> GetUnloadableAssemblies (Assembly referenced)
        {
            foreach (var assembly in Referencing (referenced)) {
                string reason = null;
                try {
                    assembly.GetTypes ();
                } catch (ReflectionTypeLoadException exn) {
                    var messages = exn.LoaderExceptions.Where (x => x != null).Select (x => x.Message).Distinct ().ToArray ();
                    reason = messages.Length > 0 ? string.Join ("; ", messages) : exn.Message;
                }
                if (reason != null)
                    yield return new KeyValuePair<Assembly, string> (assembly, reason);
            }
        }

        /// <summary>
        /// Returns all methods in static classes with the specified attribute. Only the
        /// assemblies that can declare the attribute are searched, which leaves the rest of a
        /// modded game untouched. A class that is not public is searched along with the rest, so
        /// that the caller can report the members it puts out of reach.
        /// </summary>
        public static IEnumerable<MethodInfo> GetStaticClassMethodsWith<TAttribute> ()
            where TAttribute : Attribute
        {
            var attributeAssembly = typeof(TAttribute).Assembly;
            foreach (var type in AllTypes (attributeAssembly)) {
                if (!type.IsStatic ())
                    continue;
                foreach (var method in GetMethodsWith<TAttribute> (type))
                    yield return method;
            }
        }

        /// <summary>
        /// Returns the methods and properties, public or not, that have the specified
        /// attribute. Only the assemblies that reference the attribute's assembly are searched.
        /// </summary>
        public static IEnumerable<MemberInfo> GetMembersWith<TAttribute> ()
            where TAttribute : Attribute
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var attributeAssembly = typeof(TAttribute).Assembly;
            foreach (var type in AllTypes (attributeAssembly)) {
                foreach (var method in type.GetMethods (flags)) {
                    if (method.IsDefined (typeof(TAttribute), false))
                        yield return method;
                }
                foreach (var property in type.GetProperties (flags)) {
                    if (property.IsDefined (typeof(TAttribute), false))
                        yield return property;
                }
            }
        }

        /// <summary>
        /// Returns the classes derived from <typeparamref name="T"/> that are not abstract. Only
        /// the assemblies that reference the base class's assembly are searched.
        /// </summary>
        public static IEnumerable<Type> GetSubclasses<T> ()
        {
            var baseAssembly = typeof(T).Assembly;
            foreach (var type in AllTypes (baseAssembly)) {
                if (type.IsClass && !type.IsAbstract && type.IsSubclassOf (typeof(T)))
                    yield return type;
            }
        }

        /// <summary>
        /// Returns all properties within a given type that have the specified attribute.
        /// </summary>
        public static IEnumerable<PropertyInfo> GetPropertiesWith<TAttribute> (Type cls)
            where TAttribute : Attribute
        {
            foreach (var property in cls.GetProperties ()) {
                if (property.IsDefined (typeof(TAttribute), false)) {
                    yield return property;
                }
            }
        }

        /// <summary>
        /// The member's attribute of type T, not inherited. Throws an exception if the member
        /// does not have exactly one.
        /// </summary>
        public static T GetAttribute<T> (ICustomAttributeProvider member)
        {
            object[] attributes = member.GetCustomAttributes (typeof(T), false);
            if (attributes.Length != 1)
                throw new ArgumentException (
                    "Expected one " + typeof(T).Name + " on " + member + ", found " + attributes.Length, nameof (member));
            return (T)attributes [0];
        }

        /// <summary>
        /// The member's attributes of type T, not inherited, in the order they are declared.
        /// </summary>
        public static IEnumerable<T> GetAttributes<T> (ICustomAttributeProvider member)
        {
            return member.GetCustomAttributes (typeof(T), false).Cast<T> ();
        }

        /// <summary>
        /// Whether the member has one attribute of type T, not inherited.
        /// </summary>
        public static bool HasAttribute<T> (ICustomAttributeProvider member)
        {
            return member.GetCustomAttributes (typeof(T), false).Length == 1;
        }

        /// <summary>
        /// Whether the type is a static class.
        /// </summary>
        public static bool IsStatic (this Type type)
        {
            return type.IsAbstract && type.IsSealed;
        }

        /// <summary>
        /// Whether the property is static.
        /// </summary>
        public static bool IsStatic (this PropertyInfo property)
        {
            return (property.GetGetMethod () == null || property.GetGetMethod ().IsStatic) && (property.GetSetMethod () == null || property.GetSetMethod ().IsStatic);
        }

        /// <summary>
        /// The property, public or not, that the given method is an accessor of, or null if it
        /// is not an accessor.
        /// </summary>
        public static PropertyInfo GetAccessorProperty (MethodInfo method)
        {
            if (!method.IsSpecialName)
                return null;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            return method.DeclaringType.GetProperties (flags).FirstOrDefault (
                x => x.GetGetMethod (true) == method || x.GetSetMethod (true) == method);
        }

        /// <summary>
        /// Whether a type is public, or public and nested in another type.
        /// </summary>
        public static bool IsPublicType (this Type type)
        {
            return type.IsPublic || type.IsNestedPublic;
        }

        /// <summary>
        /// Whether the property is public.
        /// </summary>
        public static bool IsPublic (this PropertyInfo property)
        {
            return (property.GetGetMethod () == null || property.GetGetMethod ().IsPublic) && (property.GetSetMethod () == null || property.GetSetMethod ().IsPublic);
        }

        /// <summary>
        /// Whether the type is, derives from or implements a construction of the generic type.
        /// </summary>
        public static bool IsGenericType (Type type, Type genericType)
        {
            while (type != null) {
                if (type.IsGenericType && type.GetGenericTypeDefinition () == genericType)
                    return true;
                foreach (var intType in type.GetInterfaces())
                    if (IsGenericType (intType, genericType))
                        return true;
                type = type.BaseType;
            }
            return false;
        }
    }
}
