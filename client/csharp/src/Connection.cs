using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using Google.Protobuf;
using KRPC.Client.Attributes;
using KRPC.Schema.KRPC;

namespace KRPC.Client
{
    /// <summary>
    /// A connection to the kRPC server. All interaction with kRPC is performed via an instance of this class.
    /// </summary>
    public class Connection : IConnection, IDisposable
    {
        const uint PROTOCOL_VERSION = 3;

        // The wait for the server to accept a connection when none is given
        static readonly TimeSpan DefaultHandshakeTimeout = TimeSpan.FromSeconds (5);

        readonly Session session;

        internal Session Session {
            get { return session; }
        }

        // Building the KRPC.Type object that names a type costs a round trip. Every
        // function compiled on this connection shares the objects built for it
        readonly FunctionCompiler.TypeCache expressionRemoteTypes = new FunctionCompiler.TypeCache ();

        // The type of the values each server side function evaluates to, by the function's
        // object id, and null for one that evaluates to no value. Introspecting a type costs a
        // round trip per property, and a function's return type does not change
        internal readonly ConcurrentDictionary<ulong, global::KRPC.Schema.KRPC.Type> functionReturnTypes =
            new ConcurrentDictionary<ulong, global::KRPC.Schema.KRPC.Type> ();

        // The types of each server side function's parameters, likewise
        readonly ConcurrentDictionary<ulong, IList<global::KRPC.Schema.KRPC.Type>> functionParameterTypes =
            new ConcurrentDictionary<ulong, IList<global::KRPC.Schema.KRPC.Type>> ();

        internal StreamManager StreamManager {
            get;
            private set;
        }

        /// <summary>
        /// Connect to a kRPC server over TCP/IP.
        /// </summary>
        /// <param name="name">A name for the client, up to 32 bytes of UTF-8 encoded text.</param>
        /// <param name="address">The address of the server, the loopback address if null.</param>
        /// <param name="port">The port of the server.</param>
        /// <param name="timeout">How long to wait for a connection. Null or
        /// <see cref="Timeout.InfiniteTimeSpan"/> waits for as long as the operating system
        /// does.</param>
        /// <param name="handshakeTimeout">How long to wait for the server to accept the
        /// connection, 5 seconds if null, or indefinitely if
        /// <see cref="Timeout.InfiniteTimeSpan"/>, such as for a server that asks the player to
        /// approve each connection.</param>
        /// <param name="stallTimeout">How long a message from the server may go without a new byte
        /// once it has started to arrive, 30 seconds if null, or indefinitely if
        /// <see cref="Timeout.InfiniteTimeSpan"/>.</param>
        public Connection (string name = "", IPAddress address = null, int port = 50000,
                           TimeSpan? timeout = null, TimeSpan? handshakeTimeout = null,
                           TimeSpan? stallTimeout = null)
            : this (name, Connect (address ?? IPAddress.Loopback, port, timeout, handshakeTimeout, stallTimeout),
                    handshakeTimeout, stallTimeout)
        {
        }

        /// <summary>
        /// Connect to a kRPC server on the same machine, over a unix domain socket named by the
        /// given path rather than over TCP. An empty path stands for the one the server uses
        /// unless it was configured with another. The connection behaves identically once
        /// established. Unix domain sockets are available on Linux, macOS, and Windows 10 1803
        /// and later. See the constructor for the handshake and stall timeouts.
        /// </summary>
        public static Connection ConnectLocal (string name = "", string path = "", TimeSpan? handshakeTimeout = null,
                                               TimeSpan? stallTimeout = null)
        {
            CheckTimeout (handshakeTimeout, nameof (handshakeTimeout));
            CheckTimeout (stallTimeout, nameof (stallTimeout));
            return new Connection (name, ConnectToPath (PathOrDefault (path)), handshakeTimeout, stallTimeout);
        }

        /// <summary>
        /// The path to connect to: the one asked for, or the server's default where none was.
        /// </summary>
        static string PathOrDefault (string path)
        {
            return string.IsNullOrEmpty (path) ? DefaultPath () : path;
        }

        /// <summary>
        /// Throw ArgumentOutOfRangeException for a timeout that is neither null, positive nor
        /// infinite.
        /// </summary>
        static void CheckTimeout (TimeSpan? timeout, string name)
        {
            if (timeout.HasValue && timeout.Value <= TimeSpan.Zero && timeout.Value != Timeout.InfiniteTimeSpan)
                throw new ArgumentOutOfRangeException (name, timeout.Value, "The timeout must be positive or infinite");
        }

        static Transport Connect (IPAddress address, int port, TimeSpan? timeout,
                                  TimeSpan? handshakeTimeout, TimeSpan? stallTimeout)
        {
            CheckTimeout (timeout, nameof (timeout));
            CheckTimeout (handshakeTimeout, nameof (handshakeTimeout));
            CheckTimeout (stallTimeout, nameof (stallTimeout));
            try {
                return new TCPIPTransport (address, port, timeout ?? Timeout.InfiniteTimeSpan);
            } catch (SocketException exn) {
                throw new ConnectionException ("Failed to connect to the server: " + exn.Message, exn);
            }
        }

        static Transport ConnectToPath (string path)
        {
            try {
                return new LocalTransport (path);
            } catch (SocketException exn) {
                throw new ConnectionException ("Failed to connect to the server: " + exn.Message, exn);
            }
        }

        /// <summary>
        /// The default socket path, matching the one the server uses unless it was configured
        /// with another. The fallback names a fixed directory rather than asking for the
        /// temporary one, which TMPDIR moves for the client and not the server.
        /// </summary>
        static string DefaultPath ()
        {
            var windows = Environment.OSVersion.Platform == PlatformID.Win32NT;
            var directory = Environment.GetEnvironmentVariable (
                windows ? "LOCALAPPDATA" : "XDG_RUNTIME_DIR");
            if (!string.IsNullOrEmpty (directory))
                return System.IO.Path.Combine (directory, "krpc.sock");
            var temporary = windows ? System.IO.Path.GetTempPath () : "/tmp";
            return System.IO.Path.Combine (temporary, "krpc-" + Environment.UserName + ".sock");
        }

        /// <summary>
        /// Perform the connection handshake over an already opened transport. The handshake is
        /// the same whatever carries it.
        /// </summary>
        Connection (string name, Transport transport, TimeSpan? handshakeTimeout, TimeSpan? stallTimeout)
        {
            var stall = stallTimeout ?? Session.DefaultStallTimeout;
            try {
                Handshake (name, transport, handshakeTimeout ?? DefaultHandshakeTimeout);
            } catch (System.Exception) {
                transport.Close ();
                throw;
            }
            session = new Session (transport, RemoveStreamRequest, stall);
            StreamManager = new StreamManager (this, session.Dispatch);
            session.Start (StreamManager);
            Services.KRPC.Service.AddExceptionTypes (this);
        }

