using System;

namespace KRPC.Client.Attributes
{
    /// <summary>
    /// Attribute attached to a class that a service defines. It names the class, and holds the
    /// ids the server names the class of an object by.
    /// </summary>
    [AttributeUsage (AttributeTargets.Class)]
    public sealed class KRPCClassAttribute : Attribute
    {
        /// <summary>
        /// Create the attribute for the class of the given name and ids.
        /// </summary>
        public KRPCClassAttribute (string service, string name, uint serviceId, uint classId)
        {
            Service = service;
            Name = name;
            ServiceId = serviceId;
            ClassId = classId;
        }

        /// <summary>
        /// The name of the service that defines the class.
        /// </summary>
        public string Service { get; private set; }

        /// <summary>
        /// The name of the class.
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// The id of the service that defines the class.
        /// </summary>
        public uint ServiceId { get; private set; }

        /// <summary>
        /// The id of the class within its service.
        /// </summary>
        public uint ClassId { get; private set; }
    }
}
