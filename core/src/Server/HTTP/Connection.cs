using System;
using System.Collections.Generic;
using System.Globalization;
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
        internal const int MaxBodyBytes = 16 * 1024 * 1024;

        readonly IClient<IByteStream> client;
        byte[] buffer = new byte [4096];
        int length;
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
            Receive ();
            var request = HttpRequest.Read (buffer, 0, length);
            if (request == null)
                return null;
            if (request.Headers.ContainsKey ("transfer-encoding"))
                throw new RequestException (501, "Transfer-Encoding is not supported, send Content-Length");
            var bodyLength = 0;
            var contentLength = request.Header ("content-length");
            if (contentLength != null &&
                !int.TryParse (contentLength, NumberStyles.None, CultureInfo.InvariantCulture, out bodyLength))
                throw new RequestException (400, "Malformed Content-Length");
            if (bodyLength > MaxBodyBytes)
                throw new RequestException (413, "The request body is larger than " + MaxBodyBytes + " bytes");
            var bodyStart = request.Length;
            if (length < bodyStart + bodyLength) {
                var expect = request.Header ("expect");
                if (!continued && slots.Count == 0 && expect != null &&
                    expect.Equals ("100-continue", StringComparison.OrdinalIgnoreCase)) {
                    continued = true;
                    Send (continueResponse);
                }
                return null;
            }
            continued = false;
            request.Body = new byte [bodyLength];
            Array.Copy (buffer, bodyStart, request.Body, 0, bodyLength);
            Consume (bodyStart + bodyLength);
            return request;
        }

        static readonly byte[] continueResponse = new HttpResponse (100).ToBytes ();

        void Discard ()
        {
            var stream = client.Stream;
            while (stream.DataAvailable && stream.Read (buffer, 0, buffer.Length) > 0) {
            }
            length = 0;
        }

        void Send (byte[] data)
        {
            try {
                client.Stream.Write (data);
            } catch (ServerException e) {
                Failed ("to", e);
            }
        }

        void Receive ()
        {
            var stream = client.Stream;
            while (stream.DataAvailable) {
                if (length == buffer.Length) {
                    // Room for the largest request, and no more
                    if (buffer.Length >= HttpRequest.MaxHeaderBytes + MaxBodyBytes + 4)
                        return;
                    Array.Resize (ref buffer, buffer.Length * 2);
                }
                var read = stream.Read (buffer, length, buffer.Length - length);
                if (read == 0)
                    return;
                length += read;
            }
        }

        void Consume (int count)
        {
            Array.Copy (buffer, count, buffer, 0, length - count);
            length -= count;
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
        public void Complete (Slot slot, byte[] response)
        {
            slot.Response = response;
            try {
                while (slots.Count > 0 && slots.Peek ().Response != null) {
                    var next = slots.Dequeue ();
                    client.Stream.Write (next.Response);
                    if (next.Close) {
                        var stream = client.Stream as IHalfClosableStream;
                        if (stream != null)
                            stream.HalfClose ();
                        else
                            client.Close ();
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
