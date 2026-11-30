using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KRPC.Server.HttpProtocol;

namespace KRPC.Server.WebSockets
{
    static class ConnectionRequest
    {
        const string WEB_SOCKETS_KEY = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
        static readonly SHA1 sha1 = SHA1.Create ();

        /// <summary>
        /// Parse and check a websockets connection request at the start of the data, or return
        /// null if it has not all arrived. Throws a <see cref="RequestException"/> if the request
        /// is invalid.
        /// </summary>
        public static HttpRequest Read (byte[] data, int offset, int length)
        {
            var request = HttpRequest.Read (data, offset, length);
            if (request != null)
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
            // Check request line, and that each field is given once
            if (request.RepeatedField)
                throw new RequestException (400, string.Empty);
            if (request.Version != "HTTP/1.1")
                throw new RequestException (505, string.Empty);
            if (request.Path != "/")
                throw new RequestException (404, string.Empty);
            if (!string.Equals (request.Method, "GET", StringComparison.OrdinalIgnoreCase))
                throw new RequestException (405, "Expected a GET request.");

            // Check host field
            if (string.IsNullOrEmpty (request.Header ("host")))
                throw new RequestException (400, "Host field not set.");

            // Check upgrade field
            if (!string.Equals (SingleValue (request, "upgrade"), "websocket", StringComparison.OrdinalIgnoreCase))
                throw new RequestException (400, "Upgrade field not set to websocket.");

            // Check connection field
            var connection = request.Header ("connection");
            if (connection == null || !connection.Split (',').Any (x => x.Trim ().Equals ("upgrade", StringComparison.OrdinalIgnoreCase)))
                throw new RequestException (400, "Connection field not set to Upgrade.");

            // Check key field
            if (request.Header ("sec-websocket-key") == null)
                throw new RequestException (400, "Sec-WebSocket-Key field not set.");
            try {
                var key = Convert.FromBase64String (SingleValue (request, "sec-websocket-key") ?? string.Empty);
                if (key.Length != 16)
                    throw new RequestException (400, "Failed to decode Sec-WebSocket-Key\nExpected 16 bytes, got " + key.Length + " bytes.");
            } catch (FormatException) {
                throw new RequestException (400, "Failed to decode Sec-WebSocket-Key\nNot a valid base64 string.");
            }

            // Check version field
            if (SingleValue (request, "sec-websocket-version") != "13") {
                throw new RequestException (426, string.Empty) {
                    Headers = { new KeyValuePair<string, string> ("Sec-WebSocket-Version", "13") }
                };
            }

            // Note: Sec-WebSocket-Protocol and Sec-WebSocket-Extensions fields are ignored
        }

        /// <summary>
        /// The response refusing a connection, with the message as its body.
        /// </summary>
        public static HttpResponse Refusal (RequestException exception)
        {
            var response = new HttpResponse (exception.Status);
            foreach (var header in exception.Headers)
                response.AddHeader (header.Key, header.Value);
            if (exception.Message.Length > 0)
                response.Body = Encoding.ASCII.GetBytes (exception.Message);
            return response;
        }

        /// <summary>
        /// The value of a header field holding one value, or null if it is missing or holds
        /// a comma-separated list.
        /// </summary>
        static string SingleValue (HttpRequest request, string name)
        {
            var field = request.Header (name);
            if (field == null)
                return null;
            var values = field.Split (',');
            return values.Length == 1 ? values [0].Trim () : null;
        }
    }
}
