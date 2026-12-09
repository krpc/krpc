package krpc.client;

import krpc.schema.KRPC;

/**
 * A call of a remote procedure, as a {@link Call} or a {@link CallTemplate}, which {@code
 * Expression.call} and {@code Expression.callWithArguments} take.
 */
public abstract class Procedure {
  final KRPC.ProcedureCall message;

  Procedure(KRPC.ProcedureCall message) {
    this.message = message;
  }
}
