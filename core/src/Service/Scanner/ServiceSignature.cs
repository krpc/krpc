using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using KRPC.Mods;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature of a kRPC service
    /// </summary>
    public sealed class ServiceSignature
    {
        /// <summary>
        /// The name of the service
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// The id of the service
        /// </summary>
        public uint Id { get; private set; }

        /// <summary>
        /// The static class that declares the service, or null for a service created by name.
        /// </summary>
        public Type UnderlyingType { get; private set; }

        /// <summary>
        /// Documentation for the service
        /// </summary>
        public string Documentation { get; private set; }

        /// <summary>
        /// A mapping from procedure names to signatures for all RPCs in this service
        /// </summary>
        public Dictionary<string,ProcedureSignature> Procedures { get; private set; } = new Dictionary<string, ProcedureSignature> ();

        /// <summary>
        /// The classes defined in this service
        /// </summary>
        public Dictionary<string,ClassSignature> Classes { get; private set; } = new Dictionary<string, ClassSignature> ();

        /// <summary>
        /// The enumerations defined in this service, and their allowed values
        /// </summary>
        public Dictionary<string,EnumerationSignature> Enumerations { get; private set; } = new Dictionary<string, EnumerationSignature> ();

        /// <summary>
        /// The structures defined in this service, and their fields
        /// </summary>
        public Dictionary<string,StructSignature> Structs { get; private set; } = new Dictionary<string, StructSignature> ();

        /// <summary>
        /// The exceptions defined in this service
        /// </summary>
        public Dictionary<string,ExceptionSignature> Exceptions { get; private set; } = new Dictionary<string, ExceptionSignature> ();

        /// <summary>
        /// The classes, enumerations, structures and exceptions defined in this service
        /// </summary>
        internal IEnumerable<TypeSignature> Types {
            get {
                return Classes.Values.Concat<TypeSignature> (Enumerations.Values)
                    .Concat (Structs.Values).Concat (Exceptions.Values);
            }
        }

        /// <summary>
        /// Whether the service is deprecated.
        /// </summary>
        public bool Deprecated { get; private set; }

        /// <summary>
        /// If the service is deprecated, the reason for its deprecation (may be empty).
        /// </summary>
        public string DeprecatedReason { get; private set; }

        /// <summary>
        /// The game scene of the service, to be inherited by procedures in the service.
        /// </summary>
        GameScene gameScene;

        /// <summary>
        /// The mod integrations the service's attributes require, or null if none.
        /// </summary>
        internal ModRequirement DeclaredRequiredMods { get; private set; }

        /// <summary>
        /// The type declaring each extension member added to this service, by procedure
        /// name, used when reporting a clash.
        /// </summary>
        readonly Dictionary<string,Type> extensionMembers = new Dictionary<string, Type> ();

        // The names declared more than once, by kind, left out by RemoveDuplicates
        readonly HashSet<string> duplicateProcedures = new HashSet<string> ();
        readonly HashSet<string> duplicateClasses = new HashSet<string> ();
        // The name of each class added, whether or not it passed its checks
        readonly HashSet<string> classNames = new HashSet<string> ();
        readonly HashSet<string> duplicateEnumerations = new HashSet<string> ();
        readonly HashSet<string> duplicateStructs = new HashSet<string> ();
        readonly HashSet<string> duplicateExceptions = new HashSet<string> ();

        /// <summary>
        /// Create a service signature from a C# type annotated with the KRPCService attribute
        /// </summary>
        internal ServiceSignature (Type type, uint id)
        {
            Name = AttributeUtils.GetServiceName (type);
            Id = id;
            UnderlyingType = type;
            Documentation = DocumentationUtils.ResolveCrefs (type.GetDocumentation ());
            gameScene = AttributeUtils.GetServiceGameScene (type);
            DeclaredRequiredMods = AttributeUtils.GetRequiredMod (type, null);
            string deprecatedReason;
            Deprecated = AttributeUtils.GetDeprecated (type, out deprecatedReason);
            DeprecatedReason = deprecatedReason;
        }

        /// <summary>
        /// Create a service with the given name.
        /// </summary>
        internal ServiceSignature (string name, uint id)
        {
            ValidationUtils.ValidateIdentifier (name);
            Name = name;
            Id = id;
            Documentation = string.Empty;
            gameScene = GameScene.All;
            DeprecatedReason = string.Empty;
        }

        /// <summary>
        /// Whether the procedure is an extension member, declared outside the class it extends.
        /// </summary>
        internal bool IsExtensionMember (string procedureName)
        {
            return extensionMembers.ContainsKey (procedureName);
        }

        /// <summary>
        /// Leave out every member whose name was declared more than once, the one added first
        /// included, so the outcome does not depend on the order of the scan. Adding the second
        /// one threw the error that reports it.
        /// </summary>
        internal void RemoveDuplicates ()
        {
            RemoveDuplicates (Procedures, duplicateProcedures);
            RemoveDuplicates (Classes, duplicateClasses);
            RemoveDuplicates (Enumerations, duplicateEnumerations);
            RemoveDuplicates (Structs, duplicateStructs);
            RemoveDuplicates (Exceptions, duplicateExceptions);
        }

        static void RemoveDuplicates<T> (IDictionary<string, T> members, ICollection<string> duplicates)
        {
            foreach (var name in duplicates)
                members.Remove (name);
            duplicates.Clear ();
        }

        /// <summary>
        /// Add a procedure to the service
        /// </summary>
        void AddProcedure (ProcedureSignature signature)
        {
            if (Procedures.ContainsKey (signature.Name)) {
                duplicateProcedures.Add (signature.Name);
                throw new ServiceException ("Procedure " + Name + "." + signature.Name + " is declared more than once, so each copy is unavailable");
            }
            Procedures [signature.Name] = signature;
        }

        /// <summary>
        /// Add a procedure to the service for the given method annotated with the KRPCProcedure attribute.
        /// </summary>
        internal void AddProcedure (MethodInfo method)
        {
            ValidationUtils.ValidateKRPCProcedure (method);
            string deprecatedReason;
            var deprecated = AttributeUtils.GetDeprecated (method, out deprecatedReason);
            AddProcedure (new ProcedureSignature (
                Name, ProcedureKind.Method, null, method.Name, AttributeUtils.GetMethodId (method), method.GetDocumentation (),
                new ProcedureHandler (method, AttributeUtils.GetNullable (method), AttributeUtils.GetNullablePaths (method)),
                AttributeUtils.GetProcedureGameScene(method, gameScene),
                deprecated, deprecatedReason,
                AttributeUtils.GetProcedureInternal (method),
                AttributeUtils.GetRequiredMod (method, DeclaredRequiredMods)));
        }

        /// <summary>
        /// Add a property to the service for the given property annotated with the KRPCProperty attribute.
        /// </summary>
        internal void AddProperty (PropertyInfo property)
        {
            ValidationUtils.ValidateKRPCProperty (property);
            var getter = property.GetGetMethod ();
            var setter = ValidationUtils.GetPropertySetter (property);
            var nullable = AttributeUtils.GetNullable (property);
            var nullablePaths = AttributeUtils.GetNullablePaths (property).ToList ();
            if (getter != null)
                AddPropertyProcedure (property, getter, nullable, nullablePaths, false);
            if (setter != null)
                AddPropertyProcedure (property, setter, nullable, nullablePaths, true);
        }

        void AddPropertyProcedure (
            PropertyInfo property, MethodInfo method, bool nullable,
            IList<IList<Position>> nullablePaths, bool isSetter)
        {
            var handler = AccessorHandler (method, nullable, nullablePaths, isSetter, null);
            string deprecatedReason;
            var deprecated = AttributeUtils.GetPropertyDeprecated (property, method, out deprecatedReason);
            AddProcedure (new ProcedureSignature (
                Name, isSetter ? ProcedureKind.Setter : ProcedureKind.Getter, null, property.Name,
                AttributeUtils.GetPropertyId (property, isSetter), property.GetDocumentation (), handler,
                AttributeUtils.GetPropertyGameScene(property, gameScene),
                deprecated, deprecatedReason,
                requiredMod: GetPropertyRequiredMod (property)));
        }

        /// <summary>
        /// The handler of a property accessor, of a class when the instance type is not null.
        /// For a getter the nullable flag and the paths apply to the return value. For a setter
        /// they apply to the synthesized value parameter, which cannot carry the attribute itself.
        /// </summary>
        static ProcedureHandler AccessorHandler (
            MethodInfo method, bool nullable, IList<IList<Position>> nullablePaths, bool isSetter,
            Type instanceType)
        {
            var handler = new ProcedureHandler (
                method, isSetter ? false : nullable,
                isSetter ? new List<IList<Position>> () : nullablePaths, instanceType);
            if (isSetter)
                handler.SetValueParameter (nullable, nullablePaths);
            return handler;
        }

        /// <summary>
        /// The mod integrations a property of the service requires. The Available property
        /// reports whether the mod is present, so it is exempt.
        /// </summary>
        ModRequirement GetPropertyRequiredMod (PropertyInfo property)
        {
            if (property.Name == "Available" && !Reflection.GetAttributes<RequiresModAttribute> (property).Any ())
                return null;
            return AttributeUtils.GetPropertyRequiredMod (property, DeclaredRequiredMods);
        }

        /// <summary>
        /// Add a class to the service for the given class type annotated with the KRPCClass
        /// attribute, with the game scenes and required mods its members take when they set
        /// none of their own, which the scanner resolves through the class hierarchy. Returns
        /// the name of the class.
        /// </summary>
        internal string AddClass (Type classType, GameScene classGameScene, ModRequirement classRequiredMods)
        {
            // The name is taken before the checks, so a copy that fails them still leaves out
            // the other copies
            var name = classType.Name;
            if (!classNames.Add (name)) {
                duplicateClasses.Add (name);
                throw new ServiceException ("Class " + Name + "." + name + " is declared more than once, so each copy is unavailable");
            }
            ValidationUtils.ValidateKRPCProcedureIds (classType);
            ValidationUtils.ValidateKRPCClassInheritedMembers (classType);
            Classes [name] = new ClassSignature (Name, Id, classType, classGameScene, classRequiredMods);
            return name;
        }

        /// <summary>
        /// Add an enum to the service for the given enum type annotated with the KRPCEnum attribute.
        /// </summary>
        internal void AddEnum (Type enumType)
        {
            var name = enumType.Name;
            if (Enumerations.ContainsKey (name)) {
                duplicateEnumerations.Add (name);
                throw new ServiceException ("Enumeration " + Name + "." + name + " is declared more than once, so each copy is unavailable");
            }
            var values = new List<EnumerationValueSignature> ();
            foreach (FieldInfo field in enumType.GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy (x => x.MetadataToken)) {
                string valueDeprecatedReason;
                var valueDeprecated = AttributeUtils.GetDeprecated (field, out valueDeprecatedReason);
                values.Add (new EnumerationValueSignature (Name, name, field.Name, (int)field.GetRawConstantValue (), field.GetDocumentation (), valueDeprecated, valueDeprecatedReason));
            }
            Enumerations [name] = new EnumerationSignature (Name, enumType, values);
        }

        /// <summary>
        /// Add a structure to the service for the given struct type annotated with the KRPCStruct attribute.
        /// </summary>
        internal void AddStruct (Type structType)
        {
            var name = structType.Name;
            if (Structs.ContainsKey (name)) {
                duplicateStructs.Add (name);
                throw new ServiceException ("Struct " + Name + "." + name + " is declared more than once, so each copy is unavailable");
            }
            var fields = new List<StructFieldSignature> ();
            foreach (var property in TypeUtils.GetStructFields (structType)) {
                string fieldDeprecatedReason;
                var fieldDeprecated = AttributeUtils.GetPropertyDeprecated (property, property.GetGetMethod (), out fieldDeprecatedReason);
                fields.Add (new StructFieldSignature (
                    Name, name, property.Name, TypeUtils.GetStructFieldSpec (structType, property),
                    property.GetDocumentation (), fieldDeprecated, fieldDeprecatedReason));
            }
            Structs [name] = new StructSignature (Name, structType, fields);
        }

        /// <summary>
        /// Add an exception to the service for the given exception type annotated with the KRPCException attribute.
        /// </summary>
        internal void AddException (Type exnType)
        {
            var name = exnType.Name;
            if (Exceptions.ContainsKey (name)) {
                duplicateExceptions.Add (name);
                throw new ServiceException ("Exception " + Name + "." + name + " is declared more than once, so each copy is unavailable");
            }
            Exceptions [name] = new ExceptionSignature (Name, exnType);
        }

        /// <summary>
        /// Add a class method to the given class in the given service for the given class type annotated with the KRPCClass attribute.
        /// </summary>
        internal void AddClassMethod (Type classType, MethodInfo method)
        {
            ValidationUtils.ValidateKRPCMethod (classType, method);
            var cls = classType.Name;
            CheckClassExists (cls);
            var id = AttributeUtils.GetClassMethodId (classType, method);
            string deprecatedReason;
            var deprecated = AttributeUtils.GetDeprecated (method, out deprecatedReason);
            var nullable = AttributeUtils.GetNullable (method);
            var nullablePaths = AttributeUtils.GetNullablePaths (method);
            var handler = new ProcedureHandler (method, nullable, nullablePaths, method.IsStatic ? null : classType);
            AddProcedure (new ProcedureSignature (
                Name, method.IsStatic ? ProcedureKind.StaticMethod : ProcedureKind.Method, cls, method.Name, id,
                method.GetDocumentation (), handler,
                AttributeUtils.GetMethodGameScene(method, Classes [cls].GameScene),
                deprecated, deprecatedReason,
                requiredMod: AttributeUtils.GetRequiredMod (method, Classes [cls].RequiredMods)));
        }

        /// <summary>
        /// Add a class property to the given class in the given service for the given property annotated with the KRPCProperty attribute.
        /// </summary>
        internal void AddClassProperty (Type classType, PropertyInfo property)
        {
            ValidationUtils.ValidateKRPCClassProperty (classType, property);
            var cls = classType.Name;
            CheckClassExists (cls);
            var getter = property.GetGetMethod ();
            var setter = ValidationUtils.GetPropertySetter (property);
            var nullable = AttributeUtils.GetNullable (property);
            var nullablePaths = AttributeUtils.GetNullablePaths (property).ToList ();
            if (getter != null)
                AddClassPropertyMethod (cls, classType, property, getter, nullable, nullablePaths, false);
            if (setter != null)
                AddClassPropertyMethod (cls, classType, property, setter, nullable, nullablePaths, true);
        }

        void AddClassPropertyMethod (
            string cls, Type classType, PropertyInfo property, MethodInfo method, bool nullable,
            IList<IList<Position>> nullablePaths, bool isSetter)
        {
            var handler = AccessorHandler (method, nullable, nullablePaths, isSetter, classType);
            string deprecatedReason;
            var deprecated = AttributeUtils.GetPropertyDeprecated (property, method, out deprecatedReason);
            AddProcedure (new ProcedureSignature (
                Name, isSetter ? ProcedureKind.Setter : ProcedureKind.Getter, cls, property.Name,
                AttributeUtils.GetClassPropertyId (classType, property, isSetter),
                property.GetDocumentation (), handler,
                AttributeUtils.GetPropertyGameScene(property, Classes [cls].GameScene),
                deprecated, deprecatedReason,
                requiredMod: AttributeUtils.GetPropertyRequiredMod (property, Classes [cls].RequiredMods)));
        }

        /// <summary>
        /// Add an extension method to the given class in the given service for the given
        /// method annotated with the KRPCMethod attribute.
        /// </summary>
        internal string AddClassExtensionMethod (Type classType, MethodInfo method)
        {
            ValidationUtils.ValidateKRPCExtensionMethod (method);
            CheckClassExists (classType.Name);
            return AddExtensionProcedure (ProcedureKind.Method, classType, method.Name, AttributeUtils.GetMethodId (method), method);
        }

        /// <summary>
        /// Add one accessor of an extension property to the given class in the given service
        /// for the given method annotated with the KRPCProperty attribute.
        /// </summary>
        internal string AddClassExtensionProperty (Type classType, MethodInfo method)
        {
            ValidationUtils.ValidateKRPCExtensionProperty (method);
            var cls = classType.Name;
            CheckClassExists (cls);
            var isSetter = TypeUtils.IsAnExtensionPropertySetter (method);
            var property = TypeUtils.GetExtensionPropertyName (method);
            var kind = isSetter ? ProcedureKind.Setter : ProcedureKind.Getter;
            CheckOtherAccessor (ProcedureSignature.EncodeName (OtherAccessor (kind), cls, property), method);
            return AddExtensionProcedure (kind, classType, property, AttributeUtils.GetPropertyId (method, isSetter), method);
        }

        void CheckClassExists (string cls)
        {
            if (!Classes.ContainsKey (cls))
                throw new ServiceException ("Class " + cls + " does not exist");
        }

        /// <summary>
        /// Check that the other accessor of an extension property, if the class has one, comes
        /// from the same extension. An accessor cannot be added to a property declared elsewhere.
        /// </summary>
        void CheckOtherAccessor (string procedureName, MethodInfo method)
        {
            if (!Procedures.ContainsKey (procedureName))
                return;
            Type owner;
            if (extensionMembers.TryGetValue (procedureName, out owner) && owner == method.DeclaringType)
                return;
            throw Clash (procedureName, method);
        }

        /// <summary>
        /// The error for an extension member that clashes with a procedure of the class. A class
        /// keeps its own member. Two extension members are both left out, as neither takes
        /// precedence.
        /// </summary>
        ServiceException Clash (string procedureName, MethodInfo method)
        {
            if (extensionMembers.ContainsKey (procedureName))
                LeaveOutExtensionMember (procedureName);
            Type owner;
            var declaredBy = extensionMembers.TryGetValue (procedureName, out owner) ? owner.ToString () : "the class itself";
            return new ServiceException (
                "Extension member " + method.DeclaringType + "." + method.Name + " clashes with " +
                Name + "." + procedureName + ", which is declared by " + declaredBy);
        }

        /// <summary>
        /// Leave out an extension member that clashes with one scanned after it, when
        /// <see cref="RemoveDuplicates"/> runs.
        /// </summary>
        internal void LeaveOutExtensionMember (string procedureName)
        {
            duplicateProcedures.Add (procedureName);
            // An accessor takes the other accessor of its property with it
            var procedure = Procedures [procedureName];
            if (procedure.IsProperty)
                duplicateProcedures.Add (ProcedureSignature.EncodeName (
                    OtherAccessor (procedure.Kind), procedure.ClassName, procedure.MemberName));
        }

        // The getter of a setter, and the setter of a getter
        static ProcedureKind OtherAccessor (ProcedureKind kind)
        {
            switch (kind) {
            case ProcedureKind.Getter:
                return ProcedureKind.Setter;
            case ProcedureKind.Setter:
                return ProcedureKind.Getter;
            default:
                throw new ArgumentException (kind + " is not a property accessor");
            }
        }

        /// <summary>
        /// The game scenes and mod integrations of an extension member called on an object of
        /// the given class: from the member, then the class that declares it, then the class.
        /// </summary>
        internal static Availability ExtensionAvailability (ProcedureKind kind, MethodInfo method, ClassSignature cls)
        {
            var gameScene = kind == ProcedureKind.Method
                ? AttributeUtils.GetMethodGameScene (method, cls.GameScene)
                : AttributeUtils.GetPropertyGameScene (method, cls.GameScene);
            var requiredMods = AttributeUtils.GetRequiredMod (
                method, AttributeUtils.GetRequiredMod (method.DeclaringType, cls.RequiredMods));
            return new Availability (gameScene, requiredMods);
        }

        /// <summary>
        /// Add an extension member to the given class. Returns the name of its procedure.
        /// </summary>
        string AddExtensionProcedure (ProcedureKind kind, Type classType, string member, uint id, MethodInfo method)
        {
            var cls = classType.Name;
            string deprecatedReason;
            var deprecated = AttributeUtils.GetDeprecated (method, out deprecatedReason);
            var documentation = method.GetDocumentation ();
            var handler = new ProcedureHandler (method, AttributeUtils.GetNullable (method), AttributeUtils.GetNullablePaths (method), isExtension: true);
            var availability = ExtensionAvailability (kind, method, Classes [cls]);
            var procedureName = ProcedureSignature.EncodeName (kind, cls, member);
            if (Procedures.ContainsKey (procedureName))
                throw Clash (procedureName, method);
            AddProcedure (new ProcedureSignature (
                Name, kind, cls, member, id, documentation, handler,
                availability.GameScene, deprecated, deprecatedReason,
                requiredMod: availability.RequiredMods));
            extensionMembers [procedureName] = method.DeclaringType;
            return procedureName;
        }

        // Sorted by name, as neither a Dictionary nor the reflection that fills it has a specified order
        static SortedDictionary<string, OrderedDictionary> SerializeSorted<T> (
            IDictionary<string, T> items, Func<T, OrderedDictionary> serialize)
        {
            var result = new SortedDictionary<string, OrderedDictionary> (StringComparer.Ordinal);
            foreach (var item in items)
                result [item.Key] = serialize (item.Value);
            return result;
        }

        // The deprecation of a member in a service definition, left out when it is not deprecated
        internal static void SerializeDeprecation (OrderedDictionary result, bool deprecated, string reason)
        {
            if (deprecated) {
                result ["deprecated"] = true;
                result ["deprecated_reason"] = reason;
            }
        }

        /// <summary>
        /// The values of the signature in a service definition.
        /// </summary>
        public OrderedDictionary Serialize ()
        {
            var result = new OrderedDictionary ();
            result ["id"] = Id;
            result ["documentation"] = Documentation;
            result ["procedures"] = SerializeSorted (Procedures, x => x.Serialize ());
            result ["classes"] = SerializeSorted (Classes, x => x.Serialize ());
            result ["enumerations"] = SerializeSorted (Enumerations, x => x.Serialize ());
            result ["structs"] = SerializeSorted (Structs, x => x.Serialize ());
            result ["exceptions"] = SerializeSorted (Exceptions, x => x.Serialize ());
            SerializeDeprecation (result, Deprecated, DeprecatedReason);
            return result;
        }
    }
}
