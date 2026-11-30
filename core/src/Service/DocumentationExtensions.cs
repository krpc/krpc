using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using KRPC.Utils;

namespace KRPC.Service
{
    static class DocumentationExtensions
    {
        static readonly IDictionary<string, XmlNode> documentation = new Dictionary<string, XmlNode> ();

        /// <summary>
        /// Remove indentation from a multi-line string, where the first line
        /// is not indented, and following lines are indented.
        /// </summary>
        static string Dedent (string content)
        {
            var lines = content.Split ('\n');
            if (lines.Length == 1)
                return lines [0].Trim ();
            var indent = int.MaxValue;
            for (int i = 1; i < lines.Length; i++) {
                for (var j = 0; j < lines [i].Length; j++) {
                    if (lines [i] [j] != ' ') {
                        indent = Math.Min (indent, j);
                        break;
                    }
                }
            }
            if (indent == int.MaxValue)
                return content;
            lines [0] = new string (' ', indent) + lines [0];
            var result = string.Empty;
            foreach (var line in lines) {
                if (line.Length > indent)
                    result += line.Substring (indent);
                result += "\n";
            }
            return result.Trim ();
        }

        internal static string GetDocumentation (this MemberInfo member)
        {
            var membersNode = GetDocumentation (member.Module.Assembly.Location);
            if (membersNode == null)
                return string.Empty;
            var name = GetDocumentationName (member);
            foreach (XmlNode node in membersNode.ChildNodes) {
                var attr = node.Attributes.GetNamedItem ("name");
                if (attr != null && attr.Value == name) {
                    var content = string.Empty;
                    foreach (XmlNode child in node)
                        content += Dedent (child.OuterXml.Replace ("\r\n", "\n")) + "\n";
                    return "<doc>\n" + content.TrimEnd (null) + "\n</doc>";
                }
            }
            return string.Empty;
        }

        static XmlNode GetDocumentation (string assemblyPath)
        {
            return documentation.GetOrAdd (Path.ChangeExtension (assemblyPath, ".xml"), path => Load (assemblyPath, path));
        }

        static XmlNode Load (string assemblyPath, string path)
        {
            if (!File.Exists (path)) {
                Logger.WriteLine ("No documentation found for " + assemblyPath + " at " + path, Logger.Severity.Warning);
                return null;
            }
            Logger.WriteLine ("Loading documentation for " + assemblyPath + " from " + path);
            var document = new XmlDocument ();
            document.Load (path);
            var membersNodes = document.DocumentElement.GetElementsByTagName ("members");
            if (membersNodes.Count == 0)
                Logger.WriteLine ("Failed to load documentation for " + assemblyPath + " from " + path);
            return membersNodes.Item (0);
        }

        internal static string GetDocumentationName (MemberInfo member)
        {
            char prefix;
            var memberType = member as Type;
            string name = memberType != null ? memberType.FullName : member.DeclaringType.FullName + "." + member.Name;
            name = name.Replace ('+', '.');
            name = Regex.Replace (name, @"\[\[.+\]\]", string.Empty);

            switch (member.MemberType) {

            case MemberTypes.NestedType:
            case MemberTypes.TypeInfo:
                prefix = 'T';
                break;

            case MemberTypes.Method:
                prefix = 'M';
                var parameters = string.Join (",", ((MethodBase)member).GetParameters ().Select (x => TypeName (x.ParameterType)).ToArray ());
                if (!string.IsNullOrEmpty (parameters))
                    name += "(" + parameters + ")";
                break;

            case MemberTypes.Property:
                prefix = 'P';
                break;

            case MemberTypes.Field:
                prefix = 'F';
                break;

            default:
                throw new ArgumentException ("Unknown member type");
            }
            return prefix + ":" + name;
        }

        static string TypeName (Type type)
        {
            var name = type.FullName;
            name = name.Replace ('+', '.');
            if (!type.IsGenericType)
                return name;
            name = name.Remove (name.IndexOf ('`'));
            var typeArguments = "{" + string.Join (",", type.GetGenericArguments ().Select (x => TypeName (x)).ToArray ()) + "}";
            return name + typeArguments;
        }
    }
}
