using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using KRPC.Mods;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature information for a procedure, including procedure name,
    /// parameter types and return types.
    /// </summary>
    public sealed class ProcedureSignature
    {
        /// <summary>
        /// Name of the procedure, not including the service it is in.
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// The kind of member the procedure implements.
        /// </summary>
        public ProcedureKind Kind { get; private set; }

        /// <summary>
        /// The class the procedure is a member of, or null for a member of the service.
        /// </summary>
        public string ClassName { get; private set; }

        /// <summary>
        /// The name of the method or property, e.g. <c>Foo</c> for <c>Class_get_Foo</c>.
        /// </summary>
        public string MemberName { get; private set; }

        /// <summary>
        /// The name of the service the procedure is in.
        /// </summary>
        public string Service { get; private set; }

        /// <summary>
        /// Name of the procedure including the service it is in.
        /// I.e. ServiceName.ProcedureName
        /// </summary>
        public string FullyQualifiedName { get; private set; }

        /// <summary>
        /// Id of the procedure. Uniquely identifies the procedure within the service.
        /// </summary>
        public uint Id { get; private set; }

        /// <summary>
        /// Documentation for the procedure
        /// </summary>
        public string Documentation { get; private set; }

        /// <summary>
        /// The method that implements the procedure.
        /// </summary>
        internal ProcedureHandler Handler { get; private set; }

        /// <summary>
        /// The game scenes in which the procedure is available.
        /// </summary>
        public GameScene GameScene {
            get { return Availability.GameScene; }
        }

        /// <summary>
        /// The mod integrations the procedure requires, or null.
        /// </summary>
        public ModRequirement RequiredMods {
            get { return Availability.RequiredMods; }
        }

        /// <summary>
        /// Whether the procedure is deprecated.
        /// </summary>
        public bool Deprecated { get; private set; }

        /// <summary>
        /// If the procedure is deprecated, the reason for its deprecation (may be empty).
        /// </summary>
        public string DeprecatedReason { get; private set; }

        /// <summary>
        /// Whether the procedure is for client libraries only.
        /// </summary>
        public bool Internal { get; private set; }

        /// <summary>
        /// Whether a stream can call the procedure.
        /// </summary>
        internal bool Streamable { get; private set; }

        /// <summary>
        /// Whether the procedure is an operation, which spans several ticks. Its method returns
        /// an <see cref="Operation" />.
        /// </summary>
        internal bool IsOperation { get; private set; }

        /// <summary>
        /// The procedure's parameters.
        /// </summary>
        public IList<ParameterSignature> Parameters { get; private set; }

        /// <summary>
        /// Whether the procedure returns a value.
        /// </summary>
        public bool HasReturnType { get; private set; }

        /// <summary>
        /// The return type of the procedure, with the nullability of every position inside it.
        /// </summary>
        public TypeSpec ReturnSpec { get; private set; }

        /// <summary>
        /// The game scenes and required mods of the procedure.
        /// </summary>
        internal Availability Availability { get; private set; }

        /// <summary>
        /// For an instance member of a base class, the game scenes and required mods it takes
        /// in each derived class, by the derived class's CLR type. Null when every derived class
        /// takes those of this procedure.
        /// </summary>
        internal IDictionary<Type, Availability> SubclassAvailability { get; set; }

        /// <summary>
        /// The game scenes and required mods that apply when the procedure is called on the
        /// given instance: those of the instance's own class, or of this procedure.
        /// </summary>
        internal Availability AvailabilityFor (object instance)
        {
            if (SubclassAvailability == null || instance == null)
                return Availability;
            for (var type = instance.GetType (); type != null; type = type.BaseType) {
                Availability availability;
                if (SubclassAvailability.TryGetValue (type, out availability))
                    return availability;
            }
            return Availability;
        }

        /// <summary>
        /// Create a procedure signature. An id of 0 means the id is generated from the name.
        /// </summary>
        internal ProcedureSignature (string serviceName, ProcedureKind kind, string className, string memberName, uint id, string documentation, ProcedureHandler handler, GameScene gameScene, bool deprecated, string deprecatedReason, bool isInternal = false, ModRequirement requiredMod = null)
        {
            Kind = kind;
            ClassName = className;
            MemberName = memberName;
            Name = EncodeName (kind, className, memberName);
            Service = serviceName;
            FullyQualifiedName = serviceName + "." + Name;
            Id = AttributeUtils.GetId (Name, id);
            Documentation = DocumentationUtils.ResolveCrefs (documentation);
            Handler = handler;
            Availability = new Availability (gameScene, requiredMod);
            Deprecated = deprecated;
            DeprecatedReason = deprecatedReason;
            Internal = isInternal;
            if (Internal && serviceName != "KRPC")
                throw new ServiceException (FullyQualifiedName + " is internal, which only a procedure of the KRPC service can be");
            Parameters = handler.Parameters.Select (x => new ParameterSignature (FullyQualifiedName, x)).ToList ();

            var returnType = handler.Method.ReturnType;
            if (typeof (Operation).IsAssignableFrom (returnType)) {
                if (kind == ProcedureKind.Getter && returnType == typeof (Operation))
                    throw new ServiceException (FullyQualifiedName + " returns an operation with no value, which a getter cannot do");
                IsOperation = true;
                returnType = returnType == typeof (Operation) ? typeof (void) : returnType.GetGenericArguments () [0];
            }
            Streamable = !Reflection.HasAttribute<NotStreamableAttribute> (handler.Method);
            HasReturnType = (returnType != typeof(void));
            if (HasReturnType) {
                if (!TypeUtils.IsAValidType (returnType))
                    throw new ServiceException (returnType + " is not a valid Procedure return type, " + "in " + FullyQualifiedName);
                // A stream or an event is returned only as the whole value, and a stream only by an
                // internal procedure
                if (TypeUtils.HoldsAStream (returnType) &&
                    returnType != typeof(Messages.Stream) && returnType != typeof(Event))
                    throw new ServiceException ("The return value of " + FullyQualifiedName + " holds a stream or an event inside another value");
                if (returnType == typeof(Messages.Stream) && !Internal)
                    throw new ServiceException ("The return value of " + FullyQualifiedName + " holds a stream, which only an internal procedure can return");
                if (TypeUtils.HoldsACall (returnType))
                    throw new ServiceException ("The return value of " + FullyQualifiedName + " holds a call, which only a parameter can");
                ReturnSpec = TypeSpec.Create (
                    returnType, handler.ReturnIsNullable, handler.ReturnNullablePaths,
                    "the return value of " + FullyQualifiedName);
            }
        }

        /// <summary>
        /// The name of a procedure in the service definitions, e.g. <c>Class_get_Foo</c>.
        /// </summary>
        internal static string EncodeName (ProcedureKind kind, string className, string memberName)
        {
            var prefix = className != null ? className + "_" : string.Empty;
            switch (kind) {
            case ProcedureKind.StaticMethod:
                return prefix + "static_" + memberName;
            case ProcedureKind.Getter:
                return prefix + "get_" + memberName;
            case ProcedureKind.Setter:
                return prefix + "set_" + memberName;
            default:
                return prefix + memberName;
            }
        }

        /// <summary>
        /// Whether the procedure is the getter or setter of a property.
        /// </summary>
        public bool IsProperty {
            get {
                return Kind == ProcedureKind.Getter || Kind == ProcedureKind.Setter;
            }
        }

        /// <summary>
        /// The values of the signature in a service definition.
        /// </summary>
        internal OrderedDictionary Serialize ()
        {
            var result = new OrderedDictionary ();
            result ["id"] = Id;
            result ["parameters"] = Parameters.Select (x => x.Serialize ()).ToList ();
            if (HasReturnType)
                result ["return_type"] = TypeUtils.SerializeType (ReturnSpec);
            if (GameScene != GameScene.All)
                result ["game_scenes"] = GameSceneUtils.Serialize(GameScene);
            if (RequiredMods != null)
                result ["required_mods"] = RequiredMods.Names ();
            result ["documentation"] = Documentation;
            ServiceSignature.SerializeDeprecation (result, Deprecated, DeprecatedReason);
            if (Internal)
                result ["internal"] = true;
            if (IsOperation)
                result ["multi_tick"] = true;
            return result;
        }
    }
}
