using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KRPC.Server.HttpProtocol;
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
                AddMembers (service, null, service.ServiceProcedures, service.Properties);
                foreach (var cls in service.Classes) {
                    AddMembers (service, cls, cls.Methods, cls.Properties);
                    foreach (var method in cls.StaticMethods)
                        Add (service.Name, cls.Name, ProcedureKind.StaticMethod, method.Name, Call (method, null));
                }
            }
        }

        // The routes of the methods and properties of a service, or of one of its classes
        void AddMembers (Schema.KRPC.Service service, Schema.KRPC.Class cls,
                         IEnumerable<Schema.KRPC.Procedure> methods, IEnumerable<Schema.KRPC.Property> properties)
        {
            Schema.KRPC.Parameter instance = null;
            string className = null;
            if (cls != null) {
                className = cls.Name;
                instance = new Schema.KRPC.Parameter {
                    Name = "this",
                    Type = new Schema.KRPC.Type {
                        Code = Schema.KRPC.Type.Types.TypeCode.Class,
                        Service = service.Name,
                        Name = cls.Name,
                        ServiceId = service.Id,
                        Id = cls.Id
                    }
                };
            }
            foreach (var method in methods)
                Add (service.Name, className, ProcedureKind.Method, method.Name, Call (method, instance));
            foreach (var property in properties) {
                if (property.Getter != null) {
                    var getter = Accessor (property, property.Getter, instance);
                    getter.ReturnType = property.Type;
                    Add (service.Name, className, ProcedureKind.Getter, property.Name, getter);
                }
                if (property.Setter != null) {
                    var setter = Accessor (property, property.Setter, instance);
                    setter.Parameters.Add (new Schema.KRPC.Parameter { Name = "value", Type = property.Type });
                    Add (service.Name, className, ProcedureKind.Setter, property.Name, setter);
                }
            }
        }

        // A method as a call names it, with the instance as its first parameter
        static Schema.KRPC.Procedure Call (Schema.KRPC.Procedure method, Schema.KRPC.Parameter instance)
        {
            var result = method.Clone ();
            result.Name = method.Procedure_;
            if (instance != null)
                result.Parameters.Insert (0, instance);
            return result;
        }

        // A property accessor as a call names it, with the instance as its first parameter
        static Schema.KRPC.Procedure Accessor (
            Schema.KRPC.Property property, Schema.KRPC.Accessor accessor, Schema.KRPC.Parameter instance)
        {
            var result = new Schema.KRPC.Procedure {
                Name = accessor.Procedure,
                Procedure_ = accessor.Procedure,
                Id = accessor.Id,
                Documentation = property.Documentation,
                Deprecated = accessor.Deprecated
            };
            if (instance != null)
                result.Parameters.Add (instance);
            return result;
        }

        void Add (string service, string className, ProcedureKind kind, string member, Schema.KRPC.Procedure procedure)
        {
            var route = Create (service, className, kind, member, procedure);
            if (route == null)
                return;
            var methods = routes.GetOrAdd (route.Path, x => new Dictionary<string, Route> ());
            if (methods.ContainsKey (route.Method)) {
                Logger.WriteLine ("HTTP: " + service + "." + procedure.Name + " has the same path as " +
                    service + "." + methods [route.Method].Procedure.Name + ", " + route.Path, Logger.Severity.Warning);
                return;
            }
            methods [route.Method] = route;
            All.Add (route);
        }

        /// <summary>
        /// Every route, in the order of the services and their members.
        /// </summary>
        public IList<Route> All { get; private set; }

        /// <summary>
        /// A name in kebab case, the words of its snake case joined by '-'.
        /// </summary>
        public static string KebabCase (string name)
        {
            return Naming.SnakeCase (name).Replace ('_', '-');
        }

        static Route Create (string service, string className, ProcedureKind kind, string member, Schema.KRPC.Procedure procedure)
        {
            if (procedure.Internal)
                return null;
            if (ReturnsValue (procedure) && !Codec.Supported (procedure.ReturnType))
                return null;
            if (procedure.Parameters.Any (x => !Codec.Supported (x.Type)))
                return null;

            var getter = kind == ProcedureKind.Getter;
            var setter = kind == ProcedureKind.Setter;
            var instance = className != null && kind != ProcedureKind.StaticMethod;
            var path = "/" + KebabCase (service) + "/";
            if (className != null)
                path += KebabCase (className) + (instance ? "/{id}/" : "/");
            path += KebabCase (member);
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
                throw new RequestException (405, path + " takes " + allowed) {
                    Headers = { new KeyValuePair<string, string> ("Allow", allowed) }
                };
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
