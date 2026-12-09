import { create } from "@bufbuild/protobuf";
import {
  type Accessor,
  type Parameter,
  ParameterSchema,
  type Procedure,
  ProcedureSchema,
  type Property,
  type Service,
  Type_TypeCode as TypeCode,
} from "./schema/krpc_pb.js";

/** The kind of member a procedure is. */
export type MemberKind = "procedure" | "method" | "static" | "getter" | "setter";

/** A procedure of a service, as the member it is. The procedure is named as a call names it, and
 * a class member's takes the instance as its first parameter. */
export interface ServiceMember {
  readonly kind: MemberKind;
  readonly className: string | null;
  readonly name: string;
  readonly procedure: Procedure;
}

/** The members of each service, built once, as a client of a connection reads them several
 * times. */
const memberLists = new WeakMap<Service, readonly ServiceMember[]>();

/** The procedures of a service and of its classes, from the tree of its definitions. */
export function members(service: Service): readonly ServiceMember[] {
  let result = memberLists.get(service);
  if (result === undefined) {
    result = buildMembers(service);
    memberLists.set(service, result);
  }
  return result;
}

function buildMembers(service: Service): ServiceMember[] {
  const result: ServiceMember[] = [];
  const add = (
    className: string | null,
    methods: readonly Procedure[],
    statics: readonly Procedure[],
    properties: readonly Property[],
    instance: readonly Parameter[],
  ) => {
    const push = (kind: MemberKind, name: string, procedure: Procedure) =>
      result.push({ kind, className, name, procedure });
    for (const method of methods) {
      push(className === null ? "procedure" : "method", method.name, {
        ...method,
        name: method.procedure,
        parameters: [...instance, ...method.parameters],
      });
    }
    for (const method of statics) {
      push("static", method.name, { ...method, name: method.procedure });
    }
    for (const prop of properties) {
      if (prop.getter !== undefined) {
        const getter = accessor(prop, prop.getter, [...instance]);
        getter.returnType = prop.type;
        push("getter", prop.name, getter);
      }
      if (prop.setter !== undefined) {
        const value = create(ParameterSchema, { name: "value", type: prop.type });
        push("setter", prop.name, accessor(prop, prop.setter, [...instance, value]));
      }
    }
  };
  add(null, service.serviceProcedures, [], service.properties, []);
  for (const cls of service.classes) {
    const type = { code: TypeCode.CLASS, service: service.name, name: cls.name };
    const self = create(ParameterSchema, { name: "this", type });
    add(cls.name, cls.methods, cls.staticMethods, cls.properties, [self]);
  }
  return result;
}

/** A property accessor as a procedure. */
function accessor(prop: Property, x: Accessor, parameters: Parameter[]): Procedure {
  return create(ProcedureSchema, {
    name: x.procedure,
    procedure: x.procedure,
    id: x.id,
    parameters,
    gameScenes: x.gameScenes,
    documentation: prop.documentation,
    deprecated: x.deprecated,
    deprecatedReason: x.deprecatedReason,
    multiTick: x.multiTick,
    requiredMods: x.requiredMods,
  });
}

/** The methods, static methods and property accessors of a service or class. */
export function procedures(
  methods: readonly Procedure[],
  statics: readonly Procedure[],
  properties: readonly Property[],
): (Procedure | Accessor)[] {
  const result: (Procedure | Accessor)[] = [...methods, ...statics];
  for (const prop of properties) {
    if (prop.getter !== undefined) {
      result.push(prop.getter);
    }
    if (prop.setter !== undefined) {
      result.push(prop.setter);
    }
  }
  return result;
}
