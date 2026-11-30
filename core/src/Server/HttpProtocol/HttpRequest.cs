using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KRPC.Server.HttpProtocol
{
    /// <summary>
    /// An HTTP request: its request line and header fields, and any body.
    /// </summary>
    sealed class HttpRequest
    {
        internal const int MaxHeaderBytes = 16 * 1024;
        internal const int MaxBodyBytes = 16 * 1024 * 1024;

        static readonly char[] lineBreaks = { '\r', '\n' };

        HttpRequest (string method, string target, string version, IDictionary<string, string> headers, bool repeatedField, int length)
        {
            Method = method;
            Target = target;
            Version = version;
            Headers = headers;
            RepeatedField = repeatedField;
            Length = length;
        }

        public string Method { get; private set; }

        /// <summary>
        /// The request target, the path and any query.
        /// </summary>
        public string Target { get; private set; }

        /// <summary>
        /// The path of the target, without the query.
        /// </summary>
        public string Path {
            get {
                var query = Target.IndexOf ('?');
                return query < 0 ? Target : Target.Substring (0, query);
            }
        }

        /// <summary>
        /// The protocol version, <c>HTTP/1.1</c> or <c>HTTP/1.0</c>.
        /// </summary>
        public string Version { get; private set; }

        /// <summary>
        /// The header fields by their name in lower case. A repeated field holds its values
        /// joined by ", ".
        /// </summary>
        public IDictionary<string, string> Headers { get; private set; }

        /// <summary>
        /// Whether a header field is given on more than one line.
        /// </summary>
        public bool RepeatedField { get; private set; }

        /// <summary>
        /// The length of the header in bytes, with the blank line that ends it.
        /// </summary>
        public int Length { get; private set; }

        /// <summary>
        /// The body, once <see cref="ReadBody"/> has read it.
        /// </summary>
        public byte[] Body { get; private set; }

        /// <summary>
        /// The value of a header field, or null if the request does not have it.
        /// </summary>
        public string Header (string name)
        {
            string value;
            return Headers.TryGetValue (name, out value) ? value : null;
        }

        /// <summary>
        /// The values of a header field that holds a comma-separated list, each trimmed, or none
        /// if the request does not have the field.
        /// </summary>
        public IList<string> Values (string name)
        {
            var field = Header (name);
            if (field == null)
                return new string [0];
            var values = field.Split (',');
            for (int i = 0; i < values.Length; i++)
                values [i] = values [i].Trim ();
            return values;
        }

        /// <summary>
        /// Whether a header field's comma-separated values include the token, ignoring case.
        /// </summary>
        public bool HasToken (string name, string token)
        {
            foreach (var value in Values (name))
                if (value.Equals (token, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        /// <summary>
        /// Whether the connection stays open after the response.
        /// </summary>
        public bool KeepAlive {
            get { return Version == "HTTP/1.1" ? !HasToken ("connection", "close") : HasToken ("connection", "keep-alive"); }
        }

        /// <summary>
        /// The request whose header starts the data, or null if the blank line that ends the
        /// header has not arrived. Throws a <see cref="RequestException"/> for a malformed
        /// header, or one larger than <see cref="MaxHeaderBytes"/>.
        /// </summary>
        public static HttpRequest Read (byte[] data, int offset, int length)
        {
            var end = -1;
            for (int i = offset; i + 3 < offset + length; i++) {
                if (data [i] == '\r' && data [i + 1] == '\n' && data [i + 2] == '\r' && data [i + 3] == '\n') {
                    end = i - offset;
                    break;
                }
            }
            // A header within the limit has its blank line within the first MaxHeaderBytes + 4 bytes
            if (end > MaxHeaderBytes || (end < 0 && length >= MaxHeaderBytes + 4))
                throw new RequestException (431, "The request header is larger than " + MaxHeaderBytes + " bytes");
            return end < 0 ? null : Parse (Encoding.ASCII.GetString (data, offset, end), end + 4);
        }

        /// <summary>
        /// Read the body, its length given by Content-Length, from the data that starts with the
        /// header. Returns whether all of it has arrived. Throws a <see cref="RequestException"/>
        /// for a body framed in another way, or one larger than <see cref="MaxBodyBytes"/>.
        /// </summary>
        public bool ReadBody (byte[] data, int offset, int length)
        {
            if (Headers.ContainsKey ("transfer-encoding"))
                throw new RequestException (501, "Transfer-Encoding is not supported, send Content-Length");
            var bodyLength = 0;
            var contentLength = Header ("content-length");
            if (contentLength != null &&
                !int.TryParse (contentLength, NumberStyles.None, CultureInfo.InvariantCulture, out bodyLength))
                throw new RequestException (400, "Malformed Content-Length");
            if (bodyLength > MaxBodyBytes)
                throw new RequestException (413, "The request body is larger than " + MaxBodyBytes + " bytes");
            if (length < Length + bodyLength)
                return false;
            Body = new byte [bodyLength];
            Array.Copy (data, offset + Length, Body, 0, bodyLength);
            return true;
        }

        // Whether the first count characters of the text are token characters, as RFC 9110 defines them
        static bool IsToken (string text, int count)
        {
            for (int i = 0; i < count; i++) {
                var c = text [i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || tokenSymbols.IndexOf (c) >= 0))
                    return false;
            }
            return true;
        }

        const string tokenSymbols = "!#$%&'*+-.^_`|~";

        static HttpRequest Parse (string header, int length)
        {
            var lines = header.Split (new [] { "\r\n" }, StringSplitOptions.None);
            var requestLine = lines [0].Split (' ');
            if (requestLine.Length != 3 || requestLine [0].Length == 0 || !requestLine [1].StartsWith ("/", StringComparison.Ordinal))
                throw new RequestException (400, "Malformed request line");
            var version = requestLine [2];
            if (version != "HTTP/1.1" && version != "HTTP/1.0")
                throw new RequestException (505, "Unsupported version " + version);
            var headers = new Dictionary<string, string> ();
            var repeated = false;
            for (int i = 1; i < lines.Length; i++) {
                var colon = lines [i].IndexOf (':');
                // A bare CR or LF would end the line early in a response header that echoes the value.
                // RFC 9112 refuses a name that is not a token, which a proxy may read as another field.
                if (colon <= 0 || lines [i].IndexOfAny (lineBreaks) >= 0 || !IsToken (lines [i], colon))
                    throw new RequestException (400, "Malformed header field");
                var name = lines [i].Substring (0, colon).ToLowerInvariant ();
                var value = lines [i].Substring (colon + 1).Trim ();
                string existing;
                if (headers.TryGetValue (name, out existing)) {
                    value = existing + ", " + value;
                    repeated = true;
                }
                headers [name] = value;
            }
            return new HttpRequest (requestLine [0], requestLine [1], version, headers, repeated, length);
        }
    }
}
