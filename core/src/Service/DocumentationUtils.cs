using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.Service
{
    static class DocumentationUtils
    {
        public static string ResolveCrefs (string documentation)
        {
            if (documentation.Length == 0)
                return string.Empty;
            return Transform (documentation, ResolveCref);
        }

        /// <summary>
        /// Resolve the crefs in a deprecation reason, the XML text of an [Obsolete] message.
        /// A cref in an attribute string stays as written, so we resolve it against the
        /// declaring type. It is a member name, a Type.Member pair, a type name, or the
        /// fully-qualified compiler form. A message with no markup is returned as it is.
        /// </summary>
        public static string ResolveDeprecationReason (string reason, Type context)
        {
            if (reason.Length == 0 || reason.IndexOf ('<') < 0)
                return reason;
            string result;
            try {
                result = Transform ("<doc>" + reason + "</doc>", cref => ResolveAuthorCref (cref, context));
            } catch (XmlException exn) {
                throw new DocumentationException (
                    "Failed to parse deprecation reason '" + reason + "' as XML: " + exn.Message);
            }
            // Strip the <doc> wrapper element
            return result.Substring (5, result.Length - 11);
        }

        static string Transform (string documentation, Func<string, string> resolveCref)
        {
            var output = new StringBuilder ();
            using (XmlReader reader = XmlReader.Create (new StringReader (documentation))) {
                var ws = new XmlWriterSettings ();
                ws.OmitXmlDeclaration = true;
                ws.NewLineChars = "\n";
                using (XmlWriter writer = XmlWriter.Create (output, ws)) {
                    while (reader.Read ()) {
                        switch (reader.NodeType) {
                        case XmlNodeType.Element:
                            writer.WriteStartElement (reader.Name);
                            bool shortTag = reader.IsEmptyElement;
                            for (int i = 0; i < reader.AttributeCount; i++) {
                                reader.MoveToAttribute (i);
                                var name = reader.Name;
                                var value = reader.Value;
                                if (name == "cref")
                                    value = resolveCref (value);
                                writer.WriteStartAttribute (name);
                                writer.WriteValue (value);
                                writer.WriteEndAttribute ();
                            }
                            if (shortTag)
                                writer.WriteEndElement ();
                            break;
                        case XmlNodeType.Text:
                        case XmlNodeType.SignificantWhitespace:
                        case XmlNodeType.Whitespace:
                            writer.WriteString (reader.Value);
                            break;
                        case XmlNodeType.XmlDeclaration:
                        case XmlNodeType.ProcessingInstruction:
                            writer.WriteProcessingInstruction (reader.Name, reader.Value);
                            break;
                        case XmlNodeType.Comment:
                            writer.WriteComment (reader.Value);
                            break;
                        case XmlNodeType.EndElement:
                            writer.WriteFullEndElement ();
                            break;
                        default:
                            throw new DocumentationException ("Unhandled XML node of type " + reader.NodeType);
                        }
                    }
                }
            }
            return output.ToString ();
        }

        static string ResolveCref (string cref)
        {
            if (cref.Length <= 3 || cref [1] != ':')
                throw new DocumentationException ("Invalid cref '" + cref + "'");
            var code = cref [0];
            var reference = cref.Substring (2);
            if (code == 'T')
                return ResolveTypeCref (reference);
            if (code == 'M')
                return ResolveMethodCref (reference);
            if (code == 'P')
                return ResolvePropertyCref (reference);
            if (code == 'F')
                return ResolveFieldCref (reference);
            throw new DocumentationException ("Invalid code '" + code + "' in cref '" + cref + "'");
        }

        static string ResolveAuthorCref (string cref, Type context)
        {
            // Fully-qualified compiler form, e.g. "M:Full.Name.Of.Type.Member"
            if (cref.Length > 2 && cref [1] == ':')
                return ResolveCref (cref);
            if (cref.Length == 0 || context == null)
                throw new DocumentationException ("Failed to resolve cref '" + cref + "'");
            var dot = cref.LastIndexOf ('.');
            string result = null;
            if (dot < 0) {
                // A member of the declaring type, or a type name
                result = TryResolveMember (context, cref) ?? TryResolveTypeCref (context, cref);
            } else {
                // Type.Member, or a (partially) qualified type name
                var type = FindType (context, cref.Substring (0, dot));
                if (type != null)
                    result = TryResolveMember (type, cref.Substring (dot + 1));
                if (result == null)
                    result = TryResolveTypeCref (context, cref);
            }
            if (result == null)
                throw new DocumentationException (
                    "Failed to resolve cref '" + cref + "' in deprecation reason on '" + context.Name + "'");
            return result;
        }

        static string TryResolveMember (Type type, string name)
        {
            var property = type.GetProperty (name);
            if (property != null && Reflection.HasAttribute<KRPCPropertyAttribute> (property))
                return FormatPropertyCref (type, property);
            var method = FindMethod (type, name, null);
            if (method != null && IsAKRPCMethod (method))
                return FormatMethodCref (type, method);
            var field = type.GetField (name);
            if (field != null && Reflection.HasAttribute<KRPCEnumAttribute> (type))
                return FormatFieldCref (type, field);
            return null;
        }

        static string TryResolveTypeCref (Type context, string name)
        {
            var type = FindType (context, name);
            return type == null ? null : FormatTypeCref (type);
        }

        /// <summary>
        /// Find a kRPC type by its name, which may be partly qualified. The search tries the
        /// context type, then the kRPC types in the context's assembly, by name or by the end
        /// of their full name. It then tries the full name, as <see cref="FindType(string)"/>
        /// does. Throws an exception if the name is ambiguous in the context's assembly.
        /// </summary>
        static Type FindType (Type context, string name)
        {
            if (context.Name == name)
                return context;
            var candidates = context.Assembly.GetTypes ()
                .Where (t => Reflection.HasAttribute<KRPCServiceAttribute> (t) ||
                        Reflection.HasAttribute<KRPCClassAttribute> (t) ||
                        Reflection.HasAttribute<KRPCEnumAttribute> (t) ||
                        Reflection.HasAttribute<KRPCStructAttribute> (t) ||
                        Reflection.HasAttribute<KRPCExceptionAttribute> (t))
                .Where (t => t.Name == name ||
                        (t.FullName != null && t.FullName.Replace ('+', '.').EndsWith ("." + name, StringComparison.Ordinal)))
                .ToList ();
            if (candidates.Count > 1)
                throw new DocumentationException (
                    "Ambiguous cref '" + name + "': matches " +
                    string.Join (", ", candidates.Select (t => t.FullName).ToArray ()));
            if (candidates.Count == 1)
                return candidates [0];
            return FindType (name);
        }

        /// <summary>
        /// Returns the type with the given full name, from the assemblies that can declare kRPC
        /// attributes and the system exceptions that kRPC exceptions map, or null.
        /// </summary>
        static Type FindType (string name)
        {
            var type = Reflection.GetType (name, typeof (KRPCServiceAttribute).Assembly);
            if (type != null)
                return type;
            name = name.Replace ('+', '.');
            return Scanner.Scanner.GetMappedExceptionTypes ().Keys.FirstOrDefault (x => x.FullName.Replace ('+', '.') == name);
        }

        static string ResolveTypeCref (string reference)
        {
            return FormatTypeCref (GetType (reference));
        }

        static string FormatTypeCref (Type type)
        {
            var name = type.Name;
            if (Reflection.HasAttribute<KRPCServiceAttribute> (type)) {
                ValidationUtils.ValidateKRPCService (type);
                return "T:" + AttributeUtils.GetServiceName (type);
            } else if (Reflection.HasAttribute<KRPCClassAttribute> (type)) {
                ValidationUtils.ValidateKRPCClass (type);
                return "T:" + AttributeUtils.GetClassServiceName (type) + "." + name;
            } else if (Reflection.HasAttribute<KRPCEnumAttribute> (type)) {
                ValidationUtils.ValidateKRPCEnum (type);
                return "T:" + AttributeUtils.GetEnumServiceName (type) + "." + name;
            } else if (Reflection.HasAttribute<KRPCStructAttribute> (type)) {
                ValidationUtils.ValidateKRPCStruct (type);
                return "T:" + AttributeUtils.GetStructServiceName (type) + "." + name;
            } else if (Reflection.HasAttribute<KRPCExceptionAttribute> (type)) {
                ValidationUtils.ValidateKRPCException (type);
                return "T:" + AttributeUtils.GetExceptionServiceName (type) + "." + name;
            }
            // A system exception that a kRPC exception maps
            Type mappedType;
            if (Scanner.Scanner.GetMappedExceptionTypes ().TryGetValue (type, out mappedType))
                return FormatTypeCref (mappedType);
            throw new DocumentationException (
                "Type '" + name + "' is not a kRPC service, class, enumeration, structure or exception");
        }

        static string ResolveMethodCref (string reference)
        {
            var name = reference.Split (new char[]{'('}) [0];
            var type = GetType (GetTypeName (name));
            var method = GetMethod (type, GetMemberName (name), "M:" + reference);
            return FormatMethodCref (type, method);
        }

        static string FormatMethodCref (Type type, MethodInfo method)
        {
            var name = type.Name + "." + method.Name;
            if (Reflection.HasAttribute<KRPCProcedureAttribute> (method)) {
                ValidationUtils.ValidateKRPCProcedure (method);
                ValidationUtils.ValidateKRPCService (type);
                return "M:" + AttributeUtils.GetServiceName (type) + "." + method.Name;
            } else if (Reflection.HasAttribute<KRPCMethodAttribute> (method)) {
                ValidationUtils.ValidateKRPCMethod (type, method);
                ValidationUtils.ValidateKRPCClass (type);
                return "M:" + AttributeUtils.GetClassServiceName (type) + "." + name;
            }
            throw new DocumentationException ("'" + name + "' is not a kRPC procedure or method");
        }

        static string ResolvePropertyCref (string reference)
        {
            var type = GetType (GetTypeName (reference));
            var property = GetProperty (type, GetMemberName (reference));
            return FormatPropertyCref (type, property);
        }

        static string FormatPropertyCref (Type type, PropertyInfo property)
        {
            var name = type.Name + "." + property.Name;
            if (Reflection.HasAttribute<KRPCPropertyAttribute> (property)) {
                if (Reflection.HasAttribute<KRPCServiceAttribute> (type)) {
                    ValidationUtils.ValidateKRPCProperty (property);
                    ValidationUtils.ValidateKRPCService (type);
                    return "M:" + AttributeUtils.GetServiceName (type) + "." + property.Name;
                } else if (Reflection.HasAttribute<KRPCClassAttribute> (type)) {
                    ValidationUtils.ValidateKRPCClassProperty (type, property);
                    ValidationUtils.ValidateKRPCClass (type);
                    return "M:" + AttributeUtils.GetClassServiceName (type) + "." + name;
                } else if (Reflection.HasAttribute<KRPCStructAttribute> (type)) {
                    ValidationUtils.ValidateKRPCStruct (type);
                    return "M:" + AttributeUtils.GetStructServiceName (type) + "." + name;
                }
            }
            throw new DocumentationException ("'" + name + "' is not a kRPC property or structure field");
        }

        static string ResolveFieldCref (string reference)
        {
            var type = GetType (GetTypeName (reference));
            var field = GetField (type, GetMemberName (reference));
            return FormatFieldCref (type, field);
        }

        static string FormatFieldCref (Type type, FieldInfo field)
        {
            var name = type.Name + "." + field.Name;
            if (Reflection.HasAttribute<KRPCEnumAttribute> (type)) {
                ValidationUtils.ValidateKRPCEnum (type);
                return "M:" + AttributeUtils.GetEnumServiceName (type) + "." + name;
            }
            throw new DocumentationException ("'" + name + "' is not a kRPC enumeration value");
        }

        static string GetTypeName (string reference)
        {
            var parts = reference.Split (new char[]{'.'}).ToList ();
            parts.RemoveAt (parts.Count - 1);
            return string.Join (".", parts.ToArray ());
        }

        static string GetMemberName (string reference)
        {
            var parts = reference.Split (new char[]{'.'}).ToList ();
            return parts [parts.Count - 1];
        }

        static Type GetType (string name)
        {
            var type = FindType (name);
            if (type == null)
                throw new DocumentationException ("Type '" + name + "' not found");
            return type;
        }

        static MethodInfo GetMethod (Type type, string name, string cref)
        {
            var method = FindMethod (type, name, cref);
            if (method == null)
                throw new DocumentationException ("Method '" + type.Name + "." + name + "' not found");
            return method;
        }

        /// <summary>
        /// The public method of the type with the given name, or null. Of several overloads,
        /// we take the one the cref names, else the one with a kRPC attribute.
        /// </summary>
        static MethodInfo FindMethod (Type type, string name, string cref)
        {
            var methods = type.GetMethods ().Where (x => x.Name == name).ToList ();
            if (methods.Count <= 1)
                return methods.FirstOrDefault ();
            return methods.FirstOrDefault (x => cref != null && DocumentationExtensions.GetDocumentationName (x) == cref) ??
                methods.FirstOrDefault (IsAKRPCMethod);
        }

        static bool IsAKRPCMethod (MethodInfo method)
        {
            return Reflection.HasAttribute<KRPCProcedureAttribute> (method) ||
                Reflection.HasAttribute<KRPCMethodAttribute> (method);
        }

        static PropertyInfo GetProperty (Type type, string name)
        {
            var property = type.GetProperty (name);
            if (property == null)
                throw new DocumentationException ("Property '" + type.Name + "." + name + "' not found");
            return property;
        }

        static FieldInfo GetField (Type type, string name)
        {
            var field = type.GetField (name);
            if (field == null)
                throw new DocumentationException ("Field '" + type.Name + "." + name + "' not found");
            return field;
        }
    }
}