        /// <summary>
        /// Send the connection request, and check the server's response to it.
        /// </summary>
        static void Handshake (string name, Transport transport, TimeSpan timeout)
        {
            Message message;
            try {
                transport.Send (new Message {
                    ConnectionRequest = new ConnectionRequest { ClientName = name ?? string.Empty, ProtocolVersion = PROTOCOL_VERSION }
                });
                // The stall timeout applies from the next message
                transport.Read (timeout, Timeout.InfiniteTimeSpan);
                message = Message.Parser.ParseFrom (transport.Buffer, transport.Offset, transport.Size);
            } catch (TimeoutException exn) {
                throw new ConnectionException (
                    "The server did not answer the connection request within " +
                    timeout.TotalSeconds.ToString (CultureInfo.InvariantCulture) + " seconds", exn);
            } catch (InvalidProtocolBufferException exn) {
                throw new ConnectionException ("Failed to parse the server's response to the connection request", exn);
            } catch (System.IO.InvalidDataException exn) {
                throw new ConnectionException (
                    "Failed to read the server's response to the connection request: " + exn.Message, exn);
            } catch (System.Exception exn) when (exn is System.IO.IOException || exn is SocketException) {
                throw new ConnectionException ("Connection failed: " + exn.Message, exn);
            }
            if (message.ContentCase == Message.ContentOneofCase.Disconnect)
                throw Session.Disconnected (message.Disconnect);
            if (message.ContentCase != Message.ContentOneofCase.ConnectionResponse)
                throw new ConnectionException (
                    "Expected a response to the connection request, got " +
                    (message.ContentCase == Message.ContentOneofCase.None
                     ? "a message of an unknown kind" : message.ContentCase.ToString ()));
            var response = message.ConnectionResponse;
            if (response.Status != ConnectionResponse.Types.Status.Ok) {
                var text = "The server refused the connection (" + response.Status + ")";
                if (response.Message.Length > 0)
                    text += ": " + response.Message;
                throw new ConnectionException (text) { Status = (ConnectionStatus)response.Status };
            }
            if (response.ProtocolVersion != PROTOCOL_VERSION)
                throw new ConnectionException (
                    "The server does not support protocol version " +
                    PROTOCOL_VERSION.ToString (CultureInfo.InvariantCulture) +
                    ". Use a client from the same kRPC release as the server.");
        }

        /// <summary>
        /// A request to remove a stream on the server.
        /// </summary>
        Request RemoveStreamRequest (ulong id)
        {
            var request = new Request ();
            request.Calls.Add (GetCall ("KRPC", "RemoveStream", new [] { Encoder.Encode (id, TypeSpec.For (typeof (ulong))) }));
            return request;
        }

        /// <summary>
        /// Finalize the connection.
        /// </summary>
        ~Connection ()
        {
            Dispose (false);
        }

        bool disposed;

        /// <summary>
        /// Dispose the connection.
        /// </summary>
        public void Dispose ()
        {
            Dispose (true);
            GC.SuppressFinalize (this);
        }

        /// <summary>
        /// Dispose the connection.
        /// </summary>
        protected virtual void Dispose (bool disposing)
        {
            if (!disposed) {
                if (disposing) {
                    Session.DeferPendingInterrupt ();
                    try {
                        // The dispatcher thread stops trying to take a condition this thread can
                        // hold
                        StreamManager.RequestClose ();
                        session.Close ();
                        // Streams end before the join, so a thread waiting on one is woken
                        StreamManager.NotifyClosed (session.FailureCause);
                        // Callbacks run on the dispatcher thread, so a connection disposed from
                        // one does not join it. A callback can also wait for a condition this
                        // thread holds, so the dispatcher thread then ends once this thread
                        // releases it.
                        session.Join (!StreamManager.HoldsACondition ());
                    } finally {
                        Session.RaiseDeferredInterrupt ();
                    }
                }
                disposed = true;
            }
        }

        void CheckDisposed ()
        {
            if (disposed)
                throw new ConnectionException ("Connection closed");
        }

        /// <summary>
        /// Create a stream from a lambda expression.
        /// </summary>
        /// <remarks>
        /// A single remote procedure call with fixed arguments is streamed as that call. Any
        /// other lambda is translated as <see cref="Compile{TResult}(Expression{Func{TResult}})"/>
        /// translates it. Throws an exception if the type parameter cannot hold the lambda's
        /// value, or if the lambda cannot be compiled.
        /// </remarks>
        public Stream<TResult> AddStream<TResult> (LambdaExpression expression)
        {
            CheckDisposed ();
            if (ReferenceEquals (expression, null))
                throw new ArgumentNullException (nameof (expression));
            if (expression.Parameters.Count > 0)
                throw new CompilationException (
                    "A function that is streamed, or checked for an event, cannot take parameters");
            if (!typeof (TResult).IsAssignableFrom (expression.ReturnType))
                throw new ArgumentException (
                    "The lambda evaluates to a " + expression.ReturnType +
                    ", which is not a " + typeof (TResult));
            Expression rpc;
            // A call is streamed as that call when its arguments are fixed. An argument
            // that makes a remote call is evaluated on each update, in a function
            if (IsASingleCall (expression, out rpc) && !FunctionCompiler.HasRemoteArguments (rpc))
                return new Stream<TResult> (
                    this, GetCall (expression, out rpc),
                    ProcedureSpecs.ReturnSpec (GetRPCAttribute (rpc), rpc.Type));
            // A function cannot call the KRPC service, so a conversion of its value is made on
            // the client
            Func<object, TResult> convert;
            if (IsAConvertedKRPCCall<TResult> (expression, out rpc, out convert))
                return new Stream<TResult> (
                    this, GetCall (rpc), ProcedureSpecs.ReturnSpec (GetRPCAttribute (rpc), rpc.Type),
                    convert);
            var spec = CompiledResultSpec<TResult> (expression);
            var compiled = FunctionCompiler.Compile (this, expression, expressionRemoteTypes, true);
            return AddCheckedStream<TResult> (compiled, DescribedSpec (spec, compiled));
        }

        /// <summary>
        /// See <see cref="AddStream{TResult}(LambdaExpression)"/>.
        /// </summary>
        public Stream<TResult> AddStream<TResult> (Expression<Func<TResult>> expression)
        {
            return AddStream<TResult> ((LambdaExpression)expression);
        }

        /// <summary>
        /// Create a stream of a property of an object or service, named as
        /// <c>nameof (Flight.MeanAltitude)</c>.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the object has no such property, or if the type parameter
        /// cannot hold its value.
        /// </remarks>
        public Stream<TResult> AddStream<TResult> (object instance, string property)
        {
            CheckDisposed ();
            PropertyInfo info;
            RPCAttribute attribute;
            var call = GetCall (instance, property, out info, out attribute);
            if (!typeof (TResult).IsAssignableFrom (info.PropertyType))
                throw new ArgumentException (
                    "The property " + property + " is a " + info.PropertyType +
                    ", which is not a " + typeof (TResult));
            return new Stream<TResult> (this, call, ProcedureSpecs.ReturnSpec (attribute, info.PropertyType));
        }

