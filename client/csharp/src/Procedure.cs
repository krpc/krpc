using KRPC.Schema.KRPC;

namespace KRPC.Client
{
    /// <summary>
    /// A call of a remote procedure, as a <see cref="Call"/> or a <see cref="CallTemplate"/>,
    /// which <c>Expression.Call</c> and <c>Expression.CallWithArguments</c> take.
    /// </summary>
    public abstract class Procedure
    {
        internal Procedure (ProcedureCall message)
        {
            Message = message;
        }

        internal ProcedureCall Message { get; private set; }
    }
}
