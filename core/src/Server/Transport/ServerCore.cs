using System;
using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Scanner;

namespace KRPC.Server.Transport
{
    /// <summary>
    /// The parts of the server core a transport built outside <c>KRPC.Core</c> uses: the
    /// procedures, the structures and the object store. A transport queues its calls on a
    /// <see cref="CallQueue"/>.
    /// </summary>
    /// <remarks>
    /// A breaking change to this API is a major change of the version of <c>KRPC.Core</c>.
    /// </remarks>
    public static class ServerCore
    {
        /// <summary>
        /// The services, with their procedures and types. The server core dispatches calls
        /// from the same signatures, so a transport only reads them.
        /// </summary>
        public static IEnumerable<ServiceSignature> Services {
            get { return KRPC.Service.Services.Instance.Signatures.Values; }
        }

        /// <summary>
        /// The structure with the given type, or null if no service has one.
        /// </summary>
        public static StructSignature Struct (Type type)
        {
            StructSignature result;
            return KRPC.Service.Services.Instance.StructsByType.TryGetValue (type, out result) ? result : null;
        }

        /// <summary>
        /// The id of an object, adding it to the object store. Call it on the game thread.
        /// </summary>
        public static ulong AddObject (object instance)
        {
            return ObjectStore.Instance.AddInstance (instance);
        }

        /// <summary>
        /// The object with the given id. Call it on the game thread. Throws an exception if
        /// the id names no object.
        /// </summary>
        public static object GetObject (ulong id)
        {
            return ObjectStore.Instance.GetInstance (id);
        }

        /// <summary>
        /// Wake the server's update, as for a call or a client that ended. Call it from any
        /// thread.
        /// </summary>
        public static void Wake ()
        {
            Arrivals.Set ();
        }
    }
}
