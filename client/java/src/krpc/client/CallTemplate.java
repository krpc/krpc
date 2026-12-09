package krpc.client;

import krpc.schema.KRPC;

/**
 * A call of a remote procedure with no arguments, returned by {@link
 * Connection#getCallTemplate}.
 */
public final class CallTemplate extends Procedure {
  CallTemplate(KRPC.ProcedureCall message) {
    super(message);
  }
}
