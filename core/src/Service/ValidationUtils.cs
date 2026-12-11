using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service
{
    static class ValidationUtils
    {
        static Regex identifierPattern = new Regex ("^[A-Z][A-Za-z0-9]*\\z");
        static Regex namePattern = new Regex ("^[A-Za-z][A-Za-z0-9]*\\z");

        /// <summary>
        /// Returns true if the given identifier is a valid kRPC identifier.
        /// A valid identifier is a non-zero length string, containing ASCII letters and numbers,
        /// starting with an uppercase letter.
        /// </summary>
        public static bool IsAValidIdentifier (string identifier)
        {
            return identifierPattern.IsMatch (identifier);
        }

        /// <summary>
        /// Check that no public instance member of the given class, or of a class between it
        /// and its base KRPCClass, shares its name with an instance member exposed by that
        /// base, whether it overrides or hides the member. Clients call an inherited member
        /// through the base class, and match members by name. Also check that no static method
        /// it exposes shares its name with one exposed by a base class.
        /// </summary>
        public static void ValidateKRPCClassInheritedMembers (Type cls)
        {
            var baseType = TypeUtils.GetClassBase (cls);
            if (baseType == null)
                return;
            var inherited = new HashSet<string> ();
            foreach (var method in Reflection.GetMethodsWith<KRPCMethodAttribute> (baseType)) {
                if (!method.IsStatic)
                    inherited.Add (method.Name);
            }
            foreach (var property in Reflection.GetPropertiesWith<KRPCPropertyAttribute> (baseType))
                inherited.Add (property.Name);
            var inheritedStatic = new HashSet<string> (
                baseType.GetMethods (BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where (Reflection.HasAttribute<KRPCMethodAttribute>).Select (x => x.Name));
            const BindingFlags flags =
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            for (var type = cls; type != baseType; type = type.BaseType) {
                foreach (var method in type.GetMethods (flags)) {
                    // A static method sharing its name with one of a base class hides it, which
                    // the C# and Java clients cannot generate for every signature
                    if (method.IsStatic) {
                        if (Reflection.HasAttribute<KRPCMethodAttribute> (method) && inheritedStatic.Contains (method.Name))
                            throw new ServiceException (
                                type + "." + method.Name + " shares its name with a static method of the base class " +
                                baseType + "; rename it");
                        continue;
                    }
                    var name = MemberName (method);
                    if (!inherited.Contains (name))
                        continue;
                    var overrides = method.GetBaseDefinition ().DeclaringType != type;
                    throw new ServiceException (
                        type + "." + name + (overrides ? " overrides" : " hides") +
                        " a member of the base class " + baseType +
                        (overrides ? "; an exposed member cannot be overridden" : "; rename it"));
                }
            }
        }

        // The name of a method, or of the property an accessor belongs to
        static string MemberName (MethodInfo method)
        {
            var property = Reflection.GetAccessorProperty (method);
            return property != null ? property.Name : method.Name;
        }

        /// <summary>
        /// Check that each KRPCProcedureId on the given class names a member the class inherits,
        /// once, and sets ids only for the procedures that member has. A base class that is not
        /// a KRPCClass cannot carry the attribute.
        /// </summary>
        public static void ValidateKRPCProcedureIds (Type cls)
        {
            for (var type = cls.BaseType; type != null; type = type.BaseType) {
                if (!Reflection.HasAttribute<KRPCClassAttribute> (type) &&
                    Reflection.GetAttributes<KRPCProcedureIdAttribute> (type).Any ())
                    throw new ServiceException (
                        "KRPCProcedureId is applied to " + type + ", a base of " + cls +
                        " that is not a KRPCClass; apply it to " + cls);
            }
            var methods = new HashSet<string> ();
            foreach (var method in Reflection.GetMethodsWith<KRPCMethodAttribute> (cls)) {
                if (method.DeclaringType != cls)
                    methods.Add (method.Name);
            }
            var properties = new Dictionary<string, PropertyInfo> ();
            foreach (var property in Reflection.GetPropertiesWith<KRPCPropertyAttribute> (cls)) {
                if (property.DeclaringType != cls)
                    properties [property.Name] = property;
            }
            var named = new HashSet<string> ();
            foreach (var attribute in Reflection.GetAttributes<KRPCProcedureIdAttribute> (cls)) {
                var context = "KRPCProcedureId on " + cls + " for " + attribute.Member;
                PropertyInfo property;
                if (methods.Contains (attribute.Member)) {
                    if (attribute.GetterId != 0 || attribute.SetterId != 0)
                        throw new ServiceException (context + " sets GetterId or SetterId, but the member is a method");
                    if (attribute.Id == 0)
                        throw new ServiceException (context + " does not set Id");
                } else if (properties.TryGetValue (attribute.Member, out property)) {
                    if (attribute.Id != 0)
                        throw new ServiceException (context + " sets Id, but the member is a property");
                    if (attribute.GetterId == 0 && attribute.SetterId == 0)
                        throw new ServiceException (context + " sets neither GetterId nor SetterId");
                    ValidateAccessorIds (context, attribute.GetterId, attribute.SetterId,
                                         property.GetGetMethod () != null, property.GetSetMethod () != null);
                } else {
                    throw new ServiceException (context + " does not name a member the class inherits");
                }
                if (!named.Add (attribute.Member))
                    throw new ServiceException (context + " is applied more than once");
            }
        }

        /// <summary>
        /// Check the accessors of a KRPCProperty of a service or a class: its settings name only
        /// accessors it has, and no accessor sets its own nullability.
        /// </summary>
        static void ValidatePropertyAccessors (PropertyInfo property)
        {
            var setter = GetPropertySetter (property);
            ValidatePropertyAccessors (property, property.GetGetMethod () != null, setter != null);
            ValidateAccessorsNotNullable (property, property.GetAccessors (true).Concat (new [] { setter }));
        }

        /// <summary>
        /// Check that a property sets an id or a game scene only for an accessor it has.
        /// </summary>
        static void ValidatePropertyAccessors (MemberInfo property, bool hasGetter, bool hasSetter)
        {
            var attribute = Reflection.GetAttribute<KRPCPropertyAttribute> (property);
            var context = "KRPCProperty " + property;
            ValidateAccessorIds (context, attribute.GetterId, attribute.SetterId, hasGetter, hasSetter);
            if (attribute.GetterGameScene != GameScene.Inherit && !hasGetter)
                throw new ServiceException (context + " sets GetterGameScene, but has no getter");
            if (attribute.SetterGameScene != GameScene.Inherit && !hasSetter)
                throw new ServiceException (context + " sets SetterGameScene, but has no setter");
        }

        /// <summary>
        /// The members a type declares, of any access, static or not.
        /// </summary>
        internal const BindingFlags DeclaredMembers = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        static readonly IDictionary<Type, ILookup<string, MethodInfo>> propertySetters =
            new Dictionary<Type, ILookup<string, MethodInfo>> ();

        /// <summary>
        /// The methods of a type marked KRPCPropertySetter, by the name of their property.
        /// </summary>
        static ILookup<string, MethodInfo> PropertySetters (Type type)
        {
            return propertySetters.GetOrAdd (type, t => t.GetMethods (DeclaredMembers)
                .Where (x => x.IsDefined (typeof(KRPCPropertySetterAttribute), false))
                .ToLookup (x => Reflection.GetAttribute<KRPCPropertySetterAttribute> (x).Property));
        }

        /// <summary>
        /// The type of a kRPC property's value: the property's type, or T for a property whose
        /// getter is an operation of type <c>Operation&lt;T&gt;</c>.
        /// </summary>
        static Type PropertyValueType (PropertyInfo property)
        {
            var type = property.PropertyType;
            return type.IsGenericType && type.GetGenericTypeDefinition () == typeof(Operation<>) ?
                type.GetGenericArguments () [0] : type;
        }

        /// <summary>
        /// The setter of a kRPC property: its set accessor, or the method marked
        /// KRPCPropertySetter with its name, or null if it has neither. Throws if it has both,
        /// or more than one such method, or the method does not take the property's value and
        /// return an operation, or a property whose getter is an operation has a set accessor.
        /// </summary>
        public static MethodInfo GetPropertySetter (PropertyInfo property)
        {
            var accessor = property.GetSetMethod ();
            var methods = PropertySetters (property.DeclaringType) [property.Name].ToList ();
            var context = "KRPCProperty " + property.DeclaringType + "." + property.Name;
            var valueType = PropertyValueType (property);
            if (accessor != null && valueType != property.PropertyType)
                throw new ServiceException (
                    context + " has a getter that is an operation, and a set accessor; " +
                    "its setter must be a KRPCPropertySetter");
            if (methods.Count == 0)
                return accessor;
            if (methods.Count > 1)
                throw new ServiceException (context + " has more than one KRPCPropertySetter");
            if (accessor != null)
                throw new ServiceException (context + " has a setter and a KRPCPropertySetter");
            var method = methods [0];
            var parameters = method.GetParameters ();
            var isStatic = property.IsStatic ();
            if (!method.IsPublic || method.IsStatic != isStatic || parameters.Length != 1 ||
                parameters [0].ParameterType != valueType || method.ReturnType != typeof(Operation) ||
                Reflection.HasAttribute<KRPCProcedureAttribute> (method) || Reflection.HasAttribute<KRPCMethodAttribute> (method))
                throw new ServiceException (
                    "KRPCPropertySetter " + method + " of " + context + " is not a setter; it must be public" +
                    (isStatic ? " static" : " non-static") + ", take a " + valueType +
                    ", return an Operation, and be no KRPCProcedure or KRPCMethod");
            return method;
        }

        /// <summary>
        /// Check that no accessor of a property, KRPCPropertySetter method included, carries
        /// KRPCNullable on itself or its parameters. The two accessors share the nullability the
        /// property sets.
        /// </summary>
        static void ValidateAccessorsNotNullable (PropertyInfo property, IEnumerable<MethodInfo> accessors)
        {
            foreach (var accessor in accessors.Where (x => x != null)) {
                if (IsMarkedNullable (accessor))
                    throw new ServiceException (
                        "KRPCNullable on " + accessor + " of KRPCProperty " + property.DeclaringType + "." + property.Name +
                        "; a property's nullability is set on the property, for both accessors");
            }
        }

        // Whether KRPCNullable is on the method or one of its parameters
        static bool IsMarkedNullable (MethodInfo method)
        {
            return AttributeUtils.GetNullablePaths (method).Any () ||
                method.GetParameters ().Any (x => AttributeUtils.GetNullablePaths (x).Any ());
        }

        /// <summary>
        /// Check that ids are set only for the accessors a property has.
        /// </summary>
        static void ValidateAccessorIds (string context, uint getterId, uint setterId, bool hasGetter, bool hasSetter)
        {
            if (getterId != 0 && !hasGetter)
                throw new ServiceException (context + " sets GetterId, but has no getter");
            if (setterId != 0 && !hasSetter)
                throw new ServiceException (context + " sets SetterId, but has no setter");
        }

        /// <summary>
        /// Check if the string is a valid identifier for a kRPC service, procedure, property, class or method.
        /// </summary>
        public static void ValidateIdentifier (string name)
        {
            if (!IsAValidIdentifier (name))
                throw new ServiceException (name + " is not a valid kRPC identifier");
        }

        /// <summary>
        /// Check if the string is a valid name for a parameter or an enumeration value: ASCII
        /// letters and numbers, starting with a letter.
        /// </summary>
        public static void ValidateName (string name, string location)
        {
            if (name == null || !namePattern.IsMatch (name))
                throw new ServiceException ((name ?? "null") + " is not a valid kRPC name, for " + location);
        }

        /// <summary>
        /// Check the given type is a valid kRPC service
        /// 1. Must have KRPCService attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public static class
        /// 4. Must not be declared inside another kRPC service
        /// </summary>
        public static void ValidateKRPCService (Type type)
        {
            if (!Reflection.HasAttribute<KRPCServiceAttribute> (type))
                throw new ArgumentException (type + " does not have KRPCService attribute");
            var attribute = Reflection.GetAttribute<KRPCServiceAttribute> (type);
            ValidateIdentifier (attribute.Name ?? type.Name);
            if (!(type.IsPublicType () && type.IsStatic ()))
                throw new ServiceException ("KRPCService " + type + " is not public static");
            // Check it's not nested inside another KRPCService
            var declaringType = type.DeclaringType;
            while (declaringType != null) {
                if (Reflection.HasAttribute<KRPCServiceAttribute> (declaringType))
                    throw new ServiceException ("KRPCService " + type + " must not be declared inside another KRPCService");
                declaringType = declaringType.DeclaringType;
            }
        }

        /// <summary>
        /// Check the service that the given class, enumeration, structure or exception type is
        /// declared in, when its attribute does not name the service. The type must be valid.
        /// </summary>
        static void ValidateDeclaringService (Type type)
        {
            var declaringType = type.DeclaringType;
            if (declaringType != null && Reflection.HasAttribute<KRPCServiceAttribute> (declaringType))
                ValidateKRPCService (declaringType);
        }

        /// <summary>
        /// Check the given method is a valid kRPC procedure
        /// 1. Must have KRPCProcedure attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public static method
        /// 4. Must be declared inside a kRPC service
        /// </summary>
        public static void ValidateKRPCProcedure (MethodBase method)
        {
            if (!Reflection.HasAttribute<KRPCProcedureAttribute> (method))
                throw new ArgumentException (method + " does not have KRPCProcedure attribute");
            ValidateIdentifier (method.Name);
            if (!(method.IsPublic && method.IsStatic))
                throw new ServiceException ("KRPCProcedure " + method + " is not public static");
            var declaringType = method.DeclaringType;
            if (declaringType == null || !Reflection.HasAttribute<KRPCServiceAttribute> (declaringType))
                throw new ServiceException ("KRPCProcedure " + method + " is not declared inside a KRPCService");
        }

        /// <summary>
        /// Check the given type is a valid kRPC property
        /// 1. Must have KRPCProperty attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public static property
        /// 4. Must be declared inside a kRPC service
        /// </summary>
        public static void ValidateKRPCProperty (PropertyInfo property)
        {
            if (!Reflection.HasAttribute<KRPCPropertyAttribute> (property))
                throw new ArgumentException (property + " does not have KRPCProperty attribute");
            ValidateIdentifier (property.Name);
            if (!(property.IsPublic () && property.IsStatic ()))
                throw new ServiceException ("KRPCProperty " + property + " is not public static");
            var declaringType = property.DeclaringType;
            if (declaringType == null || !Reflection.HasAttribute<KRPCServiceAttribute> (declaringType))
                throw new ServiceException ("KRPCProperty " + property + " is not declared inside a KRPCService");
            ValidatePropertyAccessors (property);
        }

        /// <summary>
        /// Check the given type is a valid kRPC class
        /// 1. Must have KRPCClass attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public non-static class
        /// 4. Must be declared inside a kRPC service if it doesn't have the service explicitly set
        /// 5. Must not be declared inside a kRPC service if it does have the service explicitly set
        /// 6. The kRPC service it is declared inside must be valid
        /// 7. Must not be generic
        /// </summary>
        public static void ValidateKRPCClass (Type type)
        {
            if (!Reflection.HasAttribute<KRPCClassAttribute> (type))
                throw new ArgumentException (type + " does not have KRPCClass attribute");
            var attribute = Reflection.GetAttribute<KRPCClassAttribute> (type);
            if (type.IsGenericType)
                throw new ServiceException ("KRPCClass " + type + " is generic");
            ValidateIdentifier (type.Name);
            if (!(type.IsPublicType () && !type.IsStatic ()))
                throw new ServiceException ("KRPCClass " + type + " is not public non-static");
            ValidateTypePlacement (type, attribute, "KRPCClass");
            ValidateDeclaringService (type);
        }

        /// <summary>
        /// Check the given type is a valid kRPC enumeration
        /// 1. Must have KRPCEnum attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public enum
        /// 4. Underlying type must be a 32-bit signed integer (int)
        /// 5. Must be declared inside a kRPC service if it doesn't have the service explicitly set
        /// 6. Must not be declared inside a kRPC service if it does have the service explicitly set
        /// 7. A flags enumeration must have values that are 0, a single bit, or a union of single
        ///    bits it declares, and no negative value
        /// 8. The kRPC service it is declared inside must be valid
        /// </summary>
        public static void ValidateKRPCEnum (Type type)
        {
            if (!Reflection.HasAttribute<KRPCEnumAttribute> (type))
                throw new ArgumentException (type + " does not have KRPCEnum attribute");
            var attribute = Reflection.GetAttribute<KRPCEnumAttribute> (type);
            ValidateIdentifier (type.Name);
            if (!type.IsPublicType ())
                throw new ServiceException ("KRPCEnum " + type + " is not public");
            if (Enum.GetUnderlyingType (type) != typeof(int))
                throw new ServiceException ("KRPCEnum " + type + " has underlying type " + Enum.GetUnderlyingType (type) + "; but only int is supported");
            if (Enumerations.IsFlags (type))
                Enumerations.ValidateFlags (type);
            ValidateTypePlacement (type, attribute, "KRPCEnum");
            ValidateDeclaringService (type);
        }

        /// <summary>
        /// Check the given class, enumeration, structure or exception type is declared inside
        /// a kRPC service if its attribute does not name the service, and otherwise that the name
        /// is a valid identifier and the type is not declared inside a kRPC service. The kind
        /// names the attribute in the messages.
        /// </summary>
        static void ValidateTypePlacement (Type type, ITypeAttribute attribute, string kind)
        {
            var declaringType = type.DeclaringType;
            if (attribute.Service == null) {
                if (declaringType == null || !Reflection.HasAttribute<KRPCServiceAttribute> (declaringType))
                    throw new ServiceException (kind + " " + type + " is not declared inside a KRPCService");
                return;
            }
            ValidateIdentifier (attribute.Service);
            while (declaringType != null) {
                if (Reflection.HasAttribute<KRPCServiceAttribute> (declaringType))
                    throw new ServiceException (kind + " " + type + " is declared inside a KRPCService, but has the service name explicitly set");
                declaringType = declaringType.DeclaringType;
            }
        }

        /// <summary>
        /// Check the given type is a valid kRPC structure
        /// 1. Must have KRPCStruct attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public non-generic value type
        /// 4. Must be declared inside a kRPC service if it doesn't have the service explicitly set
        /// 5. Must not be declared inside a kRPC service if it does have the service explicitly set
        /// 6. Must have valid fields, see <see cref="ValidateStructFields"/>
        /// 7. The kRPC service it is declared inside must be valid
        /// </summary>
        public static void ValidateKRPCStruct (Type type)
        {
            if (!Reflection.HasAttribute<KRPCStructAttribute> (type))
                throw new ArgumentException (type + " does not have KRPCStruct attribute");
            var attribute = Reflection.GetAttribute<KRPCStructAttribute> (type);
            // Note: AttributeUsage already restricts KRPCStruct to value types
            ValidateIdentifier (type.Name);
            if (!type.IsPublicType ())
                throw new ServiceException ("KRPCStruct " + type + " is not public");
            if (type.IsGenericType)
                throw new ServiceException ("KRPCStruct " + type + " is generic");
            ValidateTypePlacement (type, attribute, "KRPCStruct");
            ValidateStructFields (type);
            ValidateDeclaringService (type);
        }

        /// <summary>
        /// Check the fields of the given structure type
        /// 1. Every property marked as a field must have a valid identifier
        /// 2. Every property marked as a field must be a public instance property with both a
        ///    getter and a setter, so that a value can be both read and constructed
        /// 3. Every field must have a valid kRPC type
        /// 4. A field must not set a game scene or an id, for itself or an accessor
        /// 5. An accessor of a field must not carry KRPCNullable
        /// 6. There must be at least one field
        /// 7. The structure may contain itself only through a list
        /// </summary>
        public static void ValidateStructFields (Type type)
        {
            foreach (var property in Reflection.GetPropertiesWith<KRPCPropertyAttribute> (type)) {
                ValidateIdentifier (property.Name);
                if (!property.IsPublic () || property.IsStatic ())
                    throw new ServiceException ("KRPCStruct " + type + " field " + property.Name + " is not a public instance property");
                if (property.GetGetMethod () == null || property.GetSetMethod () == null)
                    throw new ServiceException ("KRPCStruct " + type + " field " + property.Name + " does not have both a getter and a setter");
                if (!TypeUtils.IsAValidType (property.PropertyType))
                    throw new ServiceException ("KRPCStruct " + type + " field " + property.Name + " has type " + property.PropertyType + ", which is not a valid kRPC type");
                if (TypeUtils.HoldsAnEvent (property.PropertyType))
                    throw new ServiceException ("KRPCStruct " + type + " field " + property.Name + " holds an event, which a struct field cannot");
                if (TypeUtils.HoldsACall (property.PropertyType))
                    throw new ServiceException ("KRPCStruct " + type + " field " + property.Name + " holds a call, which a struct field cannot");
                var propertyAttribute = Reflection.GetAttribute<KRPCPropertyAttribute> (property);
                if (propertyAttribute.GameScene != GameScene.Inherit ||
                    propertyAttribute.GetterGameScene != GameScene.Inherit ||
                    propertyAttribute.SetterGameScene != GameScene.Inherit)
                    throw new ServiceException ("KRPCStruct " + type + " field " + property.Name + " sets a game scene, which struct fields cannot do");
                if (propertyAttribute.GetterId != 0 || propertyAttribute.SetterId != 0)
                    throw new ServiceException ("KRPCStruct " + type + " field " + property.Name + " sets an id, which struct fields cannot do");
                ValidateAccessorsNotNullable (property, property.GetAccessors (true));
            }
            if (TypeUtils.GetStructFields (type).Count == 0)
                throw new ServiceException ("KRPCStruct " + type + " does not have any fields");
            CheckStructIsNotRecursive (type, TypeUtils.IsAStructType);
        }

        /// <summary>
        /// Check that the given structure type contains itself, if at all, only through a list.
        /// IsAStruct tells the structure types apart.
        /// </summary>
        internal static void CheckStructIsNotRecursive (Type type, Func<Type, bool> isAStruct)
        {
            CheckStructIsNotRecursive (type, type, new List<Type> (), isAStruct);
        }

        /// <summary>
        /// Check that the given structure type contains itself, if at all, only through a list.
        /// The list holds a structure as its element type, or through lists only. A list can be
        /// empty, so a value of the structure is finite. The check follows each field, and each element of
        /// a collection other than a list, and stops at a list of a structure.
        /// </summary>
        static void CheckStructIsNotRecursive (Type start, Type type, IList<Type> path, Func<Type, bool> isAStruct)
        {
            path.Add (type);
            foreach (var property in TypeUtils.GetStructFields (type)) {
                foreach (var fieldStructType in StructTypesIn (property.PropertyType, isAStruct, false)) {
                    if (fieldStructType == start)
                        throw new ServiceException ("KRPCStruct " + start + " contains itself other than through a list, via " +
                            string.Join (" -> ", path.Select (x => x.Name).Concat (new [] { start.Name }).ToArray ()));
                    if (!path.Contains (fieldStructType))
                        CheckStructIsNotRecursive (start, fieldStructType, path, isAStruct);
                }
            }
            path.RemoveAt (path.Count - 1);
        }

        /// <summary>
        /// The structure types that the given type is, or holds in a collection, other than
        /// those it holds through lists only. BelowList is whether the type is the element of a
        /// list, or of lists only.
        /// </summary>
        static IEnumerable<Type> StructTypesIn (Type type, Func<Type, bool> isAStruct, bool belowList)
        {
            type = System.Nullable.GetUnderlyingType (type) ?? type;
            if (isAStruct (type)) {
                if (!belowList)
                    yield return type;
            } else if (type.IsGenericType) {
                var isAList = Reflection.IsGenericType (type, typeof (IList<>));
                foreach (var argument in type.GetGenericArguments ()) {
                    foreach (var structType in StructTypesIn (argument, isAStruct, isAList))
                        yield return structType;
                }
            }
        }

        /// <summary>
        /// Check the given method is a valid kRPC class method
        /// 1. Must have KRPCMethod attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public method
        /// 4. Must be declared inside a class that is assignable from the given kRPC class
        /// The caller validates the class.
        /// </summary>
        public static void ValidateKRPCMethod (Type cls, MethodBase method)
        {
            if (!Reflection.HasAttribute<KRPCMethodAttribute> (method))
                throw new ArgumentException (method + " does not have KRPCMethod attribute");
            ValidateIdentifier (method.Name);
            if (!method.IsPublic)
                throw new ServiceException ("KRPCMethod " + method + " is not public");
            // Check the method is declared in the KRPCClass or a base of it
            var declaringType = method.DeclaringType;
            if (declaringType == null || !declaringType.IsAssignableFrom (cls))
                throw new ServiceException ("KRPCMethod " + method + " is not declared inside a KRPCClass");
        }

        /// <summary>
        /// Check the given type is a valid kRPC class property
        /// 1. Must have KRPCProperty attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public non-static property
        /// 4. Must be declared inside a class that is assignable from the given kRPC class
        /// The caller validates the class.
        /// </summary>
        public static void ValidateKRPCClassProperty (Type cls, PropertyInfo property)
        {
            if (!Reflection.HasAttribute<KRPCPropertyAttribute> (property))
                throw new ArgumentException (property + " does not have KRPCProperty attribute");
            ValidateIdentifier (property.Name);
            if (!(property.IsPublic () && !property.IsStatic ()))
                throw new ServiceException ("KRPCProperty " + property + " is not public non-static");
            // Check the property is declared in the KRPCClass or a base of it
            var declaringType = property.DeclaringType;
            if (declaringType == null || !declaringType.IsAssignableFrom (cls))
                throw new ServiceException ("KRPCProperty " + property + " is not declared inside a KRPCClass");
            ValidatePropertyAccessors (property);
        }

        /// <summary>
        /// Check the given method can add a member to a kRPC class
        /// 1. Must be a public static extension method
        /// 2. The type it extends must be a kRPC class
        /// The caller validates the class.
        /// </summary>
        public static void ValidateExtensionTarget (MethodInfo method)
        {
            var parameters = method.GetParameters ();
            if (!(method.IsPublic && method.IsStatic && TypeUtils.IsAnExtensionMethod (method) && parameters.Length > 0))
                throw new ServiceException ("Extension member " + method + " is not a public static extension method");
            var target = parameters [0].ParameterType;
            if (TypeUtils.IsAStructType (target))
                throw new ServiceException ("Extension member " + method + " extends the KRPCStruct " + target + "; only kRPC classes can be extended");
            if (!TypeUtils.IsAClassType (target))
                throw new ServiceException ("Extension member " + method + " does not extend a KRPCClass");
        }

        /// <summary>
        /// Check the given method is a valid kRPC extension method
        /// 1. Must have KRPCMethod attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public static extension method of a kRPC class
        /// </summary>
        public static void ValidateKRPCExtensionMethod (MethodInfo method)
        {
            if (!Reflection.HasAttribute<KRPCMethodAttribute> (method))
                throw new ArgumentException (method + " does not have KRPCMethod attribute");
            ValidateIdentifier (method.Name);
            ValidateExtensionTarget (method);
        }

        /// <summary>
        /// Check the given method is a valid kRPC extension property accessor
        /// 1. Must have KRPCProperty attribute
        /// 2. Must be named GetX or SetX, where X is a valid identifier
        /// 3. Must be a public static extension method of a kRPC class
        /// 4. A getter must take only the instance and return a value
        /// 5. A setter must take the instance and the value to set, and return nothing or an
        ///    operation
        /// 6. Must set its game scenes with GameScene, as the method is one accessor
        /// 7. A setter sets its nullability on its value parameter
        /// </summary>
        public static void ValidateKRPCExtensionProperty (MethodInfo method)
        {
            if (!Reflection.HasAttribute<KRPCPropertyAttribute> (method))
                throw new ArgumentException (method + " does not have KRPCProperty attribute");
            var isSetter = TypeUtils.IsAnExtensionPropertySetter (method);
            if (!isSetter && !method.Name.StartsWith ("Get", StringComparison.Ordinal))
                throw new ServiceException ("KRPCProperty " + method + " is not named GetX or SetX");
            ValidateIdentifier (TypeUtils.GetExtensionPropertyName (method));
            ValidateExtensionTarget (method);
            var numParameters = method.GetParameters ().Length;
            if (isSetter && !(numParameters == 2 && (method.ReturnType == typeof(void) || method.ReturnType == typeof(Operation))))
                throw new ServiceException ("KRPCProperty " + method + " is not a property setter; it must take the value to set and return nothing or an Operation");
            if (!isSetter && !(numParameters == 1 && method.ReturnType != typeof(void)))
                throw new ServiceException ("KRPCProperty " + method + " is not a property getter; it must take no arguments and return a value");
            var attribute = Reflection.GetAttribute<KRPCPropertyAttribute> (method);
            if (attribute.GetterGameScene != GameScene.Inherit || attribute.SetterGameScene != GameScene.Inherit)
                throw new ServiceException (
                    "KRPCProperty " + method + " sets GetterGameScene or SetterGameScene; " +
                    "the method of an extension property sets its game scenes with GameScene");
            if (isSetter && (attribute.Nullable || AttributeUtils.GetNullablePaths (method).Any ()))
                throw new ServiceException (
                    "KRPCProperty " + method + " is a setter that sets Nullable or KRPCNullable on itself; " +
                    "it marks its value parameter KRPCNullable");
            ValidatePropertyAccessors (method, !isSetter, isSetter);
        }

        /// <summary>
        /// Check the given type is a valid kRPC exception class
        /// 1. Must have KRPCException attribute
        /// 2. Must have a valid identifier
        /// 3. Must be a public non-static class
        /// 4. Must be declared inside a kRPC service if it doesn't have the service explicitly set
        /// 5. Must not be declared inside a kRPC service if it does have the service explicitly set
        /// 6. The kRPC service it is declared inside must be valid
        /// </summary>
        public static void ValidateKRPCException (Type type)
        {
            if (!Reflection.HasAttribute<KRPCExceptionAttribute> (type))
                throw new ArgumentException (type + " does not have KRPCException attribute");
            var attribute = Reflection.GetAttribute<KRPCExceptionAttribute> (type);
            ValidateIdentifier (type.Name);
            if (!(type.IsPublicType () && !type.IsStatic ()))
                throw new ServiceException ("KRPCException " + type + " is not public non-static");
            ValidateTypePlacement (type, attribute, "KRPCException");
            ValidateDeclaringService (type);
        }
    }
}
