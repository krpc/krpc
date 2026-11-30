namespace KRPC.Server.WebSockets
{
    sealed class MalformedHttpRequestException: ServerException
    {
        public MalformedHttpRequestException (string message) : base (message)
        {
        }
    }
}
