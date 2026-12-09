using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;
using Info = KRPC.Service.KRPC;

namespace KRPC.Server.ProtocolBuffers
{
    static class MessageExtensions
    {
        public static Schema.KRPC.Response ToProtobufMessage (this Response response)
        {
            var result = new Schema.KRPC.Response ();
            result.Id = response.Id;
            if (response.HasError)
                result.Error = response.Error.ToProtobufMessage ();
            result.Results.Add (response.Results.Select (ToProtobufMessage));
            return result;
        }

        public static Schema.KRPC.ProcedureResult ToProtobufMessage (this ProcedureResult procedureResult)
        {
            var result = new Schema.KRPC.ProcedureResult ();
            Set (result, procedureResult);
            return result;
        }

        /// <summary>
        /// Set the fields of a reused wire result from a procedure result.
        /// </summary>
        public static void Fill (Schema.KRPC.ProcedureResult result, ProcedureResult procedureResult)
        {
            result.Value = Google.Protobuf.ByteString.Empty;
            result.IsNull = false;
            result.Error = null;
            Set (result, procedureResult);
        }

        /// <summary>
        /// Set the fields of a wire result whose fields hold their defaults.
        /// </summary>
        static void Set (Schema.KRPC.ProcedureResult result, ProcedureResult procedureResult)
        {
            if (procedureResult.HasValue) {
                if (procedureResult.Value == null)
                    result.IsNull = true;
                else
                    result.Value = procedureResult.EncodedValue ??
                        Encoder.Encode (procedureResult.Value, procedureResult.Spec);
            }
            if (procedureResult.HasError)
                result.Error = procedureResult.Error.ToProtobufMessage ();
        }

        public static Schema.KRPC.Error ToProtobufMessage (this Error error)
        {
            return new Schema.KRPC.Error {
                Service = error.Service,
                Exception = error.Exception,
                ServiceId = error.ServiceId,
                ExceptionId = error.ExceptionId,
                Description = error.Description,
                StackTrace = error.StackTrace
            };
        }

        public static Schema.KRPC.Services ToProtobufMessage (this Service.Messages.Services services)
        {
            var result = new Schema.KRPC.Services ();
            result.Services_.Add (services.Signatures.Select (ToProtobufMessage));
            return result;
        }

        /// <summary>
        /// A service, with its members grouped as <see cref="Info.ServiceInfo"/> groups them,
        /// and every procedure in the flat list.
        /// </summary>
        public static Schema.KRPC.Service ToProtobufMessage (this ServiceSignature service)
        {
            var result = new Info.ServiceInfo (service).ToProtobufMessage ();
            result.Procedures.Add (service.Procedures.Values.Select (ToProtobufMessage));
            return result;
        }

        static Schema.KRPC.Service ToProtobufMessage (this Info.ServiceInfo service)
        {
            var result = new Schema.KRPC.Service ();
            result.Name = service.Name;
            result.Id = service.Id;
            result.ServiceProcedures.Add (service.Procedures.Select (ToProtobufMessage));
            result.Properties.Add (service.Properties.Select (ToProtobufMessage));
            result.Classes.Add (service.Classes.Select (ToProtobufMessage));
            result.Enumerations.Add (service.Enumerations.Select (ToProtobufMessage));
            result.Structs.Add (service.Structs.Select (ToProtobufMessage));
            result.Exceptions.Add (service.Exceptions.Select (ToProtobufMessage));
            result.Documentation = service.Documentation;
            result.Deprecated = service.Deprecated;
            result.DeprecatedReason = service.DeprecatedReason;
            return result;
        }

        static Schema.KRPC.Procedure ToProtobufMessage (this Info.ProcedureInfo procedure)
        {
            var result = new Schema.KRPC.Procedure ();
            result.Name = procedure.Name;
            result.Procedure_ = procedure.Procedure;
            result.Id = procedure.Id;
            result.Parameters.Add (procedure.Parameters.Select (ToProtobufMessage));
            if (procedure.ReturnType.HasValue)
                result.ReturnType = procedure.ReturnType.Value.ToProtobufMessage ();
            result.GameScenes.Add (ToProtobufMessage (procedure.GameScenes));
            result.Documentation = procedure.Documentation;
            result.Deprecated = procedure.Deprecated;
            result.DeprecatedReason = procedure.DeprecatedReason;
            result.Internal = procedure.Internal;
            result.MultiTick = procedure.MultiTick;
            result.RequiredMods.Add (procedure.RequiredMods.Select (ToProtobufMessage));
            return result;
        }

