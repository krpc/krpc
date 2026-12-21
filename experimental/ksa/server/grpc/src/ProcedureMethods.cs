using System;
using System.Threading.Tasks;
using Grpc.AspNetCore.Server.Model;
using Grpc.Core;
using KRPC.Server.Transport;
using KRPC.Service.Scanner;
using KRPC.Utils;

namespace KRPC.Grpc
{
    /// <summary>
    /// Registers a unary gRPC method for each procedure of the services, named
    /// <c>krpc.(service in lower case).(service)/(procedure)</c>. The methods take and return
    /// the message bytes, which <see cref="ProtoCodec"/> encodes, so no generated code is
    /// needed on the server.
    /// </summary>
    sealed class ProcedureMethods : IServiceMethodProvider<ProcedureMethods.Service>
    {
        /// <summary>
        /// The service type the methods are registered against. It holds no state.
        /// </summary>
        public sealed class Service
        {
        }

        static readonly Marshaller<byte[]> bytes = Marshallers.Create (x => x, x => x);

        readonly GrpcServer server;

        public ProcedureMethods (GrpcServer server)
        {
            this.server = server;
        }

        /// <summary>
        /// The number of methods registered.
        /// </summary>
        public int Count { get; private set; }

        public void OnServiceMethodDiscovery (ServiceMethodProviderContext<Service> context)
        {
            Count = 0;
            foreach (var service in ServerCore.Services) {
                // The KRPC service's streams, events and expressions have no unary form
                if (service.Name == "KRPC")
                    continue;
                var package = "krpc." + service.Name.ToLowerInvariant () + ".";
                foreach (var procedure in service.Procedures.Values) {
                    if (!ProtoCodec.IsSupported (procedure, out var reason)) {
                        Logger.WriteLine (
                            "gRPC server: skipping " + procedure.FullyQualifiedName + ", " + reason,
                            Logger.Severity.Warning);
                        continue;
                    }
                    var (holder, name) = GrpcName (service.Name, procedure);
                    var method = new Method<byte[], byte[]> (MethodType.Unary, package + holder + "Service", name, bytes, bytes);
                    var signature = procedure;
                    context.AddUnaryMethod (method, Array.Empty<object> (),
                        (instance, request, call) => Invoke (signature, request, call));
                    Count++;
                }
            }
        }

        /// <summary>
        /// The class or service whose gRPC service holds a procedure, and the procedure's method
        /// name, as protogen.py names them. C_get_Name is CService.GetName, C_static_Create is
        /// CService.Create and get_UT is the service's GetUT.
        /// </summary>
        static (string Holder, string Name) GrpcName (string service, ProcedureSignature procedure)
        {
            var holder = procedure.ClassName ?? service;
            switch (procedure.Kind) {
            case ProcedureKind.Getter:
                return (holder, "Get" + procedure.MemberName);
            case ProcedureKind.Setter:
                return (holder, "Set" + procedure.MemberName);
            default:
                return (holder, procedure.MemberName);
            }
        }

        Task<byte[]> Invoke (ProcedureSignature procedure, byte[] request, ServerCallContext context)
        {
            var name = context.RequestHeaders.GetValue ("krpc-client-name") ?? string.Empty;
            var client = server.GetClient (context.GetHttpContext ().Connection.Id, name, context.Peer);
            var call = new PendingCall (client, procedure, request);
            client.GrpcStream.Enqueue (call);
            // The client may have connected after the server ended the others
            if (server.Stopping)
                call.Abort ();
            // Note: the call runs to completion in game even when the client cancels it or its
            // deadline passes, and the response is dropped
            return call.Result;
        }
    }
}
