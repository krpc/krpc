using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Google.Protobuf;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;
using KRPC.Utils;
using KRPC.Service.Attributes;

namespace KRPC.Service
{
    sealed class Services
    {
        internal IDictionary<string, ServiceSignature> Signatures { get; private set; }

        /// <summary>
        /// The structures of every service, by their types.
        /// </summary>
        internal IDictionary<Type, StructSignature> StructsByType { get; private set; }
        readonly IDictionary<uint, ServiceSignature> servicesById;
        readonly IDictionary<string, IDictionary<uint, ProcedureSignature>> proceduresById;
        readonly IDictionary<Type, Type> mappedExceptionTypes;
        // The service of each exception type, for the exceptions the scan kept
        readonly IDictionary<Type, ServiceSignature> exceptionServices;
        internal IList<ScanError> Errors { get; private set; }
        internal IList<string> Warnings { get; private set; }

        // The class of each KRPCClass type, and the cache of the class of each type of object
        readonly IDictionary<Type, ClassSignature> classes;
        readonly IDictionary<Type, ClassSignature> objectClasses = new Dictionary<Type, ClassSignature> ();
        byte[] encodedDefinitions;

        static Services instance;

        public static void Init()
        {
            if (instance == null)
                instance = new Services ();
        }

        public static Services Instance {
            get {
                Init();
                return instance;
            }
        }

        /// <summary>
        /// The definitions of the services, as an encoded Services message. Built on first
        /// use, as the signatures do not change once scanned.
        /// </summary>
        internal byte[] EncodedDefinitions {
            get {
                if (encodedDefinitions == null)
                    encodedDefinitions = Server.ProtocolBuffers.MessageExtensions
                        .ServicesMessage (Signatures.Values).ToByteArray ();
                return encodedDefinitions;
            }
        }

        /// <summary>
        /// Create a Services instance. Scans the loaded assemblies for services, procedures etc.
        /// A member with an error is left out, and the problems are logged.
        /// </summary>
        internal Services ()
        {
            var errors = new List<ScanError> ();
            var warnings = new List<string> ();
            Signatures = Scanner.Scanner.GetServices (errors, warnings);
            Errors = errors.AsReadOnly ();
            Warnings = warnings.AsReadOnly ();
            foreach (var error in errors)
                Logger.WriteLine (error.ToString (), Logger.Severity.Error);
            foreach (var warning in warnings)
                Logger.WriteLine (warning, Logger.Severity.Warning);
            StructsByType = Signatures.Values.SelectMany (x => x.Structs.Values).ToDictionary (x => x.UnderlyingType);
            servicesById = new Dictionary<uint, ServiceSignature> ();
            proceduresById = new Dictionary<string, IDictionary<uint, ProcedureSignature>> ();
            exceptionServices = new Dictionary<Type, ServiceSignature> ();
            foreach (var service in Signatures.Values) {
                servicesById [service.Id] = service;
                foreach (var exception in service.Exceptions.Values)
                    exceptionServices [exception.UnderlyingType] = service;
                var procedures = new Dictionary<uint, ProcedureSignature> ();
                foreach (var procedure in service.Procedures.Values)
                    procedures [procedure.Id] = procedure;
                proceduresById [service.Name] = procedures;
            }
            mappedExceptionTypes = Scanner.Scanner.GetMappedExceptionTypes (Signatures.Values);
            classes = Scanner.Scanner.ClassesByType (Signatures);
        }

        /// <summary>
        /// The class of an object of the given type: the class of the type, or of its nearest
        /// base type that is a class of a service. Null if it has none.
        /// </summary>
        internal ClassSignature GetObjectClass (Type type)
        {
            lock (objectClasses) {
                ClassSignature result;
                if (objectClasses.TryGetValue (type, out result))
                    return result;
                for (var current = type; current != null && result == null; current = current.BaseType)
                    classes.TryGetValue (current, out result);
                objectClasses [type] = result;
                return result;
            }
        }

        public ServiceSignature GetServiceSignature (ProcedureCall call)
        {
            ServiceSignature signature;
            if (call.ServiceId > 0) {
                if (!servicesById.TryGetValue (call.ServiceId, out signature))
                    throw new RPCException ("Service with id " + call.ServiceId + " not found", ErrorCategory.NotFound);
            } else if (!Signatures.TryGetValue (call.Service, out signature)) {
                throw new RPCException ("Service \"" + call.Service + "\" not found", ErrorCategory.NotFound);
            }
            return signature;
        }

