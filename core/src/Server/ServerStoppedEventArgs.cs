namespace KRPC.Server
{
    /// <summary>
    /// Arguments passed to a server stopped event
    /// </summary>
    public sealed class ServerStoppedEventArgs : ServerEventArgs
    {
        internal ServerStoppedEventArgs (Server server) : base (server)
        {
        }
    }
}
