using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using KRPC.Server;
using KRPC.Server.TCP;

namespace KRPC.KSA
{
    /// <summary>
    /// gRPC over HTTP/2, served by ASP.NET Core from the grpc folder of the mod.
    /// </summary>
    sealed class GrpcProtocol : PortProtocol
    {
        /// <summary>
        /// The id of the protocol, as the settings file names it.
        /// </summary>
        public const string ProtocolId = "gRPC";

        readonly string modDirectory;
        GrpcLoadContext context;

        /// <summary>
        /// The protocol, on port 50002 by default, loading ASP.NET Core from the given mod folder.
        /// </summary>
        public GrpcProtocol (string directory) : base ("grpc_", 50002)
        {
            modDirectory = directory;
        }

        public override string Id {
            get { return ProtocolId; }
        }

        public override string DisplayName {
            get { return "gRPC"; }
        }

        public override string Name {
            get { return "gRPC Server"; }
        }

        /// <summary>
        /// Create a gRPC server. ASP.NET Core loads with the first server. Throws an exception if
        /// the platform has no ASP.NET Core build in the mod.
        /// </summary>
        public override IMessageServer Create (IDictionary<string, string> settings)
        {
            context ??= new GrpcLoadContext (
                Path.Combine (modDirectory, "grpc"), AssemblyLoadContext.GetLoadContext (typeof (GrpcProtocol).Assembly));
            var type = context.LoadFromAssemblyName (new AssemblyName ("KRPC.KSA.Grpc")).GetType ("KRPC.KSA.Grpc.GrpcServer");
            return (IMessageServer)type.GetMethod ("Create").Invoke (
                null, BindingFlags.DoNotWrapExceptions, null,
                new object [] { Address (settings), Port (settings) }, CultureInfo.InvariantCulture);
        }
    }
}