        public ProcedureSignature GetProcedureSignature (ProcedureCall call)
        {
            var service = GetServiceSignature (call);
            ProcedureSignature signature;
            if (call.ProcedureId > 0) {
                if (!proceduresById [service.Name].TryGetValue (call.ProcedureId, out signature))
                    throw new RPCException ("Procedure with id " + call.ProcedureId + " not found", ErrorCategory.NotFound);
            } else if (!service.Procedures.TryGetValue (call.Procedure, out signature)) {
                throw new RPCException (
                    "Procedure \"" + call.Procedure + "\" not found, in service \"" + service.Name + "\"",
                    ErrorCategory.NotFound);
            }
            return signature;
        }

        Type GetMappedExceptionType (Type exnType)
        {
            Type mappedType;
            return mappedExceptionTypes.TryGetValue (exnType, out mappedType) ? mappedType : exnType;
        }

        /// <summary>
        /// The CLR exception types a client sees as the named kRPC exception: its own type,
        /// and every type mapped onto it.
        /// </summary>
        public IList<Type> GetExceptionTypes (string service, string name)
        {
            return GetExceptionTypes (GetTypeSignature (service, name, "Exception", x => x.Exceptions));
        }

        /// <summary>
        /// The CLR exception types a client sees as the kRPC exception with the given ids.
        /// </summary>
        public IList<Type> GetExceptionTypes (uint serviceId, uint exceptionId)
        {
            return GetExceptionTypes (
                GetTypeSignature (serviceId, exceptionId, "Exception", x => x.Exceptions));
        }

        /// <summary>
        /// The named class, enumeration, structure or exception of a service, from the given
        /// dictionary of its types. Throws an exception if there is no such type.
        /// </summary>
        public T GetTypeSignature<T> (
            string service, string name, string kind,
            Func<ServiceSignature, Dictionary<string, T>> types) where T : TypeSignature
        {
            T signature;
            if (!types (GetServiceSignature (service)).TryGetValue (name, out signature))
                throw new KRPC.ArgumentException (
                    kind + " \"" + name + "\" not found in service \"" + service + "\"");
            return signature;
        }

        /// <summary>
        /// The class, enumeration, structure or exception of a service with the given ids,
        /// from the given dictionary of its types. Throws an exception if there is no such type.
        /// </summary>
        public T GetTypeSignature<T> (
            uint serviceId, uint id, string kind,
            Func<ServiceSignature, Dictionary<string, T>> types) where T : TypeSignature
        {
            var service = GetServiceSignature (serviceId);
            var signature = types (service).Values.FirstOrDefault (x => x.Id == id);
            if (signature == null)
                throw new KRPC.ArgumentException (
                    kind + " with id " + id + " not found in service \"" + service.Name + "\"");
            return signature;
        }

        /// <summary>
        /// The ids of the service of a class, enumeration or structure type, named by its
        /// service and name, and of the type in it. Both are 0 for any other type, and for a
        /// type of a service that did not load.
        /// </summary>
        internal void GetTypeIds (TypeKind kind, string serviceName, string name, out uint serviceId, out uint id)
        {
            serviceId = 0;
            id = 0;
            ServiceSignature service;
            if (!Signatures.TryGetValue (serviceName, out service))
                return;
            TypeSignature signature;
            switch (kind) {
            case TypeKind.Class:
                signature = DictionaryExtensions.GetValueOrDefault (service.Classes, name, null);
                break;
            case TypeKind.Enum:
                signature = DictionaryExtensions.GetValueOrDefault (service.Enumerations, name, null);
                break;
            case TypeKind.Struct:
                signature = DictionaryExtensions.GetValueOrDefault (service.Structs, name, null);
                break;
            default:
                return;
            }
            if (signature == null)
                return;
            serviceId = service.Id;
            id = signature.Id;
        }

        IList<Type> GetExceptionTypes (ExceptionSignature exception)
        {
            var type = exception.UnderlyingType;
            var types = new List<Type> { type };
            types.AddRange (mappedExceptionTypes
                .Where (x => x.Value == type && x.Key != type)
                .Select (x => x.Key));
            return types;
        }

        /// <summary>
        /// The service with the given name. Throws an exception if there is none.
        /// </summary>
        public ServiceSignature GetServiceSignature (string service)
        {
            ServiceSignature signature;
            if (!Signatures.TryGetValue (service, out signature))
                throw new KRPC.ArgumentException ("Service \"" + service + "\" not found");
            return signature;
        }

        /// <summary>
        /// The service with the given id. Throws an exception if there is none.
        /// </summary>
        public ServiceSignature GetServiceSignature (uint id)
        {
            ServiceSignature signature;
            if (!servicesById.TryGetValue (id, out signature))
                throw new KRPC.ArgumentException ("Service with id " + id + " not found");
            return signature;
        }