        static Schema.KRPC.Parameter ToProtobufMessage (this Info.ParameterInfo parameter)
        {
            var result = new Schema.KRPC.Parameter ();
            result.Name = parameter.Name;
            result.Type = parameter.Type.ToProtobufMessage ();
            result.HasDefaultValue = parameter.HasDefaultValue;
            result.DefaultValue = Google.Protobuf.ByteString.CopyFrom (parameter.DefaultValue);
            result.DefaultValueIsNull = parameter.DefaultValueIsNull;
            return result;
        }

        static Schema.KRPC.Property ToProtobufMessage (this Info.PropertyInfo property)
        {
            var result = new Schema.KRPC.Property ();
            result.Name = property.Name;
            result.Type = property.Type.ToProtobufMessage ();
            result.Documentation = property.Documentation;
            if (property.Getter.HasValue)
                result.Getter = property.Getter.Value.ToProtobufMessage ();
            if (property.Setter.HasValue)
                result.Setter = property.Setter.Value.ToProtobufMessage ();
            return result;
        }

        static Schema.KRPC.Accessor ToProtobufMessage (this Info.AccessorInfo accessor)
        {
            var result = new Schema.KRPC.Accessor ();
            result.Procedure = accessor.Procedure;
            result.Id = accessor.Id;
            result.GameScenes.Add (ToProtobufMessage (accessor.GameScenes));
            result.Deprecated = accessor.Deprecated;
            result.DeprecatedReason = accessor.DeprecatedReason;
            result.MultiTick = accessor.MultiTick;
            result.RequiredMods.Add (accessor.RequiredMods.Select (ToProtobufMessage));
            return result;
        }

        static Schema.KRPC.ModRequirement ToProtobufMessage (this Info.ModRequirementInfo requirement)
        {
            var result = new Schema.KRPC.ModRequirement ();
            result.Mods.Add (requirement.Mods);
            return result;
        }

        // The two enumerations number the scenes the same
        internal static IList<Schema.KRPC.Procedure.Types.GameScene> ToProtobufMessage (IList<Info.GameScene> scenes)
        {
            return scenes.Select (x => (Schema.KRPC.Procedure.Types.GameScene)x).ToList ();
        }

        static Schema.KRPC.Class ToProtobufMessage (this Info.ClassInfo cls)
        {
            var result = new Schema.KRPC.Class ();
            result.Name = cls.Name;
            result.Id = cls.Id;
            if (cls.Base.HasValue) {
                var baseType = cls.Base.Value;
                result.Base = baseType.Service + "." + baseType.Name;
                result.BaseType = baseType.ToProtobufMessage ();
            }
            result.Methods.Add (cls.Methods.Select (ToProtobufMessage));
            result.StaticMethods.Add (cls.StaticMethods.Select (ToProtobufMessage));
            result.Properties.Add (cls.Properties.Select (ToProtobufMessage));
            result.Documentation = cls.Documentation;
            result.Deprecated = cls.Deprecated;
            result.DeprecatedReason = cls.DeprecatedReason;
            return result;
        }

        static Schema.KRPC.Enumeration ToProtobufMessage (this Info.EnumerationInfo enumeration)
        {
            var result = new Schema.KRPC.Enumeration ();
            result.Name = enumeration.Name;
            result.Id = enumeration.Id;
            result.Values.Add (enumeration.Values.Select (ToProtobufMessage));
            result.Documentation = enumeration.Documentation;
            result.Deprecated = enumeration.Deprecated;
            result.DeprecatedReason = enumeration.DeprecatedReason;
            result.Flags = enumeration.Flags;
            return result;
        }

        static Schema.KRPC.EnumerationValue ToProtobufMessage (this Info.EnumerationValueInfo value)
        {
            var result = new Schema.KRPC.EnumerationValue ();
            result.Name = value.Name;
            result.Value = value.Value;
            result.Documentation = value.Documentation;
            result.Deprecated = value.Deprecated;
            result.DeprecatedReason = value.DeprecatedReason;
            return result;
        }

        static Schema.KRPC.Struct ToProtobufMessage (this Info.StructInfo str)
        {
            var result = new Schema.KRPC.Struct ();
            result.Name = str.Name;
            result.Id = str.Id;
            result.Fields.Add (str.Fields.Select (ToProtobufMessage));
            result.Documentation = str.Documentation;
            result.Deprecated = str.Deprecated;
            result.DeprecatedReason = str.DeprecatedReason;
            return result;
        }

