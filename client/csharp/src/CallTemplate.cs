using KRPC.Schema.KRPC;

namespace KRPC.Client
{
    /// <summary>
    /// A call of a remote procedure with no arguments, returned by
    /// <see cref="Connection.GetCallTemplate(System.Linq.Expressions.Expression{System.Action})"/>.
    /// </summary>
    public sealed class CallTemplate : Procedure
    {
        internal CallTemplate (ProcedureCall message) : base (message)
        {
        }
    }
}
