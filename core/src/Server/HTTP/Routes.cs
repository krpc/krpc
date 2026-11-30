using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KRPC.Service.Scanner;
using KRPC.Utils;

namespace KRPC.Server.HTTP
{
    /// <summary>
    /// The path of each procedure, built from the service definitions.
    /// </summary>
    sealed class Routes
    {
        // The routes by path and then by method
        readonly Dictionary<string, Dictionary<string, Route>> routes = new Dictionary<string, Dictionary<string, Route>> ();

        public Routes (Schema.KRPC.Services services)
        {
            All = new List<Route> ();
            foreach (var service in services.Services_) {
                foreach (var procedure in service.Procedures) {
                    var signature = Service.Services.Instance.Signatures [service.Name].Procedures [procedure.Name];
                    var route = Create (service.Name, procedure, signature);
                    if (route == null)
                        continue;
                    Dictionary<string, Route> methods;
                    if (!routes.TryGetValue (route.Path, out methods)) {
                        methods = new Dictionary<string, Route> ();
                        routes [route.Path] = methods;
                    }
                    if (methods.ContainsKey (route.Method)) {
                        Logger.WriteLine ("HTTP: " + service.Name + "." + procedure.Name + " has the same path as " +
                            service.Name + "." + methods [route.Method].Procedure.Name + ", " + route.Path, Logger.Severity.Warning);
                        continue;
                    }
                    methods [route.Method] = route;
                    All.Add (route);
                }
            }
        }

        /// <summary>
        /// Every route, in the order of the services and their procedures.
        /// </summary>
        public IList<Route> All { get; private set; }

        /// <summary>
        /// A name in kebab case, the words of its snake case joined by '-'.
        /// </summary>
        public static string KebabCase (string name)
        {
            return Naming.SnakeCase (name).Replace ('_', '-');
        }

        static Route Create (string service, Schema.KRPC.Procedure procedure, ProcedureSignature signature)
        {
            if (procedure.Internal)
                return null;
            if (ReturnsValue (procedure) && !Codec.Supported (procedure.ReturnType))
                return null;
            if (procedure.Parameters.Any (x => !Codec.Supported (x.Type)))
                return null;

            var kind = signature.Kind;
            var getter = kind == ProcedureKind.Getter;
            var setter = kind == ProcedureKind.Setter;
            var instance = signature.ClassName != null && kind != ProcedureKind.StaticMethod;
            var path = "/" + KebabCase (service) + "/";
            if (signature.ClassName != null)
                path += KebabCase (signature.ClassName) + (instance ? "/{id}/" : "/");
            path += KebabCase (signature.MemberName);
            var route = new Route (service, procedure, getter ? "GET" : setter ? "PUT" : "POST", path, instance, setter);

            for (int i = instance ? 1 : 0; i < procedure.Parameters.Count; i++)
                route.Parameters [setter ? "value" : Naming.SnakeCase (procedure.Parameters [i].Name)] = i;
            return route;
        }

        /// <summary>
        /// Whether the procedure returns a value.
        /// </summary>
        public static bool ReturnsValue (Schema.KRPC.Procedure procedure)
        {
            return procedure.ReturnType != null && procedure.ReturnType.Code != Schema.KRPC.Type.Types.TypeCode.None;
        }

        /// <summary>
        /// A JSON object from alternating keys and values.
        /// </summary>
        public static List<KeyValuePair<string, object>> Entries (params object[] entries)
        {
            var result = new List<KeyValuePair<string, object>> ();
            for (int i = 0; i < entries.Length; i += 2)
                result.Add (new KeyValuePair<string, object> ((string)entries [i], entries [i + 1]));
            return result;
        }

        /// <summary>
        /// The methods a path takes, joined by ", ". Throws a <see cref="RequestException"/>
        /// if no procedure has the path.
        /// </summary>
        public string Methods (string path)
        {
            ulong id;
            return Methods (Lookup (path, out id));
        }

        static string Methods (Dictionary<string, Route> methods)
        {
            return string.Join (", ", methods.Keys.OrderBy (x => x, StringComparer.Ordinal));
        }

        /// <summary>
        /// The route for a request. A class member's path holds the object identifier, which
        /// is returned in <paramref name="id"/>. Throws a <see cref="RequestException"/> if
        /// no procedure has the path, or none takes the method.
        /// </summary>
        public Route Find (string method, string path, out ulong id)
        {
            var methods = Lookup (path, out id);
            Route route;
            if (!methods.TryGetValue (method, out route)) {
                var allowed = Methods (methods);
                throw new RequestException (405, path + " takes " + allowed) { Allow = allowed };
            }
            return route;
        }

        // The routes of a path, by method
        Dictionary<string, Route> Lookup (string path, out ulong id)
        {
            id = 0;
            var segments = path.Split ('/');
            // The path starts with '/', so a class member is "", service, class, id, member
            if (segments.Length == 5) {
                if (!ulong.TryParse (segments [3], NumberStyles.None, CultureInfo.InvariantCulture, out id))
                    throw new RequestException (404, "No procedure has the path " + path);
                segments [3] = "{id}";
            }
            Dictionary<string, Route> methods;
            if (!routes.TryGetValue (string.Join ("/", segments), out methods))
                throw new RequestException (404, "No procedure has the path " + path);
            return methods;
        }
    }
}
