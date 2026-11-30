using KRPC.Server.HttpProtocol;

namespace KRPC.Server.WebSockets
{
    sealed class HandshakeException : ServerException
    {
        public HttpResponse Response { get; private set; }

        public HandshakeException (HttpResponse response)
        {
            Response = response;
        }
    }
}
