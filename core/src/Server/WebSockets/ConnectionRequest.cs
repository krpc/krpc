using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HttpResponse = KRPC.Server.HttpProtocol.HttpResponse;

namespace KRPC.Server.WebSockets
{
    static class ConnectionRequest
    {
        const string WEB_SOCKETS_KEY = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
        static readonly SHA1 sha1 = SHA1.Create ();

        /// <summary>
        /// The length of the HTTP request at the start of the data, up to and including the blank
        /// line (\r\n\r\n) that terminates its headers, or zero if it has not all arrived.
        /// </summary>
        public static int Length (byte[] data, int offset, int length)
        {
            for (var i = offset; i + 3 < offset + length; i++) {
                if (data [i] == (byte)'\r' && data [i + 1] == (byte)'\n' &&
                    data [i + 2] == (byte)'\r' && data [i + 3] == (byte)'\n')
                    return i + 4 - offset;
            }
            return 0;
        }

        /// <summary>
        /// Parse and check a websockets connection request. Throws a HandshakeException holding
        /// the response to send if the request is invalid.
        /// </summary>
        public static HttpRequest Read (byte[] data, int offset, int length)
        {
            HttpRequest request;
            try {
                request = HttpRequest.FromBytes (data, offset, length);
            } catch (MalformedHttpRequestException) {
                throw Refuse (400);
            }
            CheckValid (request);
            return request;
        }

        /// <summary>
        /// The response accepting a connection.
        /// </summary>
        public static byte[] WriteResponse (string key)
        {
            var returnKey = Convert.ToBase64String (sha1.ComputeHash (Encoding.ASCII.GetBytes (key + WEB_SOCKETS_KEY)));
            var response = new HttpResponse (101);
            response.AddHeader ("Upgrade", "websocket");
            response.AddHeader ("Connection", "Upgrade");
            response.AddHeader ("Sec-WebSocket-Accept", returnKey);
            return response.ToBytes ();
        }

        static void CheckValid (HttpRequest request)
        {
            // Check request line
            if (request.Protocol != "http/1.1")
                throw Refuse (505);
            if (request.URI.AbsolutePath != "/")
                throw Refuse (404);
            if (request.Method != "get")
                throw Refuse (405, "Expected a GET request.");

            // Check host field
            if (!request.Headers.ContainsKey ("host"))
                throw Refuse (400, "Host field not set.");

            // Check upgrade field
            if (!request.Headers.ContainsKey ("upgrade") || (SingleValue (request, "upgrade") ?? string.Empty).ToLowerInvariant () != "websocket")
                throw Refuse (400, "Upgrade field not set to websocket.");

            // Check connection field
            if (!request.Headers.ContainsKey ("connection") || !request.Headers ["connection"].Contains ("upgrade", StringComparer.CurrentCultureIgnoreCase))
                throw Refuse (400, "Connection field not set to Upgrade.");

            // Check key field
            if (!request.Headers.ContainsKey ("sec-websocket-key"))
                throw Refuse (400, "Sec-WebSocket-Key field not set.");
            try {
                var key = Convert.FromBase64String (SingleValue (request, "sec-websocket-key") ?? string.Empty);
                if (key.Length != 16)
                    throw Refuse (400, "Failed to decode Sec-WebSocket-Key\nExpected 16 bytes, got " + key.Length + " bytes.");
            } catch (FormatException) {
                throw Refuse (400, "Failed to decode Sec-WebSocket-Key\nNot a valid base64 string.");
            }

            // Check version field
            if (!request.Headers.ContainsKey ("sec-websocket-version") || SingleValue (request, "sec-websocket-version") != "13") {
                var response = new HttpResponse (426);
                response.AddHeader ("Sec-WebSocket-Version", "13");
                throw new HandshakeException (response);
            }

            // Note: Sec-WebSocket-Protocol and Sec-WebSocket-Extensions fields are ignored
        }

        /// <summary>
        /// The refusal of a connection, with a status and an optional message as its body.
        /// </summary>
        internal static HandshakeException Refuse (int status, string message = null)
        {
            var response = new HttpResponse (status);
            if (message != null)
                response.Body = Encoding.ASCII.GetBytes (message);
            return new HandshakeException (response);
        }

        /// <summary>
        /// The value of a header field holding one value, or null if it holds several.
        /// </summary>
        static string SingleValue (HttpRequest request, string key)
        {
            var values = request.Headers [key];
            return values.Count == 1 ? values [0] : null;
        }
    }
}
