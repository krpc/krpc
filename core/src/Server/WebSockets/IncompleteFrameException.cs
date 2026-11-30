using System;

namespace KRPC.Server.WebSockets
{
    /// <summary>
    /// Thrown when the bytes received hold only part of a frame.
    /// </summary>
    sealed class IncompleteFrameException : Exception
    {
    }
}