        static Schema.KRPC.StructField ToProtobufMessage (this Info.StructFieldInfo field)
        {
            var result = new Schema.KRPC.StructField ();
            result.Name = field.Name;
            result.Type = field.Type.ToProtobufMessage ();
            result.Documentation = field.Documentation;
            result.Deprecated = field.Deprecated;
            result.DeprecatedReason = field.DeprecatedReason;
            return result;
        }

        static Schema.KRPC.Exception ToProtobufMessage (this Info.ExceptionInfo exception)
        {
            var result = new Schema.KRPC.Exception ();
            result.Name = exception.Name;
            result.Id = exception.Id;
            result.Documentation = exception.Documentation;
            result.Deprecated = exception.Deprecated;
            result.DeprecatedReason = exception.DeprecatedReason;
            result.MappedType = exception.MappedType;
            return result;
        }

        static Schema.KRPC.Type ToProtobufMessage (this Info.TypeInfo type)
        {
            var result = new Schema.KRPC.Type ();
            result.Code = (Schema.KRPC.Type.Types.TypeCode)type.Kind;
            result.Service = type.Service ?? string.Empty;
            result.Name = type.Name ?? string.Empty;
            result.ServiceId = type.ServiceId;
            result.Id = type.Id;
            result.Types_.Add (type.Types.Select (ToProtobufMessage));
            result.Nullable = type.Nullable;
            return result;
        }

        public static Schema.KRPC.Procedure ToProtobufMessage (this ProcedureSignature procedure)
        {
            var result = new Schema.KRPC.Procedure ();
            result.Name = procedure.Name;
            result.Procedure_ = procedure.Name;
            result.Id = procedure.Id;
            result.Parameters.Add (procedure.Parameters.Select (ToProtobufMessage));
            if (procedure.HasReturnType)
                result.ReturnType = procedure.ReturnSpec.ToProtobufMessage ();
            result.GameScenes.Add (ToProtobufMessage (procedure.GameScene));
            result.Documentation = procedure.Documentation;
            result.Deprecated = procedure.Deprecated;
            result.DeprecatedReason = procedure.DeprecatedReason;
            result.Internal = procedure.Internal;
            result.MultiTick = procedure.IsOperation;
            if (procedure.RequiredMods != null) {
                foreach (var mods in procedure.RequiredMods.Names ()) {
                    var requirement = new Schema.KRPC.ModRequirement ();
                    requirement.Mods.Add (mods);
                    result.RequiredMods.Add (requirement);
                }
            }
            return result;
        }

        /// <summary>
        /// The wire values of a game scene mask, matched by name, or an empty list for every
        /// scene, as the protocol defines it.
        /// </summary>
        internal static IList<Schema.KRPC.Procedure.Types.GameScene> ToProtobufMessage (GameScene scenes)
        {
            var result = new List<Schema.KRPC.Procedure.Types.GameScene> ();
            if (scenes == GameScene.All)
                return result;
            var descriptor = Schema.KRPC.Procedure.Descriptor.EnumTypes.Single ();
            foreach (var name in GameSceneUtils.Serialize (scenes)) {
                var value = descriptor.FindValueByName (name);
                if (value != null)
                    result.Add ((Schema.KRPC.Procedure.Types.GameScene)value.Number);
            }
            return result;
        }

        public static Schema.KRPC.Parameter ToProtobufMessage (this ParameterSignature parameter)
        {
            var result = new Schema.KRPC.Parameter ();
            result.Name = parameter.Name;
            result.Type = parameter.Spec.ToProtobufMessage ();
            result.HasDefaultValue = parameter.HasDefaultValue;
            if (parameter.HasDefaultValue) {
                if (parameter.DefaultValue == null)
                    result.DefaultValueIsNull = true;
                else
                    result.DefaultValue = Encoder.Encode (parameter.DefaultValue, parameter.Spec);
            }
            return result;
        }

        public static Schema.KRPC.Type ToProtobufMessage (this TypeSpec spec)
        {
            return new Info.TypeInfo (spec).ToProtobufMessage ();
        }

