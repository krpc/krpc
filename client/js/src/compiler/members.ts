import { type ServiceMember, members as serviceMembers } from "../definitions.js";
import { deprecationMessage } from "../deprecation.js";
import { nativeError } from "../errors.js";
import { camelCase, memberName, typeName } from "../naming.js";
import type { Procedure, Service } from "../schema/krpc_pb.js";
import { type Type, type Types, UnknownTypeError } from "../types.js";

/** A parameter of a procedure, named in lower camel case. */
export interface Parameter {
  readonly name: string;
  readonly type: Type;
  readonly optional: boolean;
}

/** A procedure a function can call, with the types of its parameters and result. */
export interface Member {
  readonly service: string;
  readonly procedure: Procedure;
  readonly parameters: readonly Parameter[];
  readonly result: Type | null;
  /** The member's name in messages, such as `SpaceCenter.Vessel.flight`. */
  readonly name: string;
  /** The warning for a use of a deprecated member. */
  readonly deprecation: string | undefined;
}

/** The members of a class or a service, by name in lower camel case. */
export interface Members {
  readonly methods: Map<string, Member>;
  readonly getters: Map<string, Member>;
  readonly setters: Map<string, Member>;
  /** The static methods of a class. */
  readonly statics: Map<string, Member>;
}

/** An exception a service declares, with the JavaScript error the client raises it as. */
export interface ExceptionInfo {
  readonly service: string;
  readonly name: string;
  readonly native: ErrorConstructor | undefined;
}

/** The members of the classes and services of a connection. */
export class MemberIndex {
  readonly #classes = new Map<string, Members>();
  readonly #services = new Map<string, Members>();
  // The server's names of the fields of each structure, by their names in the client
  readonly #fields = new Map<string, Map<string, string>>();
  readonly exceptions: readonly ExceptionInfo[];

  constructor(services: readonly Service[], types: Types) {
    const exceptions: ExceptionInfo[] = [];
    for (const service of services) {
      this.#services.set(service.name, emptyMembers());
      for (const x of service.exceptions) {
        exceptions.push({ service: service.name, name: x.name, native: nativeError(x.mappedType) });
      }
      for (const x of service.structs) {
        this.#fields.set(
          `${service.name}.${x.name}`,
          new Map(x.fields.map((field) => [memberName(field.name), field.name])),
        );
      }
    }
    this.exceptions = exceptions;
    for (const service of services) {
      for (const member of serviceMembers(service)) {
        if (!member.procedure.internal) {
          this.#add(service.name, member, types);
        }
      }
    }
    this.#inherit(types);
  }

  /** Give each class the instance members of its bases that it has no procedure for, which are
   * the extension members of a base class. */
  #inherit(types: Types): void {
    for (const name of types.derivedClasses()) {
      let members = this.#classes.get(name);
      if (members === undefined) {
        members = emptyMembers();
        this.#classes.set(name, members);
      }
      for (const base of types.ancestors(name)) {
        const inherited = this.#classes.get(base);
        if (inherited === undefined) {
          continue;
        }
        for (const kind of ["methods", "getters", "setters"] as const) {
          for (const [key, member] of inherited[kind]) {
            if (!members[kind].has(key)) {
              members[kind].set(key, member);
            }
          }
        }
      }
    }
  }

  /** The members of a class, by service and name. */
  ofClass(service: string, name: string): Members | undefined {
    return this.#classes.get(`${service}.${name}`);
  }

  /** The server's name of a field of a structure, from its name in the client. */
  fieldName(service: string, struct: string, field: string): string | undefined {
    return this.#fields.get(`${service}.${struct}`)?.get(field);
  }

  /** The members of a service of its own, by name. */
  ofService(service: string): Members | undefined {
    return this.#services.get(service);
  }

  #add(service: string, { kind, className, name, procedure }: ServiceMember, types: Types): void {
    let member: Member;
    try {
      member = {
        service,
        procedure,
        parameters: procedure.parameters.map((x) => {
          if (x.type === undefined) {
            throw new UnknownTypeError(`Parameter ${x.name} has no type`);
          }
          return { name: camelCase(x.name), type: types.get(x.type), optional: x.hasDefaultValue };
        }),
        result: procedure.returnType === undefined ? null : types.get(procedure.returnType),
        name: "",
        deprecation: undefined,
      };
    } catch (error) {
      // A member with a type the client cannot use cannot be called
      if (error instanceof UnknownTypeError) {
        return;
      }
      throw error;
    }
    const members =
      className === null
        ? (this.#services.get(service) as Members)
        : this.#members(service, className);
    const prefix = className === null ? service : `${service}.${typeName(className)}`;
    const [map, key] = memberMap(members, kind, name);
    map.set(key, withDeprecation(member, `${prefix}.${key}`));
  }

  #members(service: string, className: string): Members {
    const key = `${service}.${className}`;
    let members = this.#classes.get(key);
    if (members === undefined) {
      members = emptyMembers();
      this.#classes.set(key, members);
    }
    return members;
  }
}

/** The map a member goes in, and its key: the getter of `Name` is `name` in the getters. */
function memberMap(
  members: Members,
  kind: ServiceMember["kind"],
  name: string,
): [Map<string, Member>, string] {
  switch (kind) {
    case "getter":
      return [members.getters, memberName(name)];
    case "setter":
      return [members.setters, memberName(name)];
    case "static":
      return [members.statics, memberName(name, true)];
    default:
      return [members.methods, memberName(name)];
  }
}

function withDeprecation(member: Member, qualified: string): Member {
  const deprecation = deprecationMessage(member.procedure, member.service, qualified);
  return { ...member, name: qualified, deprecation };
}

function emptyMembers(): Members {
  return { methods: new Map(), getters: new Map(), setters: new Map(), statics: new Map() };
}
