using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A service, with its procedures, properties, classes, enumerations, structures and
    /// exceptions.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct ServiceInfo
    {
        internal ServiceInfo (ServiceSignature service) : this ()
        {
            Name = service.Name;
            Id = service.Id;
            var members = service.Procedures.Values.ToLookup (x => x.ClassName ?? string.Empty);
            IList<ProcedureInfo> procedures, staticMethods;
            IList<PropertyInfo> properties;
            GroupMembers (members [string.Empty], out procedures, out staticMethods, out properties);
            Procedures = procedures;
            Properties = properties;
            Classes = service.Classes.Values.OrderBy (x => x.Name, StringComparer.Ordinal)
                .Select (x => new ClassInfo (x, members [x.Name])).ToList ();
            Enumerations = service.Enumerations.Values.OrderBy (x => x.Name, StringComparer.Ordinal)
                .Select (x => new EnumerationInfo (x)).ToList ();
            Structs = service.Structs.Values.OrderBy (x => x.Name, StringComparer.Ordinal)
                .Select (x => new StructInfo (x)).ToList ();
            Exceptions = service.Exceptions.Values.OrderBy (x => x.Name, StringComparer.Ordinal)
                .Select (x => new ExceptionInfo (x)).ToList ();
            Documentation = service.Documentation;
            Deprecated = service.Deprecated;
            DeprecatedReason = service.DeprecatedReason;
        }

        /// <summary>
        /// The methods, static methods and properties among the procedures of a service or a
        /// class, each sorted by name. A getter and a setter make one property.
        /// </summary>
        internal static void GroupMembers (
            IEnumerable<ProcedureSignature> procedures, out IList<ProcedureInfo> methods,
            out IList<ProcedureInfo> staticMethods, out IList<PropertyInfo> properties)
        {
            var sorted = procedures.OrderBy (x => x.MemberName, StringComparer.Ordinal).ToList ();
            methods = sorted.Where (x => x.Kind == ProcedureKind.Method)
                .Select (x => new ProcedureInfo (x)).ToList ();
            staticMethods = sorted.Where (x => x.Kind == ProcedureKind.StaticMethod)
                .Select (x => new ProcedureInfo (x)).ToList ();
            properties = sorted.Where (x => x.Kind == ProcedureKind.Getter || x.Kind == ProcedureKind.Setter)
                .GroupBy (x => x.MemberName)
                .Select (x => new PropertyInfo (
                    x.Key,
                    x.FirstOrDefault (y => y.Kind == ProcedureKind.Getter),
                    x.FirstOrDefault (y => y.Kind == ProcedureKind.Setter)))
                .ToList ();
        }

        /// <summary>
        /// The name of the service.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The id of the service.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// The procedures of the service, internal ones included.
        /// </summary>
        [KRPCProperty]
        public IList<ProcedureInfo> Procedures { get; set; }

        /// <summary>
        /// The properties of the service.
        /// </summary>
        [KRPCProperty]
        public IList<PropertyInfo> Properties { get; set; }

        /// <summary>
        /// The classes.
        /// </summary>
        [KRPCProperty]
        public IList<ClassInfo> Classes { get; set; }

        /// <summary>
        /// The enumerations.
        /// </summary>
        [KRPCProperty]
        public IList<EnumerationInfo> Enumerations { get; set; }

        /// <summary>
        /// The structures.
        /// </summary>
        [KRPCProperty]
        public IList<StructInfo> Structs { get; set; }

        /// <summary>
        /// The exceptions.
        /// </summary>
        [KRPCProperty]
        public IList<ExceptionInfo> Exceptions { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the service is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the service is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }
    }
}