        // The decoded arguments of the call being run, with a buffer reused for each arity
        static object instanceBuffer;
        static object[] argumentBuffer;
        const int argumentBufferCacheSize = 16;
        readonly static object[][] argumentBuffers = Enumerable.Range(0, argumentBufferCacheSize).Select(i => new object[i]).ToArray();

        /// <summary>
        /// Executes a procedure call and returns the result, holding an error if the call fails.
        /// Throws an exception if the procedure is an operation, which spans several updates.
        /// </summary>
        public ProcedureResult ExecuteCall (ProcedureSignature procedure, ProcedureCall call)
        {
            if (procedure.IsOperation)
                throw new ArgumentException (
                    procedure.FullyQualifiedName + " is an operation, which spans several updates, " +
                    "so it cannot be executed in one call");
            var result = new ProcedureResult ();
            ExecuteCallInto (procedure, call, result);
            return result;
        }

        // The object a class member is called on. An extension member takes it as its first
        // argument
        static object ObjectOf (ProcedureSignature procedure, object instance, object[] arguments)
        {
            if (procedure.Handler.HasInstance)
                return instance;
            return procedure.Handler.IsExtension ? arguments [0] : null;
        }

        // Runs before the game scene check, as a missing mod is the more useful error
        static void CheckRequiredMod (Availability availability)
        {
            var mods = availability.RequiredMods;
            if (mods != null)
                mods.Check ();
        }

        /// <summary>
        /// Checks that a procedure is available: that its mod integration is available, and
        /// that it is available in the current game scene. Called from a compiled server side
        /// function before each call to the procedure's method.
        /// </summary>
        public static void CheckExpressionAvailable (ProcedureSignature procedure)
        {
            CheckExpressionAvailable (procedure.Availability);
        }

        static void CheckExpressionAvailable (Availability availability)
        {
            CheckRequiredMod (availability);
            if ((CallContext.GameScene & availability.GameScene) == 0)
                throw new RPCException (
                    "Procedure not available in game scene '" + GameSceneUtils.Name (CallContext.GameScene) + "'",
                    ErrorCategory.FailedPrecondition);
        }

        /// <summary>
        /// Checks that a procedure is available when called on the given instance, in the game
        /// scenes and with the required mods of the instance's own class. Called from a compiled
        /// server side function in place of CheckExpressionAvailable for a member of a base
        /// class whose derived classes differ in either.
        /// </summary>
        public static void CheckExpressionInstanceAvailable (ProcedureSignature procedure, object instance)
        {
            if (procedure == null)
                throw new ArgumentNullException (nameof (procedure));
            CheckExpressionAvailable (procedure.AvailabilityFor (instance));
        }

        /// <summary>
        /// Whether a client sees a caught exception as the given kRPC exception type.
        /// Called from the catch blocks of a compiled server side function.
        /// </summary>
        public static bool ExpressionExceptionIsNamed (System.Exception exn, Type name)
        {
            return Instance.GetMappedExceptionType (exn.GetType ()) == name;
        }

        /// <summary>
        /// Checks an argument computed by a compiled server side function, throwing a
        /// NullReferenceException if it is null. Only applied to a parameter that is not
        /// nullable.
        /// </summary>
        public static T CheckExpressionArgument<T> (ProcedureSignature procedure, int position, T value)
            where T : class
        {
            if (ReferenceEquals (value, null))
                throw NullArgumentException (procedure, position);
            return value;
        }

        /// <summary>
        /// Checks a nullable value computed by a compiled server side function for a
        /// parameter that is not nullable, throwing a NullReferenceException if it is null.
        /// </summary>
        public static T CheckExpressionValueArgument<T> (ProcedureSignature procedure, int position, T? value)
            where T : struct
        {
            if (!value.HasValue)
                throw NullArgumentException (procedure, position);
            return value.Value;
        }

        static System.Exception NullArgumentException (ProcedureSignature procedure, int position)
        {
            return new KRPC.NullReferenceException (
                IncorrectArgumentType (procedure, procedure.Parameters [position]) + "null");
        }

        /// <summary>
        /// Checks a return value produced by a procedure invoked from a compiled
        /// server side function, throwing RPCException if it is null and the
        /// procedure is not permitted to return null.
        /// </summary>
        public static void CheckExpressionReturnValue (ProcedureSignature procedure, object returnValue)
        {
            if (ReferenceEquals (returnValue, null))
                CheckReturnValue (procedure, null);
        }

