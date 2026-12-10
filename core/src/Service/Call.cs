namespace KRPC.Service
{
    /// <summary>
    /// A call to a procedure, which a client passes as an argument.
    /// </summary>
    public sealed class Call
    {
        internal Call (Messages.ProcedureCall message)
        {
            Message = message;
        }

        /// <summary>
        /// The message of the call.
        /// </summary>
        internal Messages.ProcedureCall Message { get; private set; }
    }
}
