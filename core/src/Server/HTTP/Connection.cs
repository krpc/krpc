using System.Collections.Generic;
using KRPC.Server.HttpProtocol;
using KRPC.Utils;

namespace KRPC.Server.HTTP
{
    /// <summary>
    /// An HTTP/1.1 connection. Parses the requests a client sends, and sends the responses in
    /// the order of the requests, as each one completes.
    /// </summary>
    sealed class Connection
    {
        readonly IClient<IByteStream> client;
        // Room for the largest request, and no more
        readonly ReceiveBuffer buffer = new ReceiveBuffer (4096, HttpRequest.MaxHeaderBytes + HttpRequest.MaxBodyBytes + 4);
        readonly Queue<Slot> slots = new Queue<Slot> ();
        // Whether the connection takes no further requests, after a closing request or a failed send
        bool ended;
        // Whether the current request has been sent its 100 Continue
        bool continued;

        /// <summary>
        /// The place of a response in the order of the responses.
        /// </summary>
        public sealed class Slot
        {
            internal byte[] Response;
            internal bool Close;
            // The origin of a cross-origin request the server allows, which its response names
            internal string Origin;
        }

        public Connection (IClient<IByteStream> byteClient)
        {
            client = byteClient;
        }

        public IClient<IByteStream> Client {
            get { return client; }
        }

        /// <summary>
        /// The number of requests whose responses have not been sent.
        /// </summary>
        public int Waiting {
            get { return slots.Count; }
        }

        /// <summary>
        /// The next complete request the client has sent, or null if there is none yet.
        /// Throws a <see cref="RequestException"/> for a malformed request.
        /// </summary>
        public HttpRequest Next ()
        {
            // The socket closes only once its received bytes are read, so we discard what
            // arrives after the last request
            if (ended) {
                Discard ();
                return null;
            }
            if (!client.Connected)
                return null;
            buffer.Fill (client.Stream);
            var request = HttpRequest.Read (buffer.Data, 0, buffer.Length);
            if (request == null)
                return null;
            if (!request.ReadBody (buffer.Data, 0, buffer.Length)) {
                if (!continued && slots.Count == 0 && request.HasToken ("expect", "100-continue")) {
                    continued = true;
                    Send (continueResponse);
                }
                return null;
            }
            continued = false;
            buffer.Consume (request.Length + request.Body.Length);
            return request;
        }

        static readonly byte[] continueResponse = new HttpResponse (100).ToBytes ();

        void Discard ()
        {
            do
                buffer.Clear ();
            while (buffer.Fill (client.Stream, buffer.Data.Length));
        }

        void Send (byte[] data)
        {
            try {
                client.Stream.Write (data);
            } catch (ServerException e) {
                Failed ("to", e);
            }
        }

        /// <summary>
        /// Take the next place in the order of the responses. With <paramref name="close"/>,
        /// the connection closes after the response, and takes no further requests.
        /// </summary>
        public Slot Reserve (bool close)
        {
            var slot = new Slot { Close = close };
            slots.Enqueue (slot);
            if (close)
                ended = true;
            return slot;
        }

        /// <summary>
        /// Set the response of a slot, and send each response that has its turn.
        /// </summary>
        public void Complete (Slot slot, HttpResponse response)
        {
            if (slot.Close)
                response.AddHeader ("Connection", "close");
            slot.Response = response.ToBytes ();
            try {
                while (slots.Count > 0 && slots.Peek ().Response != null) {
                    var next = slots.Dequeue ();
                    client.Stream.Write (next.Response);
                    if (next.Close) {
                        client.Stream.HalfClose ();
                        slots.Clear ();
                    }
                }
            } catch (ServerException e) {
                Failed ("a response to", e);
            }
        }

        // A failed send ends the connection
        void Failed (string what, ServerException e)
        {
            Logger.WriteLine ("HTTP: failed to send " + what + " " + client.Address + ": " + e.Message, Logger.Severity.Debug);
            slots.Clear ();
            ended = true;
        }
    }
}