        /// <summary>
        /// Executes a procedure call and writes its result, or the error if the call fails,
        /// into an existing ProcedureResult. Returns the operation of a procedure that is
        /// one, with the result unchanged, or null.
        /// </summary>
        internal Operation ExecuteCallInto (ProcedureSignature procedure, ProcedureCall call, ProcedureResult result)
        {
            object returnValue;
            try {
                SetArguments (procedure, call.Arguments);
                var available = procedure.AvailabilityFor (ObjectOf (procedure, instanceBuffer, argumentBuffer));
                CheckRequiredMod (available);
                if ((CallContext.GameScene & available.GameScene) == 0)
                    throw new KRPC.UnsupportedSceneException ("Procedure not available in game scene '" + GameSceneUtils.Name (CallContext.GameScene) + "'");
                returnValue = procedure.Handler.Invoke (instanceBuffer, argumentBuffer);
                if (procedure.IsOperation)
                    return Operation.CheckStarted ((Operation)returnValue, procedure.FullyQualifiedName);
            } catch (System.Exception e) {
                result.Reset ();
                result.Error = HandleException (e);
                return null;
            }
            SetReturnValue (procedure, returnValue, result);
            return null;
        }

        /// <summary>
        /// Runs the steps of an operation that are due, and writes its result, or the error if
        /// it fails, into an existing ProcedureResult. Returns whether it completed. A completed
        /// or failed operation is disposed. While it runs, the result is unchanged.
        /// </summary>
        internal bool RunOperationInto (ProcedureSignature procedure, Operation operation, ProcedureResult result)
        {
            try {
                if (!operation.Run ())
                    return false;
                operation.CheckReturned (procedure.FullyQualifiedName, procedure.HasReturnType);
            } catch (System.Exception e) {
                operation.Dispose ();
                result.Reset ();
                result.Error = HandleException (e);
                return true;
            }
            operation.Dispose ();
            SetReturnValue (procedure, operation.Value, result);
            return true;
        }

        void SetReturnValue (ProcedureSignature procedure, object returnValue, ProcedureResult result)
        {
            result.Reset ();
            if (procedure.HasReturnType) {
                try {
                    CheckReturnValue (procedure, returnValue);
                } catch (RPCException e) {
                    result.Error = HandleException (e);
                    return;
                }
                result.Spec = procedure.ReturnSpec;
                result.Value = returnValue;
            }
        }

        /// <summary>
        /// Set the arguments for a procedure handler from a list of argument messages.
        /// </summary>
        void SetArguments(ProcedureSignature procedure, IList<Argument> arguments)
        {
            instanceBuffer = null;
            argumentBuffer = null;

            var numParameters = procedure.Parameters.Count;
            if (numParameters == 0)
                return;

            var hasInstance = procedure.Handler.HasInstance;
            var numArguments = hasInstance ? numParameters - 1 : numParameters;

            if (numArguments > 0)
            {
                if (numArguments < argumentBufferCacheSize)
                    argumentBuffer = argumentBuffers[numArguments];
                else
                    argumentBuffer = new object[numArguments];
            }

            int filledMask = 0;
            foreach (var argument in arguments)
            {
                var position = argument.Position;
                var value = argument.Value;
                CheckArgument (procedure, procedure.Parameters[(int)position], value);
                if (hasInstance && position == 0)
                    instanceBuffer = value;
                else
                {
                    int bufferIndex = hasInstance ? (int)position - 1 : (int)position;
                    argumentBuffer[bufferIndex] = value;
                    filledMask |= (1 << bufferIndex);
                }
            }
            // Fill unset slots with default values. Type.Missing does not work on Mono.
            for (int i = 0; i < numArguments; i++)
            {
                if ((filledMask & (1 << i)) == 0)
                {
                    var parameter = procedure.Parameters[hasInstance ? i + 1 : i];
                    if (!parameter.HasDefaultValue)
                        throw MissingArgument (procedure, parameter);
                    argumentBuffer[i] = parameter.DefaultValue;
                }
            }
        }

        /// <summary>
        /// Check the arguments for a procedure from a list of argument messages, in the order
        /// of its parameters.
        /// </summary>
        internal void CheckArguments(ProcedureSignature procedure, IList<Argument> arguments)
        {
            var numParameters = procedure.Parameters.Count;
            var argumentValues = new object [numParameters];
            int setMask = 0;
            foreach (var argument in arguments) {
                argumentValues [argument.Position] = argument.Value;
                setMask |= 1 << (int)argument.Position;
            }
            for (int i = 0; i < numParameters; i++) {
                var parameter = procedure.Parameters [i];
                if ((setMask & (1 << i)) == 0) {
                    if (!parameter.HasDefaultValue)
                        throw MissingArgument (procedure, parameter);
                } else {
                    CheckArgument (procedure, parameter, argumentValues [i]);
                }
            }
        }

