using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using KRPC.Mods;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service
{
    static class AttributeUtils
    {
        /// <summary>
        /// Get the name of the service for the given KRPCService annotated type
        /// </summary>
        public static string GetServiceName (Type type)
        {
            return Reflection.GetAttribute<KRPCServiceAttribute> (type).Name ?? type.Name;
        }

        /// <summary>
        /// Get the id of the service for the given KRPCService annotated type
        /// </summary>
        public static uint GetServiceId (Type type)
        {
            return GetId (GetServiceName (type), Reflection.GetAttribute<KRPCServiceAttribute> (type).Id);
        }

        /// <summary>
        /// The given id, or if it is 0 the id generated from the given name: the first 4
        /// bytes of its SHA-256 hash, read as a little-endian integer.
        /// </summary>
        public static uint GetId (string name, uint id)
        {
            if (id != 0)
                return id;
            using (var sha256 = SHA256.Create ()) {
                var hash = sha256.ComputeHash (Encoding.UTF8.GetBytes (name));
                return hash [0] | (uint)hash [1] << 8 | (uint)hash [2] << 16 | (uint)hash [3] << 24;
            }
        }

        /// <summary>
        /// The id of the given class, enumeration, structure or exception type: the id set in
        /// its attribute, or the hash of its name.
        /// </summary>
        public static uint GetTypeId (Type type)
        {
            return GetId (type.Name, GetTypeAttribute (type).Id);
        }

        // The attribute of a class, enumeration, structure or exception type
        static ITypeAttribute GetTypeAttribute (Type type)
        {
            if (Reflection.HasAttribute<KRPCClassAttribute> (type))
                return Reflection.GetAttribute<KRPCClassAttribute> (type);
            if (Reflection.HasAttribute<KRPCEnumAttribute> (type))
                return Reflection.GetAttribute<KRPCEnumAttribute> (type);
            if (Reflection.HasAttribute<KRPCStructAttribute> (type))
                return Reflection.GetAttribute<KRPCStructAttribute> (type);
            if (Reflection.HasAttribute<KRPCExceptionAttribute> (type))
                return Reflection.GetAttribute<KRPCExceptionAttribute> (type);
            throw new ArgumentException (type + " is not a kRPC class, enumeration, structure or exception");
        }

        /// <summary>
        /// The id set in the attribute of the given procedure, method or extension method,
        /// or 0 for none.
        /// </summary>
        public static uint GetMethodId (MethodInfo method)
        {
            if (Reflection.HasAttribute<KRPCProcedureAttribute> (method))
                return Reflection.GetAttribute<KRPCProcedureAttribute> (method).Id;
            return Reflection.GetAttribute<KRPCMethodAttribute> (method).Id;
        }

        /// <summary>
        /// Whether the attribute of the given procedure marks it internal.
        /// </summary>
        public static bool GetProcedureInternal (MethodInfo method)
        {
            return Reflection.GetAttribute<KRPCProcedureAttribute> (method).Internal;
        }

        /// <summary>
        /// The id set in the attribute of the given property for its getter or setter, or
        /// 0 for none.
        /// </summary>
        public static uint GetPropertyId (ICustomAttributeProvider property, bool isSetter)
        {
            var attribute = Reflection.GetAttribute<KRPCPropertyAttribute> (property);
            return isSetter ? attribute.SetterId : attribute.GetterId;
        }

        /// <summary>
        /// The id set for a method of the given class, or 0 for none.
        /// </summary>
        public static uint GetClassMethodId (Type cls, MethodInfo method)
        {
            return GetClassMemberId (cls, method, GetMethodId (method), x => x.Id);
        }

        /// <summary>
        /// The id set for the getter or setter of a property of the given class, or 0 for none.
        /// </summary>
        public static uint GetClassPropertyId (Type cls, PropertyInfo property, bool isSetter)
        {
            return GetClassMemberId (cls, property, GetPropertyId (property, isSetter),
                                     x => isSetter ? x.SetterId : x.GetterId);
        }

        /// <summary>
        /// The id set for a member of the given class. The member's own attribute sets it when
        /// the class declares the member, and a KRPCProcedureId on the class when the class
        /// inherits it.
        /// </summary>
        static uint GetClassMemberId (Type cls, MemberInfo member, uint memberId,
                                      Func<KRPCProcedureIdAttribute, uint> inheritedId)
        {
            var declaringType = member.DeclaringType;
            if (declaringType == cls)
                return memberId;
            // An id on a member of a base KRPCClass belongs to the base's procedure
            if (memberId != 0 && !Reflection.HasAttribute<KRPCClassAttribute> (declaringType))
                throw new ServiceException (
                    (member is MethodInfo ? "KRPCMethod " : "KRPCProperty ") + declaringType + "." + member.Name +
                    " sets an id, but " + declaringType + " is not a KRPCClass; set the id on " + cls +
                    " with KRPCProcedureId");
            var attribute = Reflection.GetAttributes<KRPCProcedureIdAttribute> (cls)
                .FirstOrDefault (x => x.Member == member.Name);
            return attribute == null ? 0 : inheritedId (attribute);
        }

        /// <summary>
        /// Get the game scene(s) that the service should be available during
        /// </summary>
        public static GameScene GetServiceGameScene (Type type)
        {
            return Inherit (Reflection.GetAttribute<KRPCServiceAttribute> (type).GameScene, GameScene.All);
        }

        /// <summary>
        /// Get the game scene(s) that the procedure should be available during
        /// </summary>
        public static GameScene GetProcedureGameScene (MethodBase method, GameScene serviceGameScene)
        {
            return Inherit (Reflection.GetAttribute<KRPCProcedureAttribute> (method).GameScene, serviceGameScene);
        }

        /// <summary>
        /// Get the game scene(s) that the getter or the setter of a property, class property or
        /// extension property should be available during: the accessor's own, then the
        /// property's, then the inherited ones
        /// </summary>
        public static GameScene GetPropertyGameScene (MemberInfo property, GameScene inherited, bool isSetter)
        {
            var attribute = Reflection.GetAttribute<KRPCPropertyAttribute> (property);
            var accessorGameScene = isSetter ? attribute.SetterGameScene : attribute.GetterGameScene;
            return Inherit (accessorGameScene, Inherit (attribute.GameScene, inherited));
        }

        /// <summary>
        /// Get the game scene(s) that the class method or extension method should be
        /// available during
        /// </summary>
        public static GameScene GetMethodGameScene (MethodBase method, GameScene classGameScene)
        {
            return Inherit (Reflection.GetAttribute<KRPCMethodAttribute> (method).GameScene, classGameScene);
        }

        // The given scene, or the inherited one for GameScene.Inherit
        static GameScene Inherit (GameScene scene, GameScene inherited)
        {
            return scene == GameScene.Inherit ? inherited : scene;
        }

        /// <summary>
        /// Get whether the given member is deprecated, i.e. annotated with the standard
        /// [Obsolete] attribute. If it is, <paramref name="reason"/> is set to the
        /// attribute's message (empty when none was given). The message may contain
        /// see-cref markup; crefs are resolved relative to the declaring type.
        /// </summary>
        public static bool GetDeprecated (ICustomAttributeProvider member, out string reason)
        {
            if (Reflection.HasAttribute<ObsoleteAttribute> (member)) {
                reason = Reflection.GetAttribute<ObsoleteAttribute> (member).Message ?? string.Empty;
                reason = DocumentationUtils.ResolveDeprecationReason (reason, GetDeprecationContext (member));
                return true;
            }
            reason = string.Empty;
            return false;
        }

        static Type GetDeprecationContext (ICustomAttributeProvider member)
        {
            var type = member as Type;
            if (type != null)
                return type;
            var memberInfo = member as MemberInfo;
            return memberInfo == null ? null : memberInfo.DeclaringType;
        }

        /// <summary>
        /// Get whether the given property is deprecated. The [Obsolete] attribute is read
        /// from the property itself, falling back to the given accessor method.
        /// </summary>
        public static bool GetPropertyDeprecated (PropertyInfo property, MethodInfo accessor, out string reason)
        {
            if (Reflection.HasAttribute<ObsoleteAttribute> (property))
                return GetDeprecated (property, out reason);
            return GetDeprecated (accessor, out reason);
        }

        /// <summary>
        /// Get whether a stream cannot call the given method, i.e. it is annotated with the
        /// KRPCNotStreamable attribute.
        /// </summary>
        public static bool GetNotStreamable (MethodInfo method)
        {
            return Reflection.HasAttribute<KRPCNotStreamableAttribute> (method);
        }

        /// <summary>
        /// Get whether a stream cannot call the given accessor of a property. The attribute is
        /// read from the property, which marks both accessors, or from the accessor.
        /// </summary>
        public static bool GetPropertyNotStreamable (PropertyInfo property, MethodInfo accessor)
        {
            return Reflection.HasAttribute<KRPCNotStreamableAttribute> (property) || GetNotStreamable (accessor);
        }

        /// <summary>
        /// Get the name of the service for the given KRPCClass annotated type
        /// </summary>
        public static string GetClassServiceName (Type type)
        {
            return GetTypeServiceName (type, Reflection.GetAttribute<KRPCClassAttribute> (type));
        }

        /// <summary>
        /// Get the mod integrations the given service, class or member requires, from its
        /// KRPCRequiresMod attributes, or <paramref name="inherited"/> if it has none.
        /// </summary>
        public static ModRequirement GetRequiredMod (ICustomAttributeProvider member, ModRequirement inherited)
        {
            var attributes = Reflection.GetAttributes<KRPCRequiresModAttribute> (member).ToList ();
            if (attributes.Count == 0)
                return inherited;
            var alternatives = new List<IList<ModAPI>> ();
            foreach (var attribute in attributes) {
                if (attribute.Types.Length == 0)
                    throw new ServiceException ("KRPCRequiresMod on " + member + " names no integration");
                alternatives.Add (attribute.Types.Select (type => GetModAPI (member, type)).ToList ().AsReadOnly ());
            }
            return new ModRequirement (alternatives.AsReadOnly ());
        }

        /// <summary>
        /// Get the mod integrations the given property requires, as
        /// <see cref="GetRequiredMod"/>. Throws an exception if an accessor of the property
        /// has a KRPCRequiresMod attribute, as only the property's own attributes apply.
        /// </summary>
        public static ModRequirement GetPropertyRequiredMod (PropertyInfo property, ModRequirement inherited)
        {
            foreach (var accessor in property.GetAccessors (true)) {
                if (Reflection.GetAttributes<KRPCRequiresModAttribute> (accessor).Any ())
                    throw new ServiceException (
                        "KRPCRequiresMod on an accessor of " + property.Name + ", in place of on the property");
            }
            return GetRequiredMod (property, inherited);
        }

        static ModAPI GetModAPI (ICustomAttributeProvider member, Type type)
        {
            if (type == null || type.IsAbstract || !type.IsSubclassOf (typeof (ModAPI)))
                throw new ServiceException (
                    "KRPCRequiresMod on " + member + " names " + (type == null ? "null" : type.ToString ()) +
                    ", which is not a subclass of " + typeof (ModAPI));
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (type.GetConstructor (flags, null, Type.EmptyTypes, null) == null)
                throw new ServiceException (
                    "KRPCRequiresMod on " + member + " names " + type + ", which has no parameterless constructor");
            try {
                return ModAPI.Get (type);
            } catch (InvalidOperationException exn) {
                throw new ServiceException ("KRPCRequiresMod on " + member + " names " + type + ": " + exn.Message);
            }
        }

        /// <summary>
        /// Get the name of the service for the given KRPCEnum annotated type
        /// </summary>
        public static string GetEnumServiceName (Type type)
        {
            return GetTypeServiceName (type, Reflection.GetAttribute<KRPCEnumAttribute> (type));
        }

        /// <summary>
        /// Get the name of the service for the given KRPCStruct annotated type
        /// </summary>
        public static string GetStructServiceName (Type type)
        {
            return GetTypeServiceName (type, Reflection.GetAttribute<KRPCStructAttribute> (type));
        }

        /// <summary>
        /// Get the name of the service for the given KRPCException annotated type
        /// </summary>
        public static string GetExceptionServiceName (Type type)
        {
            return GetTypeServiceName (type, Reflection.GetAttribute<KRPCExceptionAttribute> (type));
        }

        /// <summary>
        /// Get the name of the service for a class, enumeration, structure or exception type
        /// with the given attribute: the service the attribute names, or the one the type is
        /// declared in.
        /// </summary>
        public static string GetTypeServiceName (Type type, ITypeAttribute attribute)
        {
            return attribute.Service ?? GetServiceName (type.DeclaringType);
        }

        /// <summary>
        /// Returns whether the procedure/method can return null.
        /// </summary>
        public static bool GetNullable (ICustomAttributeProvider member)
        {
            if (Reflection.HasAttribute<KRPCProcedureAttribute> (member))
                return Reflection.GetAttribute<KRPCProcedureAttribute> (member).Nullable;
            if (Reflection.HasAttribute<KRPCMethodAttribute> (member))
                return Reflection.GetAttribute<KRPCMethodAttribute> (member).Nullable;
            if (Reflection.HasAttribute<KRPCPropertyAttribute> (member))
                return Reflection.GetAttribute<KRPCPropertyAttribute> (member).Nullable;
            throw new ArgumentException ("member is not a kRPC procedure, method or property", nameof(member));
        }

        /// <summary>
        /// The paths the KRPCNullable attributes on the given member name, each a nullable
        /// position inside its type.
        /// </summary>
        public static IEnumerable<IList<Position>> GetNullablePaths (ICustomAttributeProvider member)
        {
            return Reflection.GetAttributes<KRPCNullableAttribute> (member)
                .Select (attribute => attribute.Path);
        }
    }
}
