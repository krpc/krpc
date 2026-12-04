using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Utils;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The classes derived from <see cref="Module{TPartModule}"/> and
    /// <see cref="NamedModule{TNames}"/>, by the part module type each stands for. The scanner
    /// builds the map from the classes it loads, and reports its errors.
    /// </summary>
    sealed class ModuleClasses : ClassCheck
    {
        internal delegate Module Constructor (Part part, ModuleRef reference);

        // A class and its constructor, or a null constructor for a key that two classes stand for
        struct Entry
        {
            public Type Class;
            public Constructor Constructor;
        }

        static Dictionary<Type, Entry> byType = new Dictionary<Type, Entry> ();
        static Dictionary<string, Entry> byName = new Dictionary<string, Entry> ();
        static readonly Dictionary<Type, Constructor> cache = new Dictionary<Type, Constructor> ();

        /// <summary>
        /// The constructor of the class that stands for the module type, or null if no class does.
        /// </summary>
        public static Constructor For (Type moduleType)
        {
            return cache.GetOrAdd (moduleType, Find);
        }

        // The class for the most derived type in the module type's chain that one class stands for.
        // At one type, a Module<TPartModule> class hides a NamedModule<TNames> class
        static Constructor Find (Type moduleType)
        {
            for (var type = moduleType; type != null && type != typeof (PartModule); type = type.BaseType) {
                Entry entry;
                if (byType.TryGetValue (type, out entry) && entry.Constructor != null)
                    return entry.Constructor;
                if (byName.TryGetValue (type.Name, out entry) && entry.Constructor != null)
                    return entry.Constructor;
            }
            return null;
        }

        public override IEnumerable<KeyValuePair<Type, string>> Check (IList<Type> classes)
        {
            var errors = new List<KeyValuePair<Type, string>> ();
            var types = new Dictionary<Type, Entry> ();
            var names = new Dictionary<string, Entry> ();
            foreach (var cls in classes) {
                var generic = GenericBase (cls);
                if (generic == null || cls.IsAbstract)
                    continue;
                var constructor = Accessor.Constructor<Constructor> (cls);
                if (constructor == null) {
                    errors.Add (new KeyValuePair<Type, string> (
                        cls, "Part modules are not returned as " + cls + ", as it has no constructor taking a Part and a ModuleRef"));
                    continue;
                }
                var entry = new Entry { Class = cls, Constructor = constructor };
                var argument = generic.GetGenericArguments () [0];
                if (generic.GetGenericTypeDefinition () == typeof (Module<>)) {
                    Add (types, argument, entry, errors);
                    continue;
                }
                IList<string> moduleNames;
                // The names come from the code of a mod's service, so any exception is its error
                try {
                    var create = Accessor.Constructor<Func<ModuleNames>> (argument);
                    if (create == null)
                        throw new InvalidOperationException (argument + " has no constructor taking no arguments");
                    moduleNames = create ().Names.Distinct ().ToList ();
                } catch (Exception exn) {
                    errors.Add (new KeyValuePair<Type, string> (
                        cls, "Part modules are not returned as " + cls + ", as its module names could not be read: " +
                        exn.Message));
                    continue;
                }
                foreach (var name in moduleNames)
                    Add (names, name, entry, errors);
            }
            byType = types;
            byName = names;
            cache.Clear ();
            return errors;
        }

        // A module type that two classes stand for takes the class of a base type, or is a plain Module
        static void Add<TKey> (
            Dictionary<TKey, Entry> entries, TKey key, Entry entry, IList<KeyValuePair<Type, string>> errors)
        {
            Entry other;
            if (!entries.TryGetValue (key, out other)) {
                entries [key] = entry;
                return;
            }
            errors.Add (new KeyValuePair<Type, string> (
                entry.Class, "Part module " + key + " is returned as neither " + other.Class + " nor " +
                entry.Class + ", as both stand for it"));
            entries [key] = new Entry { Class = other.Class };
        }

        // The Module<TPartModule> or NamedModule<TNames> that the class derives from, if any
        static Type GenericBase (Type cls)
        {
            for (var type = cls.BaseType; type != null && type != typeof (Module); type = type.BaseType) {
                if (!type.IsGenericType)
                    continue;
                var definition = type.GetGenericTypeDefinition ();
                if (definition == typeof (Module<>) || definition == typeof (NamedModule<>))
                    return type;
            }
            return null;
        }
    }
}