        /// <summary>
        /// Create a stream from a lambda expression with no value, which runs on each update
        /// for its effects.
        /// </summary>
        /// <remarks>
        /// A single remote procedure call with fixed arguments is streamed as that call. Any
        /// other lambda is translated as <see cref="Compile(Expression{Action})"/> translates
        /// it. Throws an exception if the lambda's body has a value, or if the lambda cannot be
        /// compiled.
        /// </remarks>
        public Stream AddStream (Expression<Action> expression)
        {
            CheckDisposed ();
            if (ReferenceEquals (expression, null))
                throw new ArgumentNullException (nameof (expression));
            // A compiled function has the type of its body
            var bodyType = FunctionCompiler.ResultBody (expression).Type;
            if (bodyType != typeof (void))
                throw new ArgumentException (
                    "The lambda evaluates to a " + bodyType +
                    ". Call AddStream with a type parameter.");
            Expression rpc;
            if (IsASingleCall (expression, out rpc) && !FunctionCompiler.HasRemoteArguments (rpc))
                return new Stream (this, GetCall (expression, out rpc));
            var compiled = FunctionCompiler.Compile (this, expression, expressionRemoteTypes, true);
            var streamId = InternalProcedures.AddFunctionStream (this, compiled);
            return new Stream (this, streamId);
        }

        /// <summary>
        /// Create a stream of the setter of a property, named by a lambda that reads it.
        /// </summary>
        /// <remarks>
        /// The stream sets the property to the value on each update. Throws an exception if the
        /// property has no setter backed by a RPC, or if the value is not of the property's type.
        /// </remarks>
        public Stream AddSetStream<TValue> (Expression<Func<TValue>> property, TValue value)
        {
            CheckDisposed ();
            return new Stream (this, GetSetCall (property, value).Message);
        }

        /// <summary>
        /// Create a stream of the setter of a property, named as <c>nameof (Control.Pitch)</c>.
        /// </summary>
        /// <remarks>
        /// The stream sets the property to the value on each update. Throws an exception if the
        /// property has no setter backed by a RPC, or if the value is not of the property's type.
        /// </remarks>
        public Stream AddSetStream<TValue> (object instance, string property, TValue value)
        {
            CheckDisposed ();
            return new Stream (this, GetSetCall (instance, property, value).Message);
        }

        /// <summary>
        /// Compile a lambda expression into a server side function.
        /// </summary>
        /// <remarks>
        /// The function makes the lambda's remote procedure calls on each evaluation, and the
        /// lambda's other values are captured when it is compiled. Compiling makes a remote
        /// procedure call per node, so compile a function once and reuse it. The server
        /// compiles the function too, so its first run is as fast as later ones. Throws an
        /// exception if the lambda cannot be compiled.
        /// </remarks>
        public Services.KRPC.Expression Compile<TResult> (Expression<Func<TResult>> expression)
        {
            CheckDisposed ();
            return CompiledOnServer (FunctionCompiler.Compile (this, expression, expressionRemoteTypes));
        }

        /// <summary>
        /// Compile a lambda with no value.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{TResult}(Expression{Func{TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile (Expression<Action> expression)
        {
            CheckDisposed ();
            return CompiledOnServer (FunctionCompiler.Compile (this, expression, expressionRemoteTypes));
        }

