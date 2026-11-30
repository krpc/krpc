using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KRPC.Server.HttpProtocol
{
    /// <summary>
    /// An HTTP response: its status line, header fields and body.
    /// </summary>
    sealed class HttpResponse
    {
        readonly StringBuilder head = new StringBuilder ();

        public HttpResponse (int status)
        {
            head.Append ("HTTP/1.1 ").Append (status.ToString (CultureInfo.InvariantCulture)).Append (' ').Append (Reason (status)).Append ("\r\n");
        }

        public void AddHeader (string name, string value)
        {
            head.Append (name).Append (": ").Append (value).Append ("\r\n");
        }

        public void AddHeaders (IEnumerable<KeyValuePair<string, string>> headers)
        {
            foreach (var header in headers)
                AddHeader (header.Key, header.Value);
        }

        public byte[] Body { get; set; }

        public byte[] ToBytes ()
        {
            var text = head.ToString ();
            var headLength = Encoding.ASCII.GetByteCount (text);
            var result = new byte [headLength + 2 + (Body == null ? 0 : Body.Length)];
            Encoding.ASCII.GetBytes (text, 0, text.Length, result, 0);
            result [headLength] = (byte)'\r';
            result [headLength + 1] = (byte)'\n';
            if (Body != null)
                Body.CopyTo (result, headLength + 2);
            return result;
        }

        public override string ToString ()
        {
            return Encoding.UTF8.GetString (ToBytes ());
        }

        static string Reason (int status)
        {
            switch (status) {
            case 100:
                return "Continue";
            case 101:
                return "Switching Protocols";
            case 200:
                return "OK";
            case 204:
                return "No Content";
            case 400:
                return "Bad Request";
            case 403:
                return "Forbidden";
            case 404:
                return "Not Found";
            case 405:
                return "Method Not Allowed";
            case 409:
                return "Conflict";
            case 413:
                return "Content Too Large";
            case 415:
                return "Unsupported Media Type";
            case 426:
                return "Upgrade Required";
            case 431:
                return "Request Header Fields Too Large";
            case 501:
                return "Not Implemented";
            case 505:
                return "HTTP Version Not Supported";
            default:
                return "Internal Server Error";
            }
        }
    }
}
