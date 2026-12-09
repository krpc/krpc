using KRPC.Schema.KRPC;

namespace KRPC.Client
{
    /// <summary>
    /// A call of a remote procedure with its arguments, returned by
    /// <see cref="Connection.GetCall(System.Linq.Expressions.LambdaExpression)"/>.
    /// </summary>
    public sealed class Call : Procedure
    {
        internal Call (ProcedureCall message) : base (message)
        {
        }
    }
}
