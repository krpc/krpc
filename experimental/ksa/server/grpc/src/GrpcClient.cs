using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Grpc.Core;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;

namespace KRPC.Grpc
{
    /// <summary>
    /// A call waiting for the server core to run it.
    /// </summary>
    sealed class PendingCall : KRPC.Server.Call
    {
        readonly TaskCompletionSource<byte[]> result =
            new TaskCompletionSource<byte[]> (TaskCreationOptions.RunContinuationsAsynchronously);
        readonly GrpcClient client;
        readonly ProcedureSignature procedure;
        readonly byte[] message;

        public PendingCall (GrpcClient client, ProcedureSignature procedure, byte[] message) : base (Stopwatch.GetTimestamp ())
        {
            this.client = client;
            this.procedure = procedure;
            this.message = message;
        }

        public Task<byte[]> Result {
            get { return result.Task; }
        }

        public override Request Decode ()
        {
            var request = ProtoCodec.DecodeRequest (procedure, message);
            client.GrpcStream.AddRead (message.Length);
            return request;
        }

        public override void Complete (Response response)
        {
            try {
                Error error = null;
                if (response.HasError)
                    error = response.Error;
                else if (response.Results [0].HasError)
                    error = response.Results [0].Error;
                if (error != null) {
                    result.TrySetException (ErrorException (error));
                    return;
                }
                var encoded = ProtoCodec.EncodeResponse (procedure, response.Results [0].Value);
                client.GrpcStream.AddWritten (encoded.Length);
                result.TrySetResult (encoded);
            } catch (System.Exception e) {
                Fail (StatusCode.Internal, "Failed to encode the response: " + e.Message);
            }
        }

        static RpcException ErrorException (Error error)
        {
            StatusCode code;
            switch (error.Category) {
            case ErrorCategory.InvalidArgument:
                code = StatusCode.InvalidArgument;
                break;
            case ErrorCategory.FailedPrecondition:
                code = StatusCode.FailedPrecondition;
                break;
            case ErrorCategory.NotFound:
                code = StatusCode.NotFound;
                break;
            default:
                code = StatusCode.Unknown;
                break;
            }
            var trailers = new Metadata ();
            if (!string.IsNullOrEmpty (error.Service))
                trailers.Add ("krpc-error-service", error.Service);
            if (!string.IsNullOrEmpty (error.Exception))
                trailers.Add ("krpc-error-name", error.Exception);
            if (!string.IsNullOrEmpty (error.StackTrace))
                trailers.Add ("krpc-error-stack-trace-bin", Encoding.UTF8.GetBytes (error.StackTrace));
            return new RpcException (new global::Grpc.Core.Status (code, error.Description), trailers);
        }

        public override void Abort ()
        {
            if (client.Denied)
                Fail (StatusCode.PermissionDenied, "The server denied the connection");
            else
                Fail (StatusCode.Unavailable, "The client disconnected");
        }

        void Fail (StatusCode code, string text)
        {
            result.TrySetException (new RpcException (new global::Grpc.Core.Status (code, text), new Metadata ()));
        }
    }

    /// <summary>
    /// The client for one HTTP/2 connection.
    /// </summary>
    sealed class GrpcClient : IClient<IMessageStream>
    {
        enum State { Pending, Allowed, Denied, Closed }

        volatile State state = State.Pending;
        readonly GrpcServer server;
        readonly GrpcStream stream;

        public GrpcClient (string name, string address, GrpcServer server)
        {
            Name = name;
            Address = address;
            Guid = Guid.NewGuid ();
            this.server = server;
            stream = new GrpcStream (this);
        }

        public string Name { get; }

        public Guid Guid { get; }

        public string Address { get; }

        /// <summary>
        /// Whether the connection is open, while the client waits for an answer and once
        /// it is allowed.
        /// </summary>
        public bool Connected {
            get {
                var current = state;
                return current == State.Pending || current == State.Allowed;
            }
        }

        public IMessageStream Stream {
            get { return stream; }
        }

        internal GrpcStream GrpcStream {
            get { return stream; }
        }

        /// <summary>
        /// Whether the server denied the connection.
        /// </summary>
        public bool Denied {
            get { return state == State.Denied; }
        }

        public void Allow ()
        {
            state = State.Allowed;
        }

        public void Deny ()
        {
            state = State.Denied;
            stream.End ();
        }

        /// <summary>
        /// Mark the connection as gone. Called from a Kestrel thread; <see cref="End"/>
        /// follows on the game thread.
        /// </summary>
        public void Disconnect ()
        {
            if (state != State.Denied)
                state = State.Closed;
        }

        /// <summary>
        /// End the session, from the server window or the server core. The server removes the
        /// client on its next update.
        /// </summary>
        public void Close ()
        {
            server.Remove (this);
        }

        /// <summary>
        /// Fail the client's calls, and any it makes later.
        /// </summary>
        internal void End ()
        {
            Disconnect ();
            stream.End ();
        }

        public override bool Equals (object obj)
        {
            return ReferenceEquals (this, obj);
        }

        public bool Equals (IClient<IMessageStream> other)
        {
            return ReferenceEquals (this, other);
        }

        public override int GetHashCode ()
        {
            return Guid.GetHashCode ();
        }
    }

    /// <summary>
    /// The calls of a client, with the bytes they read and wrote.
    /// </summary>
    sealed class GrpcStream : CallQueue
    {
        readonly GrpcClient client;

        public GrpcStream (GrpcClient client)
        {
            this.client = client;
        }

        public ulong BytesRead { get; private set; }

        public ulong BytesWritten { get; private set; }

        public void AddRead (int bytes)
        {
            BytesRead += (ulong)bytes;
        }

        public void AddWritten (int bytes)
        {
            BytesWritten += (ulong)bytes;
        }

        public void ClearStats ()
        {
            BytesRead = 0;
            BytesWritten = 0;
        }

        public override void Close ()
        {
            client.Close ();
        }

        public override void Disconnect (DisconnectReason reason, string message)
        {
            client.Close ();
        }
    }
}