        public static Request ToMessage (this Schema.KRPC.Request request)
        {
            var result = new Request ();
            result.Id = request.Id;
            foreach (var call in request.Calls)
                result.Calls.Add (Decode (call));
            return result;
        }

        static ProcedureCall Decode (Schema.KRPC.ProcedureCall call)
        {
            try {
                return call.ToMessage ();
            } catch (System.Exception e) {
                // Fails only this call when it runs
                return new ProcedureCall (call.Service, call.ServiceId, call.Procedure, call.ProcedureId) {
                    DecodeException = e
                };
            }
        }

        /// <summary>
        /// Decode a request off the game thread. An argument holding an object is left
        /// encoded, as the object store belongs to the game thread, and the object resolves
        /// when its call runs. <see cref="DecodeRemaining"/> decodes the rest.
        /// </summary>
        public static Request ToMessageOffGameThread (this Schema.KRPC.Request request)
        {
            var result = new Request ();
            result.Id = request.Id;
            foreach (var call in request.Calls) {
                ProcedureCall decoded;
                try {
                    decoded = call.ToMessage (true);
                } catch (System.Exception) {
                    decoded = new ProcedureCall (call.Service, call.ServiceId, call.Procedure, call.ProcedureId) {
                        Encoded = call,
                        DecodeFailed = true
                    };
                }
                result.Calls.Add (decoded);
            }
            return result;
        }

        /// <summary>
        /// Decode the arguments <see cref="ToMessageOffGameThread"/> left encoded, on the game
        /// thread. A call that fails decodes again from the start, so that its error is the one
        /// a call decoded wholly on the game thread gives.
        /// </summary>
        public static void DecodeRemaining (this Request request)
        {
            var calls = request.Calls;
            for (int i = 0; i < calls.Count; i++) {
                var call = calls [i];
                if (call.Encoded == null)
                    continue;
                if (call.DecodeFailed || !TryDecodeRemaining (call))
                    calls [i] = Decode (call.Encoded);
            }
        }

        static bool TryDecodeRemaining (ProcedureCall call)
        {
            var arguments = call.Arguments;
            for (int i = 0; i < arguments.Count; i++) {
                var argument = arguments [i];
                if (argument.Encoded == null)
                    continue;
                try {
                    argument.Decoded (Encoder.Decode (argument.Encoded, argument.Spec));
                } catch (System.Exception) {
                    return false;
                }
            }
            call.Encoded = null;
            return true;
        }

        /// <summary>
        /// Decode a call. With <paramref name="deferObjects"/>, an argument holding an object
        /// is left encoded, and the call keeps its encoding for <see cref="DecodeRemaining"/>.
        /// </summary>
        public static ProcedureCall ToMessage (this Schema.KRPC.ProcedureCall call, bool deferObjects = false)
        {
            // Note: a call to an invalid procedure returns with no decoded arguments, and an invalid argument throws
            var result = new ProcedureCall (call.Service, call.ServiceId, call.Procedure, call.ProcedureId);
            try {
                var procedureSignature = Service.Services.Instance.GetProcedureSignature (result);
                result.CachedSignature = procedureSignature;
                foreach (var argument in call.Arguments) {
                    if (argument.Position >= (uint)procedureSignature.Parameters.Count)
                        throw new ArgumentException (
                            "Argument position " + argument.Position + " out of range" +
                            " for " + procedureSignature.FullyQualifiedName);
                    if (HasArgument (result, argument.Position))
                        throw new ArgumentException (
                            "Duplicate argument position " + argument.Position +
                            " for " + procedureSignature.FullyQualifiedName);
                    var spec = procedureSignature.Parameters [(int)argument.Position].Spec;
                    if (deferObjects && !argument.IsNull && !spec.HoldsOnlyValues) {
                        result.Arguments.Add (new Argument (argument.Position, argument.Value, spec));
                        result.Encoded = call;
                    } else
                        result.Arguments.Add (argument.ToMessage (spec));
                }
            } catch (RPCException) {
            }
            return result;
        }

        static bool HasArgument (ProcedureCall call, uint position)
        {
            var arguments = call.Arguments;
            for (var i = 0; i < arguments.Count; i++) {
                if (arguments [i].Position == position)
                    return true;
            }
            return false;
        }

        public static Argument ToMessage (this Schema.KRPC.Argument argument, TypeSpec spec)
        {
            var value = argument.IsNull ? null : Encoder.Decode (argument.Value, spec);
            return new Argument (argument.Position, value);
        }
    }
}
