package krpc.client;

import krpc.schema.KRPC;

/** A call of a remote procedure with its arguments, returned by {@link Connection#getCall}. */
public final class Call extends Procedure {
  Call(KRPC.ProcedureCall message) {
    super(message);
  }
}