        /// <summary>
        /// Compile a lambda with a parameter.
        /// </summary>
        /// <remarks>
        /// <see cref="Run{TResult}(Services.KRPC.Expression, object[])"/> passes its argument to
        /// the parameter. See <see cref="Compile{TResult}(Expression{Func{TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1, TResult> (Expression<Func<T1, TResult>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a lambda with two parameters.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{T1, TResult}(Expression{Func{T1, TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1, T2, TResult> (Expression<Func<T1, T2, TResult>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a lambda with three parameters.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{T1, TResult}(Expression{Func{T1, TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1, T2, T3, TResult> (
            Expression<Func<T1, T2, T3, TResult>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a lambda with four parameters.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{T1, TResult}(Expression{Func{T1, TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1, T2, T3, T4, TResult> (
            Expression<Func<T1, T2, T3, T4, TResult>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a lambda with a parameter and no value.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{T1, TResult}(Expression{Func{T1, TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1> (Expression<Action<T1>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a lambda with two parameters and no value.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{T1, TResult}(Expression{Func{T1, TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1, T2> (Expression<Action<T1, T2>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a lambda with three parameters and no value.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{T1, TResult}(Expression{Func{T1, TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1, T2, T3> (Expression<Action<T1, T2, T3>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a lambda with four parameters and no value.
        /// </summary>
        /// <remarks>
        /// See <see cref="Compile{T1, TResult}(Expression{Func{T1, TResult}})"/>.
        /// </remarks>
        public Services.KRPC.Expression Compile<T1, T2, T3, T4> (Expression<Action<T1, T2, T3, T4>> expression)
        {
            return CompileWithParameters (expression);
        }

        /// <summary>
        /// Compile a server side function built with the expression API, and return it.
        /// </summary>
        /// <remarks>
        /// Compiling a function before it is needed makes its first run as fast as later ones.
        /// </remarks>
        public Services.KRPC.Expression Compile (Services.KRPC.Expression function)
        {
            CheckDisposed ();
            if (ReferenceEquals (function, null))
                throw new ArgumentNullException (nameof (function));
            return CompiledOnServer (function);
        }

        Services.KRPC.Expression CompileWithParameters (LambdaExpression expression)
        {
            CheckDisposed ();
            if (ReferenceEquals (expression, null))
                throw new ArgumentNullException (nameof (expression));
            return CompiledOnServer (FunctionCompiler.Compile (this, expression, expressionRemoteTypes));
        }

        Services.KRPC.Expression CompiledOnServer (Services.KRPC.Expression function)
        {
            InternalProcedures.CompileFunction (this, function);
            return function;
        }

        /// <summary>
        /// Create an event from a lambda with a boolean value.
        /// </summary>
        /// <remarks>
        /// The lambda is translated as <see cref="Compile{TResult}(Expression{Func{TResult}})"/>
        /// translates it.
        /// </remarks>
        public Event AddEvent (Expression<Func<bool>> expression)
        {
            CheckDisposed ();
            var compiled = FunctionCompiler.Compile (this, expression, expressionRemoteTypes, true);
            return InternalProcedures.AddEvent (this, compiled);
        }

        /// <summary>
        /// Create an event from a boolean property of an object or service, named as
        /// <c>nameof (Control.Abort)</c>.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the object has no such property, or if it is not a boolean.
        /// </remarks>
        public Event AddEvent (object instance, string property)
        {
            CheckDisposed ();
            PropertyInfo info;
            RPCAttribute attribute;
            var call = GetCall (instance, property, out info, out attribute);
            if (info.PropertyType != typeof(bool))
                throw new ArgumentException ("The property " + property + " is not a boolean.");
            return AddEvent (Services.KRPC.Expression.Call (this, new Call (call)));
        }

        /// <summary>
        /// Create an event from a server side function with a boolean value.
        /// </summary>
        public Event AddEvent (Services.KRPC.Expression function)
        {
            CheckDisposed ();
            if (ReferenceEquals (function, null))
                throw new ArgumentNullException (nameof (function));
            return InternalProcedures.AddEvent (this, function);
        }

        /// <summary>
        /// Run a server side function, and return its value.
        /// </summary>
        /// <remarks>
        /// The function runs in one game update, with the arguments passed to its parameters. A
        /// function that waits spans several updates. Throws an exception if the function has no
        /// value, if the type parameter cannot hold its value, or if a parameter cannot take its
        /// argument.
        /// </remarks>
        public TResult Run<TResult> (Services.KRPC.Expression function, params object[] args)
        {
            CheckDisposed ();
            if (ReferenceEquals (function, null))
                throw new ArgumentNullException (nameof (function));
            var spec = FunctionSpec<TResult> (function);
            return RunCheckedFunction<TResult> (function, spec, EncodeArguments (function, args));
        }

        TResult RunCheckedFunction<TResult> (
            Services.KRPC.Expression function, TypeSpec spec, IList<byte[]> arguments = null)
        {
            var data = InternalProcedures.RunFunction (this, function, arguments);
            // A null value is signaled out of band by is_null, which the stub reports as
            // no data at all
            if (data == null) {
                if (typeof (TResult).IsValueType &&
                    System.Nullable.GetUnderlyingType (typeof (TResult)) == null)
                    throw new EncodingException (
                        "The function produced a null value, which " + typeof (TResult) +
                        " cannot hold. Use a nullable type for the result.");
                return default (TResult);
            }
            return (TResult)Decoder.Decode (ByteString.CopyFrom (data), spec, this);
        }

        /// <summary>
        /// Run a lambda on the server, and return its value.
        /// </summary>
        /// <remarks>
        /// The lambda runs in one game update. A lambda that waits spans several updates. It is
        /// translated as <see cref="Compile{TResult}(Expression{Func{TResult}})"/> translates it.
        /// </remarks>
        public TResult Run<TResult> (Expression<Func<TResult>> expression)
        {
            CheckDisposed ();
            if (ReferenceEquals (expression, null))
                throw new ArgumentNullException (nameof (expression));
            var spec = CompiledResultSpec<TResult> (expression);
            var compiled = FunctionCompiler.Compile (this, expression, expressionRemoteTypes);
            return RunCheckedFunction<TResult> (compiled, DescribedSpec (spec, compiled));
        }

        /// <summary>
        /// Run a lambda with no value on the server.
        /// </summary>
        /// <remarks>
        /// The lambda runs in one game update. A lambda that waits spans several updates. It is
        /// translated as <see cref="Compile(Expression{Action})"/> translates it.
        /// </remarks>
        public void Run (Expression<Action> expression)
        {
            CheckDisposed ();
            var compiled = FunctionCompiler.Compile (this, expression, expressionRemoteTypes);
            InternalProcedures.RunFunction (this, compiled);
        }

        /// <summary>
        /// Run a server side function with no value.
        /// </summary>
        /// <remarks>
        /// The function runs in one game update, with the arguments passed to its parameters. A
        /// function that waits spans several updates. Throws an exception if a parameter cannot
        /// take its argument.
        /// </remarks>
        public void Run (Services.KRPC.Expression function, params object[] args)
        {
            CheckDisposed ();
            if (ReferenceEquals (function, null))
                throw new ArgumentNullException (nameof (function));
            InternalProcedures.RunFunction (this, function, EncodeArguments (function, args));
        }

        /// <summary>
        /// The encoded arguments of a call to a server side function, one per parameter.
        /// </summary>
        /// <remarks>
        /// A single null passed for the arguments is a null argument. Throws an exception if
        /// the number of arguments differs from the number of parameters, or a parameter
        /// cannot take its argument.
        /// </remarks>
        IList<byte[]> EncodeArguments (Services.KRPC.Expression function, object[] args)
        {
            if (args == null)
                args = new object [] { null };
            var functionId = RemoteObject.GetObjectId (function);
            IList<global::KRPC.Schema.KRPC.Type> types;
            if (!functionParameterTypes.TryGetValue (functionId, out types)) {
                types = function.ParameterTypes.Select (BuildType).ToList ();
                functionParameterTypes [functionId] = types;
            }
            // An array of another element type passed as the only argument reaches params as
            // the arguments array itself, by array covariance
            if (types.Count == 1 && args.GetType () != typeof(object[]))
                args = new object [] { args };
            if (args.Length != types.Count)
                throw new ArgumentException (
                    "The function takes " + types.Count + (types.Count == 1 ? " argument" : " arguments") +
                    ", got " + args.Length);
            if (args.Length == 0)
                return null;
            var encoded = new List<byte[]> ();
            for (int i = 0; i < args.Length; i++)
                encoded.Add (EncodeArgument (args [i], types [i], i));
            return encoded;
        }

        /// <summary>
        /// The implicit conversions from one numeric type to the numeric types a parameter can
        /// have, as C# makes them.
        /// </summary>
        static readonly Dictionary<System.Type, System.Type[]> numericWidenings =
            new Dictionary<System.Type, System.Type[]> {
                { typeof (sbyte), new [] { typeof (int), typeof (long), typeof (float), typeof (double) } },
                { typeof (byte), new [] {
                        typeof (int), typeof (uint), typeof (long), typeof (ulong), typeof (float), typeof (double) } },
                { typeof (short), new [] { typeof (int), typeof (long), typeof (float), typeof (double) } },
                { typeof (ushort), new [] {
                        typeof (int), typeof (uint), typeof (long), typeof (ulong), typeof (float), typeof (double) } },
                { typeof (char), new [] {
                        typeof (int), typeof (uint), typeof (long), typeof (ulong), typeof (float), typeof (double) } },
                { typeof (int), new [] { typeof (long), typeof (float), typeof (double) } },
                { typeof (uint), new [] { typeof (long), typeof (ulong), typeof (float), typeof (double) } },
                { typeof (long), new [] { typeof (float), typeof (double) } },
                { typeof (ulong), new [] { typeof (float), typeof (double) } },
                { typeof (float), new [] { typeof (double) } }
            };

        // A signed integer that is not negative converts to an unsigned type at least as wide
        static bool IsUnsignedConstant (object value, System.Type parameterType)
        {
            if (value is sbyte || value is short || value is int)
                return Convert.ToInt32 (value, System.Globalization.CultureInfo.InvariantCulture) >= 0 &&
                    (parameterType == typeof(uint) || parameterType == typeof(ulong));
            if (value is long)
                return (long)value >= 0 && parameterType == typeof(ulong);
            return false;
        }

        static byte[] EncodeArgument (object value, global::KRPC.Schema.KRPC.Type type, int position)
        {
            if (value == null)
                return null;
            var parameterType = FunctionCompiler.NaturalType (type);
            if (parameterType != null && !parameterType.IsInstanceOfType (value)) {
                System.Type[] widenings;
                if ((numericWidenings.TryGetValue (value.GetType (), out widenings) &&
                     Array.IndexOf (widenings, parameterType) >= 0) ||
                    IsUnsignedConstant (value, parameterType)) {
                    // Convert has no conversion from a char to a floating point type
                    if (value is char)
                        value = (int)(char)value;
                    value = Convert.ChangeType (value, parameterType, System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            if (parameterType == null || !parameterType.IsInstanceOfType (value))
                throw new ArgumentException (
                    "Argument " + (position + 1) + " is a " + value.GetType () + ", which the " +
                    "function's parameter of type " + (parameterType != null ? parameterType.ToString () : "unknown") +
                    " cannot take");
            try {
                return Encoder.Encode (value, TypeSpec.FromDescribed (parameterType, type)).ToByteArray ();
            } catch (ArgumentException exception) {
                // Such as a null element of a collection that cannot hold one
                throw new ArgumentException (
                    "Argument " + (position + 1) + " cannot be encoded: " + exception.Message, exception);
            }
        }

        /// <summary>
        /// Create a stream of a server side function's value.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the type parameter cannot hold the function's value.
        /// </remarks>
        public Stream<TResult> AddStream<TResult> (Services.KRPC.Expression function)
        {
            CheckDisposed ();
            if (ReferenceEquals (function, null))
                throw new ArgumentNullException (nameof (function));
            return AddCheckedStream<TResult> (function, FunctionSpec<TResult> (function, true));
        }

        /// <summary>
        /// Create a stream of a server side function with no value, which runs on each update
        /// for its effects.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the function has a value.
        /// </remarks>
        public Stream AddStream (Services.KRPC.Expression function)
        {
            CheckDisposed ();
            if (ReferenceEquals (function, null))
                throw new ArgumentNullException (nameof (function));
            if (FunctionReturnType (function) != null)
                throw new ArgumentException (
                    "The function evaluates to a value. Call AddStream with a type parameter.");
            var streamId = InternalProcedures.AddFunctionStream (this, function);
            return new Stream (this, streamId);
        }

        Stream<TResult> AddCheckedStream<TResult> (Services.KRPC.Expression function, TypeSpec spec)
        {
            var streamId = InternalProcedures.AddFunctionStream (this, function);
            return new Stream<TResult> (this, streamId, spec);
        }

        /// <summary>
        /// The spec a compiled lambda's values are decoded at, from the type of its body.
        /// </summary>
        /// <remarks>
        /// A lazily evaluated sequence is decoded as a list. Throws an exception if the type
        /// cannot be decoded, before the function runs.
        /// </remarks>
        static TypeSpec CompiledResultSpec<TResult> (LambdaExpression expression)
        {
            var resultType = typeof (TResult);
            if (resultType.IsGenericType &&
                resultType.GetGenericTypeDefinition () == typeof (System.Linq.IOrderedEnumerable<>))
                throw new CompilationException (
                    "The function evaluates to an ordered sequence, which is sent as a list. " +
                    "Call ToList() to evaluate to the list.");
            var type = FunctionCompiler.ResultBody (expression).Type;
            if (FunctionCompiler.IsALazySequence (type))
                type = typeof (IList<>).MakeGenericType (type.GetGenericArguments ());
            var spec = TypeSpec.For (type);
            try {
                Decoder.BuildDecoders (spec);
            } catch (ArgumentException exception) {
                throw new CompilationException (
                    "The function evaluates to a " + type + ", which cannot be received from " +
                    "the server", exception);
            }
            return spec;
        }

        /// <summary>
        /// The spec a lambda compiled for a single use is decoded at, with the nullability the
        /// server gives the reference types inside a collection or a tuple.
        /// </summary>
        /// <remarks>
        /// The function is not used again, so its type is not cached.
        /// </remarks>
        TypeSpec DescribedSpec (TypeSpec spec, Services.KRPC.Expression function)
        {
            if (!TypeSpec.HoldsAReference (spec.Type))
                return spec;
            var described = TypeSpec.FromDescribed (spec.Type, IntrospectReturnType (function));
            Decoder.BuildDecoders (described);
            return described;
        }

        /// <summary>
        /// The type of the values a function evaluates to, or null for a function with no value.
        /// </summary>
        global::KRPC.Schema.KRPC.Type FunctionReturnType (Services.KRPC.Expression function)
        {
            var functionId = RemoteObject.GetObjectId (function);
            global::KRPC.Schema.KRPC.Type type;
            if (!functionReturnTypes.TryGetValue (functionId, out type)) {
                type = IntrospectReturnType (function);
                functionReturnTypes [functionId] = type;
            }
            return type;
        }

        static global::KRPC.Schema.KRPC.Type IntrospectReturnType (Services.KRPC.Expression function)
        {
            return function.HasReturnType ? BuildType (function.ReturnType) : null;
        }

        /// <summary>
        /// The spec a server side function's values are decoded at, for a type parameter.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the type parameter cannot hold the function's value.
        /// </remarks>
        TypeSpec FunctionSpec<TResult> (Services.KRPC.Expression function, bool streamed = false)
        {
            var type = FunctionReturnType (function);
            if (type == null)
                throw new ArgumentException (
                    "The function does not evaluate to a value. Call " + (streamed ? "AddStream" : "Run") +
                    " without a type parameter.");
            var decoded = FunctionCompiler.DecodedType (typeof (TResult), type);
            if (decoded == null)
                throw new ArgumentException (
                    "The function evaluates to a value that " + typeof (TResult) + " cannot hold");
            return TypeSpec.FromDescribed (decoded, type);
        }

        /// <summary>
        /// The protocol buffer message describing a type, built by introspecting it on the server.
        /// </summary>
        static global::KRPC.Schema.KRPC.Type BuildType (Services.KRPC.Type remote)
        {
            var type = new global::KRPC.Schema.KRPC.Type {
                Code = (global::KRPC.Schema.KRPC.Type.Types.TypeCode)(int)remote.Code
            };
            var service = remote.Service;
            if (service.Length > 0) {
                type.Service = service;
                type.Name = remote.Name;
            }
            foreach (var element in remote.Types)
                type.Types_.Add (BuildType (element));
            type.Nullable = remote.Nullable;
            return type;
        }

        /// <summary>
        /// Invoke a remote procedure.
        /// For generated service code only, outside the client's compatibility guarantee.
        /// </summary>
        [EditorBrowsable (EditorBrowsableState.Never)]
        public ProcedureResult Invoke (string service, string procedure, IList<ByteString> arguments = null)
        {
            return Invoke (service, procedure, arguments, global::KRPC.Schema.KRPC.Type.Types.TypeCode.None);
        }

        /// <summary>
        /// Invoke a remote procedure that returns a value with the given type code.
        /// For generated service code only, outside the client's compatibility guarantee.
        /// </summary>
        [EditorBrowsable (EditorBrowsableState.Never)]
        public ProcedureResult Invoke (string service, string procedure, IList<ByteString> arguments, global::KRPC.Schema.KRPC.Type.Types.TypeCode returnCode)
        {
            return Invoke (service, procedure, arguments,
                returnCode == global::KRPC.Schema.KRPC.Type.Types.TypeCode.Event);
        }

        /// <summary>
        /// Invoke a remote procedure. The reader registers a stream or an event the call adds
        /// before it reads the stream's first update.
        /// </summary>
        internal ProcedureResult Invoke (string service, string procedure, IList<ByteString> arguments, bool addsStream)
        {
            CheckDisposed ();
            var request = new Request ();
            request.Calls.Add (GetCall (service, procedure, arguments));
            var response = session.Call (request, addsStream);
            if (response.Error != null)
                throw GetException(response.Error);
            var result = response.Results [0];
            if (result.Error != null)
                throw GetException (result.Error);
            if (result.IsNull && !result.Value.IsEmpty)
                throw new EncodingException ("A null result has a value");
            return result;
        }

        internal static ProcedureCall GetCall (string service, string procedure, IList<ByteString> arguments = null)
        {
            var call = new ProcedureCall ();
            call.Service = service;
            call.Procedure = procedure;
            if (arguments != null) {
                uint position = 0;
                foreach (var value in arguments) {
                    var argument = new Argument ();
                    argument.Position = position;
                    // A null encoding signals a null value, carried out-of-band by is_null
                    // with the value field left unset.
                    if (value == null)
                        argument.IsNull = true;
                    else
                        argument.Value = value;
                    call.Arguments.Add (argument);
                    position++;
                }
            }
            return call;
        }

        /// <summary>
        /// Return the call of a remote procedure call.
        /// </summary>
        public static Call GetCall<TResult> (Expression<Func<TResult>> expression)
        {
            return GetCall ((LambdaExpression) expression);
        }

        /// <summary>
        /// Return the call of a remote procedure call with no value.
        /// </summary>
        public static Call GetCall (Expression<Action> expression)
        {
            return GetCall ((LambdaExpression) expression);
        }

        /// <summary>
        /// Return the call of a remote procedure call.
        /// </summary>
        public static Call GetCall (LambdaExpression expression)
        {
            Expression rpc;
            return new Call (GetCall (expression, out rpc));
        }

        /// <summary>
        /// Return the call of a read of a property of an object or service,
        /// named as <c>nameof (Flight.MeanAltitude)</c>.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the object has no such property.
        /// </remarks>
        public static Call GetCall (object instance, string property)
        {
            PropertyInfo info;
            RPCAttribute attribute;
            return new Call (GetCall (instance, property, out info, out attribute));
        }

        /// <summary>
        /// Return the call of a call of the setter of a property, named by a
        /// lambda that reads it, such as <c>() =&gt; control.Pitch</c>, with the value to set.
        /// The object is evaluated, and the property is not read.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the property has no setter backed by a RPC, or if the value is
        /// not of the property's type.
        /// </remarks>
        public static Call GetSetCall<TValue> (Expression<Func<TValue>> property, TValue value)
        {
            if (ReferenceEquals (property, null))
                throw new ArgumentNullException (nameof (property));
            var body = ExpressionUtils.StripConversions (property.Body);
            var access = body as MemberExpression;
            var info = access == null ? null : access.Member as PropertyInfo;
            if (info == null)
                throw new ArgumentException (
                    "Invalid expression. Must read a property, such as () => control.Pitch.");
            // A value of another type, such as 0.1 for a float, converts the read to its type
            if (body != property.Body)
                throw new ArgumentException (
                    "The value is a " + typeof(TValue) + ", and the property " + info.Name +
                    " is a " + info.PropertyType + ".");
            return GetSetCall (
                info, SetterAttribute (info, info.DeclaringType, info.Name),
                GetInstanceValue (access.Expression), value);
        }

        /// <summary>
        /// Return the call of a call of the setter of a property of an object
        /// or service, named as <c>nameof (Control.Pitch)</c>, with the value to set.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the property has no setter backed by a RPC, or if the value is
        /// not of the property's type.
        /// </remarks>
        public static Call GetSetCall<TValue> (object instance, string property, TValue value)
        {
            if (ReferenceEquals (instance, null))
                throw new ArgumentNullException (nameof (instance));
            var type = instance.GetType ();
            var info = NamedProperty (type, property);
            return GetSetCall (info, SetterAttribute (info, type, property), instance, value);
        }

        static Call GetSetCall (
            PropertyInfo info, RPCSetterAttribute attribute, object instance, object value)
        {
            if (value != null && !info.PropertyType.IsInstanceOfType (value))
                throw new ArgumentException (
                    "The value is a " + value.GetType () + ", and the property " + info.Name +
                    " is a " + info.PropertyType + ".");
            var arguments = PropertyArguments (attribute.Types, attribute.Procedure, info, instance);
            arguments.Add (Encoder.Encode (value, ProcedureSpecs.ParameterSpec (
                attribute.Types, attribute.Procedure, arguments.Count, info.PropertyType)));
            return new Call (GetCall (attribute.Service, attribute.Procedure, arguments));
        }

        /// <summary>
        /// The call of the getter of a property of an object or service, named as
        /// <c>nameof (Flight.MeanAltitude)</c>.
        /// </summary>
        static ProcedureCall GetCall (
            object instance, string property, out PropertyInfo info, out RPCAttribute attribute)
        {
            if (ReferenceEquals (instance, null))
                throw new ArgumentNullException (nameof (instance));
            info = NamedProperty (instance.GetType (), property);
            if (info == null)
                throw new ArgumentException (instance.GetType () + " has no property " + property + ".");
            if (!info.CanRead)
                throw new ArgumentException ("The property " + property + " has no getter.");
            attribute = GetRPCAttribute (info, "Property accessed");
            return GetCall (attribute.Service, attribute.Procedure,
                PropertyArguments (attribute.Types, attribute.Procedure, info, instance));
        }

        /// <summary>
        /// The public property of a type named as <c>nameof (Control.Pitch)</c>, or null.
        /// </summary>
        static PropertyInfo NamedProperty (System.Type type, string property)
        {
            if (ReferenceEquals (property, null))
                throw new ArgumentNullException (nameof (property));
            return type.GetProperty (property, BindingFlags.Public | BindingFlags.Instance);
        }

        /// <summary>
        /// The arguments of a call of a property's getter or setter before the value: the object,
        /// for a property of a class.
        /// </summary>
        static List<ByteString> PropertyArguments (
            System.Type types, string procedure, PropertyInfo info, object instance)
        {
            var arguments = new List<ByteString> ();
            if (typeof(RemoteObject).IsAssignableFrom (info.DeclaringType))
                arguments.Add (Encoder.Encode (
                    instance, ProcedureSpecs.ParameterSpec (types, procedure, 0, info.DeclaringType)));
            return arguments;
        }

        static RPCSetterAttribute SetterAttribute (PropertyInfo info, System.Type owner, string property)
        {
            var attributes = info == null
                ? new object [0] : info.GetCustomAttributes (typeof(RPCSetterAttribute), false);
            if (attributes.Length != 1)
                throw new ArgumentException (
                    owner + " has no property " + property + " with a setter backed by a RPC.");
            return (RPCSetterAttribute)attributes [0];
        }

        /// <summary>
        /// Return the call template of a member of a class, a call that names the procedure and
        /// carries no arguments, for <c>Expression.CallWithArguments</c> to
        /// supply each one. The lambda reads a property or calls a method of its parameter, such as
        /// <c>(Engine e) =&gt; e.HasFuel</c>, and is not evaluated.
        /// </summary>
        public static CallTemplate GetCallTemplate<T, TResult> (Expression<Func<T, TResult>> expression)
        {
            return GetCallTemplate ((LambdaExpression)expression);
        }

        /// <summary>
        /// Return the call template of a method of a class with no value.
        /// See <see cref="GetCallTemplate{T, TResult}(Expression{Func{T, TResult}})"/>.
        /// </summary>
        public static CallTemplate GetCallTemplate<T> (Expression<Action<T>> expression)
        {
            return GetCallTemplate ((LambdaExpression)expression);
        }

        /// <summary>
        /// Return the call template of a member of a service, or of a static method. The lambda
        /// takes no parameter, and its arguments are not evaluated, so <c>default</c> can stand
        /// for each one. See <see cref="GetCallTemplate{T, TResult}(Expression{Func{T, TResult}})"/>.
        /// </summary>
        public static CallTemplate GetCallTemplate<TResult> (Expression<Func<TResult>> expression)
        {
            return GetCallTemplate ((LambdaExpression)expression);
        }

        /// <summary>
        /// Return the call template of a procedure of a service, or of a static method, with no
        /// value. See <see cref="GetCallTemplate{TResult}(Expression{Func{TResult}})"/>.
        /// </summary>
        public static CallTemplate GetCallTemplate (Expression<Action> expression)
        {
            return GetCallTemplate ((LambdaExpression)expression);
        }

        /// <summary>
        /// Return the call template of the setter of a property, of a class or of a service's
        /// class <c>Service</c>, named as <c>nameof (Engine.Throttle)</c>.
        /// See <see cref="GetCallTemplate{T, TResult}(Expression{Func{T, TResult}})"/>.
        /// </summary>
        public static CallTemplate GetSetCallTemplate<T> (string property)
        {
            var attribute = SetterAttribute (NamedProperty (typeof(T), property), typeof(T), property);
            return new CallTemplate (GetCall (attribute.Service, attribute.Procedure));
        }

        /// <summary>
        /// Return the call template of the setter of a property of a class, named by a lambda
        /// that reads it from its parameter, such as <c>(Control c) =&gt; c.Pitch</c>.
        /// See <see cref="GetCallTemplate{T, TResult}(Expression{Func{T, TResult}})"/>.
        /// </summary>
        public static CallTemplate GetSetCallTemplate<T, TValue> (Expression<Func<T, TValue>> property)
        {
            return GetSetCallTemplate ((LambdaExpression)property);
        }

        /// <summary>
        /// Return the call template of the setter of a property of a service, named by a lambda
        /// that reads it. See <see cref="GetSetCallTemplate{T, TValue}(Expression{Func{T, TValue}})"/>.
        /// </summary>
        public static CallTemplate GetSetCallTemplate<TValue> (Expression<Func<TValue>> property)
        {
            return GetSetCallTemplate ((LambdaExpression)property);
        }

        static CallTemplate GetSetCallTemplate (LambdaExpression expression)
        {
            var info = TemplateMember (expression) as PropertyInfo;
            if (info == null)
                throw new ArgumentException (
                    "Invalid expression. Must read a property, such as (Control c) => c.Pitch.");
            var attribute = SetterAttribute (info, info.DeclaringType, info.Name);
            return new CallTemplate (GetCall (attribute.Service, attribute.Procedure));
        }

        static CallTemplate GetCallTemplate (LambdaExpression expression)
        {
            var member = TemplateMember (expression);
            var attribute = GetRPCAttribute (
                member, member is MethodInfo ? "Method called" : "Property accessed");
            return new CallTemplate (GetCall (attribute.Service, attribute.Procedure));
        }

        /// <summary>
        /// The member a call template names: the one the lambda reads or calls on its parameter,
        /// or on a service when it has none.
        /// </summary>
        static MemberInfo TemplateMember (LambdaExpression expression)
        {
            if (ReferenceEquals (expression, null))
                throw new ArgumentNullException (nameof (expression));
            var body = ExpressionUtils.StripConversions (expression.Body);
            var methodCall = body as MethodCallExpression;
            var access = body as MemberExpression;
            if (methodCall == null && access == null)
                throw new ArgumentException (
                    "Invalid expression. Must consist of a method call or property accessor only.");
            var member = methodCall != null ? (MemberInfo)methodCall.Method : access.Member;
            var instance = methodCall != null ? methodCall.Object : access.Expression;
            // The parameter stands for the instance, which the template leaves out
            if (expression.Parameters.Count == 1 && instance != expression.Parameters [0])
                throw new ArgumentException (
                    "Invalid expression. The member must be read or called on the lambda's parameter.");
            if (expression.Parameters.Count == 0 && instance != null && typeof(RemoteObject).IsAssignableFrom (instance.Type))
                throw new ArgumentException (
                    "Invalid expression. A member of a class takes the lambda form (Engine x) => x.Member.");
            return member;
        }

        static ProcedureCall GetCall (LambdaExpression expression, out Expression rpc)
        {
            if (ReferenceEquals (expression, null))
                throw new ArgumentNullException (nameof (expression));

            if (!IsASingleCall (expression, out rpc))
                throw new ArgumentException ("Invalid expression. Must consist of a method call or property accessor only.");

            var methodCallExpression = rpc as MethodCallExpression;
            if (methodCallExpression != null)
                return GetCall (methodCallExpression);
            return GetCall ((MemberExpression)rpc);
        }

        /// <summary>
        /// Whether a lambda is a single method call or property access, which is streamed
        /// as that remote procedure call.
        /// </summary>
        static bool IsASingleCall (LambdaExpression expression, out Expression rpc)
        {
            return ExpressionUtils.TryFindStreamedRpc (expression.Body, out rpc) && rpc != null &&
                ExpressionUtils.IsIdentityWrapper (expression.Body, rpc) &&
                (rpc is MethodCallExpression || rpc is MemberExpression);
        }

        /// <summary>
        /// Whether a lambda is a call of a KRPC service procedure with fixed arguments, wrapped
        /// in conversions, with a function that makes the conversions.
        /// </summary>
        static bool IsAConvertedKRPCCall<TResult> (
            LambdaExpression expression, out Expression rpc, out Func<object, TResult> convert)
        {
            var conversions = new List<UnaryExpression> ();
            rpc = expression.Body;
            while (rpc.NodeType == ExpressionType.Convert || rpc.NodeType == ExpressionType.ConvertChecked) {
                conversions.Insert (0, (UnaryExpression)rpc);
                rpc = ((UnaryExpression)rpc).Operand;
            }
            convert = null;
            var member = rpc is MethodCallExpression
                ? ((MethodCallExpression)rpc).Method : (rpc as MemberExpression)?.Member;
            if (member == null || conversions.Count == 0 || FunctionCompiler.HasRemoteArguments (rpc))
                return false;
            var attributes = member.GetCustomAttributes (typeof(RPCAttribute), false);
            if (attributes.Length != 1 || ((RPCAttribute)attributes [0]).Service != "KRPC")
                return false;
            var value = Expression.Parameter (typeof(object), "value");
            Expression converted = Expression.Convert (value, rpc.Type);
            foreach (var conversion in conversions)
                converted = Expression.MakeUnary (
                    conversion.NodeType, converted, conversion.Type, conversion.Method);
            if (converted.Type != typeof(TResult))
                converted = Expression.Convert (converted, typeof(TResult));
            convert = Expression.Lambda<Func<object, TResult>> (converted, value).Compile ();
            return true;
        }

        static ProcedureCall GetCall (Expression rpc)
        {
            var methodCall = rpc as MethodCallExpression;
            return methodCall != null ? GetCall (methodCall) : GetCall ((MemberExpression)rpc);
        }

        /// <summary>
        /// The RPC attribute the stub in the expression carries, which names the procedure and
        /// the class holding the specs of its values.
        /// </summary>
        static RPCAttribute GetRPCAttribute (Expression rpc)
        {
            var methodCall = rpc as MethodCallExpression;
            if (methodCall != null)
                return GetRPCAttribute (methodCall.Method, "Method called");
            var member = rpc as MemberExpression;
            if (member != null)
                return GetRPCAttribute (member.Member, "Property accessed");
            throw new ArgumentException (
                "Invalid expression. Must consist of a method call or property accessor only.");
        }

        static RPCAttribute GetRPCAttribute (MemberInfo member, string description)
        {
            object[] attributes = member.GetCustomAttributes (typeof(RPCAttribute), false);
            if (attributes.Length != 1)
                throw new ArgumentException (
                    "Invalid expression. " + description + " must be backed by a RPC.");
            return (RPCAttribute)attributes [0];
        }

        internal static ProcedureCall GetCall (MethodCallExpression expression)
        {
            var method = expression.Method;
            var attribute = GetRPCAttribute (method, "Method called");

            // Construct the encoded arguments
            var arguments = new List<ByteString> ();

            // Evaluate the instance on which the method is called
            // Note: ensures, for example, that the service constructor extension method is called
            //       such that custom exception types are registered
            // Note: in the case of class methods, is used to get the id of the object
            //       with which to make the call
            var instanceValue = GetInstanceValue (expression.Object);

            // Include class instance argument for class methods
            if (ExpressionUtils.IsAClassMethod (expression)) {
                var instanceType = method.DeclaringType;
                arguments.Add (Encoder.Encode (
                    instanceValue,
                    ProcedureSpecs.ParameterSpec (attribute, arguments.Count, instanceType)));
            }

            // Include arguments from the expression
            int position = 0;
            foreach (var argument in expression.Arguments) {
                // Skip connection parameter to static class methods
                if (position == 0 && ExpressionUtils.IsAClassStaticMethod (expression)) {
                    position++;
                    continue;
                }
                var argumentExpr = Expression.Lambda<Func<object>> (Expression.Convert (argument, typeof(object)));
                var value = argumentExpr.Compile () ();
                var type = method.GetParameters () [position].ParameterType;
                // The arguments are built in the order the procedure declares its parameters,
                // so the one being added is at the position the count has reached
                var spec = ProcedureSpecs.ParameterSpec (attribute, arguments.Count, type);
                arguments.Add (Encoder.Encode (value, spec));
                position++;
            }

            return GetCall (attribute.Service, attribute.Procedure, arguments);
        }

        internal static ProcedureCall GetCall (MemberExpression expression)
        {
            var attribute = GetRPCAttribute (expression.Member, "Property accessed");
            var info = expression.Member as PropertyInfo;
            if (info == null)
                throw new ArgumentException ("Invalid expression. Must read a property.");
            // Evaluate the instance, for the id of an object, or for a service, so that its
            // constructor extension method registers its exception types
            var instance = GetInstanceValue (expression.Expression);
            return GetCall (attribute.Service, attribute.Procedure,
                PropertyArguments (attribute.Types, attribute.Procedure, info, instance));
        }

        static object GetInstanceValue (Expression instance) {
            if (instance == null)
                return null;
            // A constant, or a captured variable, is read without compiling a delegate
            var constant = instance as ConstantExpression;
            if (constant != null)
                return constant.Value;
            var captured = instance as MemberExpression;
            var field = captured == null ? null : captured.Member as FieldInfo;
            var closure = captured == null ? null : captured.Expression as ConstantExpression;
            if (field != null && closure != null)
                return field.GetValue (closure.Value);
            var instanceExpr = Expression.Lambda<Func<object>> (
                Expression.Convert (instance, typeof(object)));
            return instanceExpr.Compile () ();
        }

        // Read by the reader while a service registers its exception types
        readonly ConcurrentDictionary<string, Func<string, System.Exception>> exceptionTypes =
            new ConcurrentDictionary<string, Func<string, System.Exception>> ();

        /// <summary>
        /// Add the function that creates the exception for a server exception, from its message.
        /// For generated service code only, outside the client's compatibility guarantee.
        /// </summary>
        [EditorBrowsable (EditorBrowsableState.Never)]
        public void AddExceptionType (string service, string name, Func<string, System.Exception> create)
        {
            CheckDisposed ();
            exceptionTypes [service + "." + name] = create;
        }

        internal System.Exception GetException (Error error)
        {
            var message = error.Description;
            if (error.StackTrace.Length > 0)
                message += "\nServer stack trace:\n" + error.StackTrace;
            if (error.Service.Length > 0 && error.Exception.Length > 0) {
                var key = error.Service + "." + error.Exception;
                Func<string, System.Exception> create;
                if (!exceptionTypes.TryGetValue (key, out create)) {
                    // The type is unknown here if the service it belongs to was never
                    // registered. Report the error itself, named by its type on the server, so
                    // that the failure to build an exception for it does not hide it.
                    return new ServerException (key + ": " + message);
                }
                return create (message);
            }
            return new ServerException (message);
        }
    }
}
