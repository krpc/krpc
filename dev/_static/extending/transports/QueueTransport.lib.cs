using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using KRPC.Server;
using KRPC.Server.Transport;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;

namespace QueueTransportExample
{
    // A call queued by another thread of the game process
    sealed class QueuedCall : Call
    {
        readonly ProcedureSignature procedure;
        readonly object[] arguments;
        readonly TaskCompletionSource<ProcedureResult> result =
            new TaskCompletionSource<ProcedureResult> ();

        public QueuedCall (ProcedureSignature procedure, object[] arguments)
            : base (Stopwatch.GetTimestamp ())
        {
            this.procedure = procedure;
            this.arguments = arguments;
        }

        public Task<ProcedureResult> Result {
            get { return result.Task; }
        }

        // Runs on the game thread
        public override Request Decode ()
        {
            var call = new ProcedureCall (procedure);
            for (var i = 0; i < arguments.Length; i++)
                call.Arguments.Add (new Argument ((uint)i, arguments [i]));
            var request = new Request ();
            request.Calls.Add (call);
            return request;
        }

        public override void Complete (Response response)
        {
            if (response.HasError)
                result.TrySetResult (
                    new ProcedureResult { Error = response.Error });
            else
                result.TrySetResult (response.Results [0]);
        }

        public override void Abort ()
        {
            result.TrySetCanceled ();
        }
    }

    sealed class QueueStream : CallQueue
    {
        readonly QueueClient client;

        public QueueStream (QueueClient client)
        {
            this.client = client;
        }

        public override void Disconnect (DisconnectReason reason, string message)
        {
            client.Close ();
        }

        public override void Close ()
        {
            client.Close ();
        }
    }

    sealed class QueueClient : IClient<IMessageStream>
    {
        readonly QueueStream stream;

        public QueueClient ()
        {
            Guid = Guid.NewGuid ();
            stream = new QueueStream (this);
        }

        public string Name {
            get { return "Queue"; }
        }

        public Guid Guid { get; private set; }

        public string Address {
            get { return "in process"; }
        }

        public bool Connected { get; set; }

        public QueueStream Calls {
            get { return stream; }
        }

        IMessageStream IClient<IMessageStream>.Stream {
            get { return stream; }
        }

        public void Close ()
        {
            Connected = false;
            stream.End ();
        }

        public bool Equals (IClient<IMessageStream> other)
        {
            return ReferenceEquals (this, other);
        }
    }

    // A server with one client, whose calls come from other threads of the game
    // process. A client that is denied, or that the server core ends, stays closed
    // until the server restarts
    public sealed class QueueServer : IMessageServer
    {
        QueueClient client;
        bool requested;
        bool connected;

        public event EventHandler OnStarted;
        public event EventHandler OnStopped;
        public event EventHandler<ClientRequestingConnectionEventArgs<IMessageStream>>
            OnClientRequestingConnection;
        public event EventHandler<ClientConnectedEventArgs<IMessageStream>>
            OnClientConnected;
        public event EventHandler<ClientDisconnectedEventArgs<IMessageStream>>
            OnClientDisconnected;

        // Queue a call. Called from any thread
        public Task<ProcedureResult> Call (
            string service, string procedure, params object[] arguments)
        {
            var signature = ServerCore.Services
                .First (x => x.Name == service).Procedures [procedure];
            var call = new QueuedCall (signature, arguments);
            var current = client;
            if (current == null)
                call.Abort ();
            else
                current.Calls.Enqueue (call);
            return call.Result;
        }

        public void Start ()
        {
            client = new QueueClient ();
            requested = false;
            connected = false;
            if (OnStarted != null)
                OnStarted (this, EventArgs.Empty);
        }

        public void Stop ()
        {
            var current = client;
            client = null;
            if (current != null) {
                current.Close ();
                Disconnected (current);
            }
            if (OnStopped != null)
                OnStopped (this, EventArgs.Empty);
        }

        void Disconnected (QueueClient current)
        {
            if (!connected)
                return;
            connected = false;
            if (OnClientDisconnected != null)
                OnClientDisconnected (this,
                    new ClientDisconnectedEventArgs<IMessageStream> (current));
        }

        // Runs on the game thread. The server core approves the client, as it would a
        // client that connects over the network
        public void Update ()
        {
            if (client == null)
                return;
            if (!client.Connected)
                Disconnected (client);
            if (requested)
                return;
            var args =
                new ClientRequestingConnectionEventArgs<IMessageStream> (client);
            if (OnClientRequestingConnection != null)
                OnClientRequestingConnection (this, args);
            if (args.Request.ShouldAllow) {
                requested = true;
                connected = true;
                client.Connected = true;
                if (OnClientConnected != null)
                    OnClientConnected (this,
                        new ClientConnectedEventArgs<IMessageStream> (client));
            } else if (args.Request.ShouldDeny) {
                requested = true;
                client.Close ();
            }
        }

        public void Flush ()
        {
        }

        public string Address {
            get { return "in process"; }
        }

        public string Info {
            get { return string.Empty; }
        }

        public bool Running {
            get { return client != null; }
        }

        public ulong BytesRead {
            get { return 0; }
        }

        public ulong BytesWritten {
            get { return 0; }
        }

        public void ClearStats ()
        {
        }

        public IEnumerable<IClient<IMessageStream>> Clients {
            get {
                var current = client;
                return current != null && current.Connected
                    ? new IClient<IMessageStream>[] { current }
                    : new IClient<IMessageStream>[0];
            }
        }
    }

    [KRPCProtocol]
    public sealed class QueueProtocol : ProtocolDescriptor
    {
        readonly IList<Setting> settings = new List<Setting> ();

        public override string Id {
            get { return "QueueExample"; }
        }

        public override string DisplayName {
            get { return "In-process queue"; }
        }

        public override string Name {
            get { return "Queue Server"; }
        }

        public override IList<Setting> Settings {
            get { return settings; }
        }

        public override IMessageServer Create (
            IDictionary<string, string> values)
        {
            return new QueueServer ();
        }
    }
}
