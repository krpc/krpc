import { create } from "@bufbuild/protobuf";
import { type ProcedureCall, ProcedureCallSchema } from "./schema/krpc_pb.js";

/** The message of a call. */
export let messageOf: (procedure: Procedure) => ProcedureCall;

/** A call of a remote procedure, as a `Call` or a `CallTemplate`, which `KRPC.Expression.call`
 * and `KRPC.Expression.callWithArguments` take. */
export abstract class Procedure {
  readonly #message: ProcedureCall;

  static {
    messageOf = (procedure) => procedure.#message;
  }

  /** @internal */
  constructor(message: ProcedureCall) {
    this.#message = message;
  }
}

/** A call of a remote procedure with its arguments, returned by `Connection.getCall`. */
export class Call extends Procedure {}

/** A call of a remote procedure with no arguments, returned by `Connection.getCallTemplate`. */
export class CallTemplate extends Procedure {}

/** The call template of a procedure. */
export function templateOf(service: string, procedure: string): CallTemplate {
  return new CallTemplate(create(ProcedureCallSchema, { service, procedure }));
}