        // Throws an exception if the value is not of the parameter's type, or is a null the
        // parameter does not allow
        static void CheckArgument (ProcedureSignature procedure, ParameterSignature parameter, object value)
        {
            var error = ArgumentTypeMessage (procedure, parameter, value);
            if (error != null)
                throw ArgumentError (error);
        }

        /// <summary>
        /// The message for a value that is not of the parameter's type, or is a null the
        /// parameter does not allow. Null for a value the parameter takes.
        /// </summary>
        internal static string ArgumentTypeMessage (ProcedureSignature procedure, ParameterSignature parameter, object value)
        {
            if (value != null && !parameter.Spec.Type.IsInstanceOfType (value))
                return IncorrectArgumentType (procedure, parameter) + value.GetType ();
            if (value == null && !parameter.Spec.Nullable)
                return IncorrectArgumentType (procedure, parameter) + "null";
            return null;
        }

        // The start of the message for an argument of the wrong type, to which the caller
        // appends the type it got
        static string IncorrectArgumentType (ProcedureSignature procedure, ParameterSignature parameter)
        {
            return "Incorrect argument type for parameter " + parameter.Name + " in " + procedure.FullyQualifiedName + ". " +
                "Expected an argument of type " + parameter.Spec.Type + ", got ";
        }

        static RPCException MissingArgument (ProcedureSignature procedure, ParameterSignature parameter)
        {
            return ArgumentError (MissingArgumentMessage (procedure, parameter));
        }

        internal static string MissingArgumentMessage (ProcedureSignature procedure, ParameterSignature parameter)
        {
            return "Argument not specified for parameter " + parameter.Name + " in " + procedure.FullyQualifiedName;
        }

        static RPCException ArgumentError (string message)
        {
            return new RPCException (message, ErrorCategory.InvalidArgument);
        }

        /// <summary>
        /// Check the value returned by a procedure handler.
        /// </summary>
        static void CheckReturnValue (ProcedureSignature procedure, object returnValue)
        {
            // Check if the type of the return value is valid
            if (returnValue != null && !procedure.ReturnSpec.Type.IsInstanceOfType (returnValue)) {
                throw new RPCException (
                    "Incorrect value returned by " + procedure.FullyQualifiedName + ". " +
                    "Expected a value of type " + procedure.ReturnSpec.Type + ", got " + returnValue.GetType ());
            }
            // Check if the return value is null, but the procedure is not marked as nullable
            if (returnValue == null && !procedure.ReturnSpec.Nullable)
                throw new RPCException (
                    "Incorrect value returned by " + procedure.FullyQualifiedName + ". " +
                    "Expected a non-null value of type " + procedure.ReturnSpec.Type + ", got null, " +
                    "but the procedure is not marked as nullable.");
        }

        /// <summary>
        /// Whether an exception puts a stream on hold: an object is not loaded, or the procedure
        /// is not available in the current game scene.
        /// </summary>
        internal static bool IsHeld (System.Exception exn)
        {
            return exn is KRPC.ObjectNotLoadedException || exn is KRPC.UnsupportedSceneException;
        }

        /// <summary>
        /// Whether an error holds a stream, as for <see cref="IsHeld(System.Exception)" />.
        /// </summary>
        internal static bool IsHeld (Error error)
        {
            return error.Service == "KRPC" &&
                (error.Exception == "ObjectNotLoadedException" || error.Exception == "UnsupportedSceneException");
        }

        /// <summary>
        /// Convert an exception thrown by an RPC into an error message.
        /// </summary>
        internal Error HandleException(System.Exception exn)
        {
            var message = exn.Message;
            // An exception that was never thrown has no stack trace
            var stackTrace = CallContext.VerboseErrors ? exn.StackTrace ?? string.Empty : string.Empty;
            var type = GetMappedExceptionType(exn.GetType());
            Error error;
            ServiceSignature service;
            // An exception type the scan left out is reported as an unmapped exception
            if (exceptionServices.TryGetValue(type, out service)) {
                var category = Reflection.GetAttribute<KRPCExceptionAttribute>(type).Category;
                var exception = service.Exceptions[type.Name];
                error = new Error(service.Name, type.Name, service.Id, exception.Id, message, stackTrace, category);
            } else {
                var rpcException = exn as RPCException;
                var category = rpcException != null ? rpcException.Category : ErrorCategory.Internal;
                error = new Error(message, stackTrace, category);
            }
            return error;
        }
    }
}
