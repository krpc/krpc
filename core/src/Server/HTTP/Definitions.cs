using System.Collections.Generic;
using System.Linq;
using KRPC.Server.ProtocolBuffers;
using KRPC.Service;
using KRPC.Service.KRPC;

namespace KRPC.Server.HTTP
{
    /// <summary>
    /// The routes, the JSON codec and the OpenAPI document of the HTTP servers, built from the
    /// service definitions as the first HTTP server starts. The services are fixed once the
    /// game has loaded, so every HTTP server shares them for the life of the process. With the
    /// servers started as the game loads, the cost of the build lands in the load.
    /// </summary>
    sealed class Definitions
    {
        static Definitions instance;

        public static Definitions Instance {
            get {
                if (instance == null)
                    instance = new Definitions ();
                return instance;
            }
        }

        Definitions ()
        {
            var services = MessageExtensions.ServicesMessage (Service.Services.Instance.Signatures.Values);
            Routes = new Routes (services);
            Codec = new Codec (services);
            OpenApi = HTTP.OpenApi.Document (services, Routes.All, Core.Instance.Version);
        }

        public Routes Routes { get; private set; }

        public Codec Codec { get; private set; }

        /// <summary>
        /// The OpenAPI document, as JSON.
        /// </summary>
        public string OpenApi { get; private set; }

        /// <summary>
        /// The definitions of a service as JSON, the value of the reply of
        /// <c>GET /krpc/services</c> with that service alone. Builds a codec of its own, so needs no server.
        /// </summary>
        public static string ServicesJson (string service)
        {
            var message = MessageExtensions.ServicesMessage (Service.Services.Instance.Signatures.Values);
            var spec = TypeSpec.Create (typeof (IList<ServiceInfo>));
            var value = new List<ServiceInfo> { new ServiceInfo (Service.Services.Instance.Signatures [service]) };
            return Json.Write (new Codec (message).Decode (Encoder.Encode (value, spec), spec.ToProtobufMessage ()));
        }
    }
}
