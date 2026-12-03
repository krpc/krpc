using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Scanner that finds service signatures from all loaded assemblies.
    /// </summary>
    public static class Scanner
    {
        /// <summary>
        /// Find all service signatures from all loaded assemblies.
        /// </summary>
        /// <remarks>
        /// Throws an exception for the first problem the scan finds, or if the KRPC service is not
        /// available.
        /// </remarks>
        public static IDictionary<string, ServiceSignature> GetServices ()
        {
            var errors = new List<ScanError> ();
            var services = GetServices (errors);
            if (errors.Count > 0)
                throw new ServiceException (errors [0].ToString ());
            return services;
        }

        /// <summary>
        /// Find all service signatures from all loaded assemblies.
        /// </summary>
        /// <remarks>
        /// Each error is added to the error list, and the member with the error is left out,
        /// along with every member that uses it. Without a warning list, warnings are errors.
        /// Throws an exception if the KRPC service is not available.
        /// </remarks>
        internal static IDictionary<string, ServiceSignature> GetServices (IList<ScanError> errors, IList<string> warnings = null)
        {
            IDictionary<string, ServiceSignature> signatures = new Dictionary<string, ServiceSignature> ();

            // An assembly whose types fail to load is left out, as its services would be partial
            foreach (var failure in Reflection.GetUnloadableAssemblies (typeof(KRPCServiceAttribute).Assembly))
                HandleError (errors, null, "Assembly " + failure.Key.GetName ().Name + " could not be loaded, so its services are unavailable: " + failure.Value);

            // Scan for static classes annotated with KRPCService
            var declaredTwice = AddServices (signatures, errors);

            // Scan for classes, enumerations, structures and exceptions. Every structure found is
            // validated, including its fields, whether or not any procedure refers to it
            AddTypes<KRPCClassAttribute> (signatures, errors, "Class", ValidationUtils.ValidateKRPCClass,
                                          (service, classType) => AddClass (service, classType, errors));
            AddTypes<KRPCEnumAttribute> (signatures, errors, "Enumeration", ValidationUtils.ValidateKRPCEnum,
                                         (service, enumType) => service.AddEnum (enumType));
            AddTypes<KRPCStructAttribute> (signatures, errors, "Struct", ValidationUtils.ValidateKRPCStruct,
                                           (service, structType) => service.AddStruct (structType));
            AddTypes<KRPCExceptionAttribute> (signatures, errors, "Exception", ValidationUtils.ValidateKRPCException,
                                              (service, exnType) => service.AddException (exnType));

            // Extension members are methods in public static classes that add a member to
            // another service's class. They are scanned last, once every class is registered
            var unreachable = new HashSet<Type> ();
            foreach (var method in Reflection.GetStaticClassMethodsWith<KRPCMethodAttribute> ())
                AddExtensionMember (signatures, errors, warnings, unreachable, method, false);
            foreach (var method in Reflection.GetStaticClassMethodsWith<KRPCPropertyAttribute> ())
                AddExtensionMember (signatures, errors, warnings, unreachable, method, true);

            // Each check leaves out the members it reports. It runs over the members that the
            // checks before it kept, in a fixed order
            foreach (var name in declaredTwice)
                signatures.Remove (name);
            CheckServiceNames (signatures, errors);
            CheckServiceIds (signatures, errors);
            foreach (var service in signatures.Values) {
                service.RemoveDuplicates ();
                CheckTypes (service, errors);
                RemoveMembersOfMissingClasses (service);
                CheckProcedureIds (service, errors);
                CheckMemberNames (service, errors);
            }
            RemoveUnavailableMembers (signatures, errors);

            if (!signatures.ContainsKey ("KRPC"))
                throw new ServiceException ("KRPC service could not be found");
            return signatures;
        }

        /// <summary>
        /// Add each static class annotated with KRPCService, and its procedures and properties.
        /// Returns the names of the services that more than one class declares.
        /// </summary>
        static ICollection<string> AddServices (IDictionary<string, ServiceSignature> signatures, IList<ScanError> errors)
        {
            var declaredTwice = new HashSet<string> ();
            var serviceTypes = Reflection.GetTypesWith<KRPCServiceAttribute> ().ToList ();
            foreach (var serviceType in serviceTypes) {
                ServiceSignature service = null;
                try {
                    ValidationUtils.ValidateKRPCService (serviceType);
                    if (!CheckServiceNotDeclared (signatures, serviceType, errors)) {
                        declaredTwice.Add (AttributeUtils.GetServiceName (serviceType));
                        continue;
                    }
                    service = new ServiceSignature (serviceType, AttributeUtils.GetServiceId (serviceType));
                    signatures [service.Name] = service;
                    // Add procedures
                    foreach (var method in Reflection.GetMethodsWith<KRPCProcedureAttribute> (serviceType)) {
                        try {
                            service.AddProcedure (method);
                        } catch (Exception exn) {
                            HandleError (errors, service.Name, exn);
                        }
                    }
                    // Add properties
                    foreach (var property in Reflection.GetPropertiesWith<KRPCPropertyAttribute> (serviceType)) {
                        try {
                            service.AddProperty (property);
                        } catch (Exception exn) {
                            HandleError (errors, service.Name, exn);
                        }
                    }
                    // Check for class members declared in the service
                    var invalidMethod = Reflection.GetMethodsWith<KRPCMethodAttribute> (serviceType).FirstOrDefault ();
                    if (invalidMethod != null)
                        HandleError (errors, service.Name, "Service contains a class method " + invalidMethod.Name);
                    CheckForPropertyMethod (errors, service.Name, null, serviceType);
                } catch (Exception exn) {
                    // After an unexpected exception, the members scanned before it go with the
                    // service
                    if (service != null && !IsScanError (exn))
                        signatures.Remove (service.Name);
                    HandleError (errors, AttributeUtils.GetServiceName (serviceType), exn);
                }
            }
            return declaredTwice;
        }

        /// <summary>
        /// Add each class, enumeration, structure or exception type with the given attribute to
        /// its service. The kind names the type in an error.
        /// </summary>
        static void AddTypes<T> (IDictionary<string, ServiceSignature> signatures, IList<ScanError> errors, string kind,
                                 Action<Type> validate, Action<ServiceSignature, Type> add)
            where T : Attribute, ITypeAttribute
        {
            foreach (var type in Reflection.GetTypesWith<T> ()) {
                try {
                    validate (type);
                    var serviceName = AttributeUtils.GetTypeServiceName (type, Reflection.GetAttribute<T> (type));
                    ServiceSignature service;
                    if (!signatures.TryGetValue (serviceName, out service)) {
                        HandleError (errors, serviceName, kind + " " + serviceName + "." + type.Name + " is unavailable, as its service does not exist");
                        continue;
                    }
                    add (service, type);
                } catch (Exception exn) {
                    HandleError (errors, ErrorService (type, Reflection.GetAttribute<T> (type).Service), exn);
                }
            }
        }

        // Add a class and its members to the service
        static void AddClass (ServiceSignature service, Type classType, IList<ScanError> errors)
        {
            var className = service.AddClass (classType);
            foreach (var method in Reflection.GetMethodsWith<KRPCMethodAttribute> (classType)) {
                try {
                    service.AddClassMethod (classType, method);
                } catch (Exception exn) {
                    HandleError (errors, service.Name, className, exn);
                }
            }
            foreach (var property in Reflection.GetPropertiesWith<KRPCPropertyAttribute> (classType)) {
                try {
                    service.AddClassProperty (classType, property);
                } catch (Exception exn) {
                    HandleError (errors, service.Name, className, exn);
                }
            }
            CheckForPropertyMethod (errors, service.Name, className, classType);
        }

        /// <summary>
        /// Check that no two services share an id, and that none has an id of 0. Leaves out
        /// each service that breaks the rule.
        /// </summary>
        internal static void CheckServiceIds (IDictionary<string, ServiceSignature> services, IList<ScanError> errors)
        {
            var removed = new List<string> ();
            foreach (var group in services.Values.GroupBy (x => x.Id).OrderBy (x => x.Key)) {
                var names = group.Select (x => x.Name).OrderBy (x => x, StringComparer.Ordinal).ToList ();
                if (group.Key == 0) {
                    foreach (var name in names)
                        HandleError (errors, name, "Service has id 0");
                } else if (names.Count > 1) {
                    HandleError (errors, null,
                        "Services " + string.Join (", ", names.ToArray ()) + " share the id " + group.Key);
                } else {
                    continue;
                }
                removed.AddRange (names);
            }
            foreach (var name in removed)
                services.Remove (name);
        }

        /// <summary>
        /// Check that no two procedures in the service share an id, and that none has an id of 0.
        /// Leaves out each procedure that breaks the rule.
        /// </summary>
        internal static void CheckProcedureIds (ServiceSignature service, IList<ScanError> errors)
        {
            var removed = new List<string> ();
            foreach (var group in service.Procedures.Values.GroupBy (x => x.Id).OrderBy (x => x.Key)) {
                var names = group.Select (x => x.FullyQualifiedName).OrderBy (x => x, StringComparer.Ordinal).ToList ();
                if (group.Key == 0) {
                    foreach (var name in names)
                        HandleError (errors, service.Name, "Procedure " + name + " has id 0");
                } else if (names.Count > 1) {
                    HandleError (errors, service.Name,
                        "Procedures " + string.Join (", ", names.ToArray ()) + " share the id " + group.Key);
                } else {
                    continue;
                }
                removed.AddRange (group.Select (x => x.Name));
            }
            foreach (var name in removed)
                service.Procedures.Remove (name);
        }

        /// <summary>
        /// Check that no other class declares the service the given class declares.
        /// </summary>
        internal static bool CheckServiceNotDeclared (IDictionary<string, ServiceSignature> signatures, Type serviceType, IList<ScanError> errors)
        {
            var name = AttributeUtils.GetServiceName (serviceType);
            ServiceSignature existing;
            if (!signatures.TryGetValue (name, out existing))
                return true;
            HandleError (errors, name,
                "Service is declared by both " + existing.UnderlyingType + " and " + serviceType);
            return false;
        }

        /// <summary>
        /// Check that the services have unique names, compared case-insensitively. Leaves out
        /// each service that shares a name.
        /// </summary>
        internal static void CheckServiceNames (IDictionary<string, ServiceSignature> services, IList<ScanError> errors)
        {
            var removed = new List<string> ();
            foreach (var group in services.Values.GroupBy (x => x.Name.ToUpperInvariant ()).OrderBy (x => x.Key, StringComparer.Ordinal)) {
                var names = group.Select (x => x.Name).OrderBy (x => x, StringComparer.Ordinal).ToList ();
                if (names.Count > 1) {
                    HandleError (errors, null, "Services " + string.Join (", ", names.ToArray ()) + " share a name, compared case-insensitively");
                    removed.AddRange (names);
                }
            }
            foreach (var name in removed)
                services.Remove (name);
        }

        /// <summary>
        /// Check that no two members of a scope share a name, compared case-insensitively. The
        /// scopes are the service, each class, enumeration and structure, and the parameters of
        /// each procedure. A property also takes the names of its accessors, so a property Foo
        /// shares a name with a method GetFoo. Leaves out each member that shares a name, apart
        /// from a class's own member that shares one with an extension member. An enumeration
        /// or structure with a shared name is left out, and so is a procedure with one among
        /// its parameters.
        /// </summary>
        internal static void CheckMemberNames (ServiceSignature service, IList<ScanError> errors)
        {
            // The names each member takes and its procedures, by scope and then by member
            var scopes = new Dictionary<string, Dictionary<string, KeyValuePair<string[], List<string>>>> ();
            foreach (var procedure in service.Procedures.Values.OrderBy (x => x.Name, StringComparer.Ordinal)) {
                var scope = procedure.ClassName == null ? service.Name : service.Name + "." + procedure.ClassName;
                var member = procedure.MemberName;
                var property = procedure.IsProperty;
                var names = property ? new [] { member, "Get" + member, "Set" + member } : new [] { member };
                Dictionary<string, KeyValuePair<string[], List<string>>> members;
                if (!scopes.TryGetValue (scope, out members))
                    scopes [scope] = members = new Dictionary<string, KeyValuePair<string[], List<string>>> ();
                // The getter and setter of a property are one member
                var kind = property ? " (property)" : procedure.Kind == ProcedureKind.StaticMethod ? " (static)" : string.Empty;
                var key = scope + "." + member + kind;
                if (!members.ContainsKey (key))
                    members [key] = new KeyValuePair<string[], List<string>> (names, new List<string> ());
                members [key].Value.Add (procedure.Name);
            }
            var removed = new HashSet<string> ();
            foreach (var members in scopes.OrderBy (x => x.Key, StringComparer.Ordinal).Select (x => x.Value)) {
                var clashes = CheckNames (members.SelectMany (x => x.Value.Key.Select (name => new KeyValuePair<string, string> (name, x.Key))), "Members", service.Name, errors);
                foreach (var clash in clashes) {
                    var procedures = clash.Select (x => members [x].Value).ToList ();
                    // A class keeps its own member, and loses an extension member that clashes with
                    // it. Two of its own members that clash both go
                    var extensions = procedures.Where (x => x.Any (service.IsExtensionMember)).ToList ();
                    if (extensions.Count > 0 && procedures.Count - extensions.Count == 1)
                        procedures = extensions;
                    removed.UnionWith (procedures.SelectMany (x => x));
                }
            }
            var enumerations = new List<string> ();
            foreach (var enumeration in service.Enumerations.Values.OrderBy (x => x.Name, StringComparer.Ordinal)) {
                if (CheckNames (enumeration.Values.Select (x => new KeyValuePair<string, string> (x.Name, x.FullyQualifiedName)), "Values", service.Name, errors).Any ())
                    enumerations.Add (enumeration.Name);
            }
            var structs = new List<string> ();
            foreach (var structure in service.Structs.Values.OrderBy (x => x.Name, StringComparer.Ordinal)) {
                if (CheckNames (structure.Fields.Select (x => new KeyValuePair<string, string> (x.Name, x.FullyQualifiedName)), "Fields", service.Name, errors).Any ())
                    structs.Add (structure.Name);
            }
            foreach (var procedure in service.Procedures.Values.OrderBy (x => x.Name, StringComparer.Ordinal)) {
                if (CheckNames (procedure.Parameters.Select (x => new KeyValuePair<string, string> (x.Name, procedure.FullyQualifiedName + "(" + x.Name + ")")), "Parameters", service.Name, errors).Any ())
                    removed.Add (procedure.Name);
            }
            foreach (var name in removed)
                service.Procedures.Remove (name);
            foreach (var name in enumerations)
                service.Enumerations.Remove (name);
            foreach (var name in structs)
                service.Structs.Remove (name);
        }

        /// <summary>
        /// Report each set of definitions that share a name, compared case-insensitively, given
        /// as pairs of a name and the definition that takes it. A set is reported once. Returns
        /// the sets.
        /// </summary>
        static IList<string[]> CheckNames (IEnumerable<KeyValuePair<string, string>> names, string kind, string service, IList<ScanError> errors)
        {
            var reported = new HashSet<string> ();
            var clashes = new List<string[]> ();
            foreach (var group in names.GroupBy (x => x.Key.ToUpperInvariant ()).OrderBy (x => x.Key, StringComparer.Ordinal)) {
                var definitions = group.Select (x => x.Value).Distinct ().OrderBy (x => x, StringComparer.Ordinal).ToArray ();
                var list = string.Join (", ", definitions);
                if (definitions.Length > 1 && reported.Add (list)) {
                    HandleError (errors, service, kind + " " + list + " share the name " + group.Select (x => x.Key).OrderBy (x => x, StringComparer.Ordinal).First () + ", compared case-insensitively");
                    clashes.Add (definitions);
                }
            }
            return clashes;
        }

        /// <summary>
        /// Check that the classes, enumerations, structures and exceptions of the service have
        /// unique names, compared case-insensitively, none of them the name of the service, and
        /// unique ids, none of them 0. Leaves out each type that breaks a rule.
        /// </summary>
        internal static void CheckTypes (ServiceSignature service, IList<ScanError> errors)
        {
            var types = service.Types.ToList ();
            var removed = new HashSet<string> ();
            foreach (var type in types.Where (x => string.Equals (x.Name, service.Name, StringComparison.OrdinalIgnoreCase)).OrderBy (x => x.Name, StringComparer.Ordinal)) {
                HandleError (errors, service.Name, "Type " + type.FullyQualifiedName + " has the name of its service, compared case-insensitively");
                removed.Add (type.FullyQualifiedName);
            }
            foreach (var group in types.GroupBy (x => x.Name.ToUpperInvariant ()).OrderBy (x => x.Key, StringComparer.Ordinal)) {
                var names = group.Select (x => x.FullyQualifiedName).OrderBy (x => x, StringComparer.Ordinal).ToList ();
                if (names.Count > 1) {
                    HandleError (errors, service.Name, "Types " + string.Join (", ", names.ToArray ()) + " share a name, compared case-insensitively");
                    removed.UnionWith (names);
                }
            }
            foreach (var group in types.GroupBy (x => x.Id).OrderBy (x => x.Key)) {
                var names = group.Select (x => x.FullyQualifiedName).OrderBy (x => x, StringComparer.Ordinal).ToList ();
                if (group.Key == 0) {
                    foreach (var name in names)
                        HandleError (errors, service.Name, "Type " + name + " has id 0");
                    removed.UnionWith (names);
                } else if (names.Count > 1 && group.Select (x => x.Name).Distinct ().Count () > 1) {
                    // Types of one name share a hashed id, and are reported as sharing the name
                    HandleError (errors, service.Name, "Types " + string.Join (", ", names.ToArray ()) + " share the id " + group.Key);
                    removed.UnionWith (names);
                }
            }
            RemoveTypes (service.Classes, removed);
            RemoveTypes (service.Enumerations, removed);
            RemoveTypes (service.Structs, removed);
            RemoveTypes (service.Exceptions, removed);
        }

        // Leave out the types with the given fully qualified names
        static void RemoveTypes<T> (IDictionary<string, T> types, ICollection<string> removed) where T : TypeSignature
        {
            foreach (var type in types.Values.Where (x => removed.Contains (x.FullyQualifiedName)).ToList ())
                types.Remove (type.Name);
        }

        /// <summary>
        /// Leave out each member that uses a class, enumeration or structure that is not in a
        /// service, as its scan failed or a check left it out, and each member of a class that
        /// was left out. Leaving out a structure can leave out more members, so we repeat until
        /// nothing is left out.
        /// </summary>
        internal static void RemoveUnavailableMembers (IDictionary<string, ServiceSignature> services, IList<ScanError> errors)
        {
            bool removed;
            do {
                var available = new HashSet<Type> ();
                foreach (var service in services.Values) {
                    var types = service.Classes.Values.Concat<TypeSignature> (service.Enumerations.Values)
                        .Concat (service.Structs.Values);
                    available.UnionWith (types.Select (x => x.UnderlyingType));
                }
                removed = false;
                foreach (var service in services.Values.OrderBy (x => x.Name, StringComparer.Ordinal)) {
                    foreach (var structure in service.Structs.Values.OrderBy (x => x.Name, StringComparer.Ordinal).ToList ()) {
                        var field = structure.Fields.FirstOrDefault (x => FindUnavailable (x.Spec, available) != null);
                        if (field == null)
                            continue;
                        service.Structs.Remove (structure.Name);
                        HandleError (errors, service.Name,
                            "Struct " + structure.FullyQualifiedName + " is unavailable, as its field " + field.Name +
                            " uses " + FindUnavailable (field.Spec, available) + ", which is unavailable");
                        removed = true;
                    }
                    RemoveMembersOfMissingClasses (service);
                    foreach (var procedure in service.Procedures.Values.OrderBy (x => x.Name, StringComparer.Ordinal).ToList ()) {
                        var specs = procedure.Parameters.Select (x => x.Spec);
                        if (procedure.HasReturnType)
                            specs = specs.Concat (new [] { procedure.ReturnSpec });
                        var type = specs.Select (x => FindUnavailable (x, available)).FirstOrDefault (x => x != null);
                        if (type == null)
                            continue;
                        service.Procedures.Remove (procedure.Name);
                        HandleError (errors, service.Name,
                            "Procedure " + procedure.FullyQualifiedName + " is unavailable, as it uses " + type + ", which is unavailable");
                    }
                }
            } while (removed);
        }

        /// <summary>
        /// Leave out the members of each class that is not in the service. The error that left
        /// out the class names it, so they add none.
        /// </summary>
        internal static void RemoveMembersOfMissingClasses (ServiceSignature service)
        {
            foreach (var procedure in service.Procedures.Values.ToList ()) {
                if (procedure.ClassName != null && !service.Classes.ContainsKey (procedure.ClassName))
                    service.Procedures.Remove (procedure.Name);
            }
        }

        // The first class, enumeration or structure in the spec that is not available, or null for none
        static Type FindUnavailable (TypeSpec spec, ICollection<Type> available)
        {
            switch (spec.Kind) {
            case TypeKind.Class:
            case TypeKind.Enum:
            case TypeKind.Struct:
                return available.Contains (spec.Type) ? null : spec.Type;
            default:
                return spec.Types.Select (x => FindUnavailable (x, available)).FirstOrDefault (x => x != null);
            }
        }

        /// <summary>
        /// Report a KRPCProperty applied to a method of the given type. Only an extension method
        /// declares a property that way, and the extension pass skips services and classes.
        /// </summary>
        static void CheckForPropertyMethod (IList<ScanError> errors, string service, string className, Type type)
        {
            var method = Reflection.GetMethodsWith<KRPCPropertyAttribute> (type).FirstOrDefault ();
            if (method != null)
                HandleError (errors, service, className, "KRPCProperty is applied to the method " + method.Name +
                             "; a method declares a property only as an extension member, in a public static class outside a service");
        }

        static void AddExtensionMember (IDictionary<string, ServiceSignature> signatures, IList<ScanError> errors,
                                        IList<string> warnings, ISet<Type> unreachable, MethodInfo method, bool isProperty)
        {
            var declaringType = method.DeclaringType;
            // Members declared in a service are handled when scanning the service itself
            if (Reflection.HasAttribute<KRPCServiceAttribute> (declaringType))
                return;
            // A class that is not public is out of reach of the assembly the server runs from,
            // so its members are named in a warning
            if (!(declaringType.IsPublic || declaringType.IsNestedPublic)) {
                if (unreachable.Add (declaringType))
                    HandleWarning (errors, warnings, "Ignoring the extension members of " + declaringType + ", as the class is not public");
                return;
            }
            try {
                var classType = TypeUtils.GetExtensionTargetClass (method);
                var serviceName = AttributeUtils.GetClassServiceName (classType);
                ServiceSignature service;
                if (!signatures.TryGetValue (serviceName, out service)) {
                    HandleError (errors, serviceName,
                        "Extension member " + declaringType + "." + method.Name + " is unavailable, as its service does not exist");
                    return;
                }
                var cls = classType.Name;
                try {
                    if (isProperty)
                        service.AddClassExtensionProperty (classType, method);
                    else
                        service.AddClassExtensionMethod (classType, method);
                } catch (Exception exn) {
                    HandleError (errors, serviceName, cls, exn);
                }
            } catch (Exception exn) {
                HandleError (errors, null, exn);
            }
        }

        // An expected error in one member: a broken rule, or a type or assembly its signature
        // or attributes name that fails to load. Its message describes it
        static bool IsScanError (Exception exn)
        {
            return exn is ServiceException || exn is TypeLoadException || exn is FileNotFoundException ||
                exn is FileLoadException || exn is BadImageFormatException || exn is MissingMemberException ||
                exn is TypeInitializationException;
        }

        // The service a type names, for its error: the one in its attribute, or the service it
        // is nested in
        static string ErrorService (Type type, string service)
        {
            var parent = type.DeclaringType;
            if (service == null && parent != null && Reflection.HasAttribute<KRPCServiceAttribute> (parent))
                service = AttributeUtils.GetServiceName (parent);
            return service;
        }

        static void HandleWarning (IList<ScanError> errors, IList<string> warnings, string msg)
        {
            if (warnings != null)
                warnings.Add (msg);
            else
                HandleError (errors, null, msg);
        }

        static void HandleError (IList<ScanError> errors, string service, string msg)
        {
            HandleError (errors, service, null, msg);
        }

        static void HandleError (IList<ScanError> errors, string service, string className, string msg)
        {
            var error = new ScanError (service, className, msg);
            if (errors == null)
                throw new ServiceException (error.ToString ());
            errors.Add (error);
        }

        static void HandleError (IList<ScanError> errors, string service, Exception exn)
        {
            HandleError (errors, service, null, exn);
        }

        // Any other exception, such as a bug in a service's code, disables only the member or
        // service it came from. Its stack goes to the log, or escapes a strict scan
        static void HandleError (IList<ScanError> errors, string service, string className, Exception exn)
        {
            if (IsScanError (exn)) {
                HandleError (errors, service, className, exn.Message);
                return;
            }
            if (errors == null)
                ExceptionDispatchInfo.Capture (exn).Throw ();
            Logger.WriteLine ("Unexpected exception in the scan of " + (service ?? "the services") + ": " + exn, Logger.Severity.Error);
            HandleError (errors, service, className, exn.GetType () + ": " + exn.Message);
        }

        /// <summary>
        /// Get mapping from exception types to kRPC exception types, from every valid kRPC
        /// exception. The scan reports the ones that are not valid.
        /// </summary>
        internal static IDictionary<Type, Type> GetMappedExceptionTypes()
        {
            var exceptions = new List<Type> ();
            foreach (var exnType in Reflection.GetTypesWith<KRPCExceptionAttribute> ()) {
                try {
                    ValidationUtils.ValidateKRPCException (exnType);
                    exceptions.Add (exnType);
                } catch (ServiceException) {
                }
            }
            return GetMappedExceptionTypes (exceptions);
        }

        /// <summary>
        /// Get mapping from exception types to the kRPC exception types of the given services.
        /// </summary>
        internal static IDictionary<Type, Type> GetMappedExceptionTypes (IEnumerable<ServiceSignature> services)
        {
            return GetMappedExceptionTypes (services.SelectMany (x => x.Exceptions.Values).Select (x => x.UnderlyingType));
        }

        // The first kRPC exception by full name takes a mapped type that several map
        static IDictionary<Type, Type> GetMappedExceptionTypes (IEnumerable<Type> exceptions)
        {
            IDictionary<Type, Type> mappedExceptionTypes = new Dictionary<Type, Type> ();
            foreach (var exnType in exceptions.OrderBy (x => x.FullName, StringComparer.Ordinal)) {
                var mappedExnType = Reflection.GetAttribute<KRPCExceptionAttribute> (exnType).MappedException;
                if (mappedExnType != null && !mappedExceptionTypes.ContainsKey (mappedExnType))
                    mappedExceptionTypes [mappedExnType] = exnType;
            }
            return mappedExceptionTypes;
        }
    }
}
