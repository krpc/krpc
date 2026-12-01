namespace KRPC.Service
{
    sealed class DocumentationException : ServiceException
    {
        public DocumentationException (string message) :
            base ("Documentation error: " + message)
        {
        }
    }
}
