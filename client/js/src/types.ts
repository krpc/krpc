import { accessors, instanceType, type MemberKind } from "./definitions.js";
import { type Deprecatable, deprecationMessage } from "./deprecation.js";
import { EncodingError } from "./errors.js";
import { camelCase, memberName, typeName } from "./naming.js";
import { name as nameValue, registered } from "./registry.js";
import {
  type Class,
  type Procedure,
  type Property,
  type Type as ProtobufType,
  type Service,
  Type_TypeCode as TypeCode,
} from "./schema/krpc_pb.js";

/** The value types, carried as a single protobuf scalar. */
export type ScalarKind =
  | "double"
  | "float"
  | "sint32"
  | "sint64"
  | "uint32"
  | "uint64"
  | "bool"
  | "string"
  | "bytes";

/** A kRPC type, as the codec encodes and decodes values of it. A nullable type can also hold
 * null. */
export type Type = { readonly nullable: boolean } & (
  | { readonly kind: ScalarKind }
  | { readonly kind: "class"; readonly service: string; readonly name: string }
  | { readonly kind: "enumeration"; readonly enumeration: Enumeration }
  | { readonly kind: "struct"; readonly struct: Struct }
  | { readonly kind: "list" | "set"; readonly item: Type }
  | { readonly kind: "tuple"; readonly items: readonly Type[] }
  | { readonly kind: "dictionary"; readonly key: Type; readonly value: Type }
  | { readonly kind: "event" | "call" }
);

/** The key of the property that tells the values of two enumerations, or two structures,
 * apart in their types. The property exists in types only. */
declare const valueBrand: unique symbol;

/** A value of an enumeration. Each value is one object, so values compare with `===`. The type
 * parameter names the enumeration, such as `"SpaceCenter.VesselSituation"`. */
export class RemoteEnum<E extends string = string> {
  declare readonly [valueBrand]?: E;
  /** The enumeration the value belongs to. */
  readonly enumeration: Enumeration;
  /** The name of the value, in lower camel case. */
  readonly name: string;
  /** The value's number. */
  readonly value: number;

  constructor(enumeration: Enumeration, name: string, value: number) {
    this.enumeration = enumeration;
    this.name = name;
    this.value = value;
    Object.freeze(this);
  }

  toString(): string {
    return `${this.enumeration.service}.${this.enumeration.name}.${this.name}`;
  }
}

/** A value of a flags enumeration, which holds any combination of the enumeration's values. Each
 * combination is one object, so values compare with `===`. */
export class RemoteFlags<E extends string = string> extends RemoteEnum<E> {
  /** The combination of the flags of this value and another. */
  union(other: RemoteFlags<E>): RemoteFlags<E> {
    return this.#combine(other, (a, b) => a | b);
  }

  /** The flags this value and another both hold. */
  intersection(other: RemoteFlags<E>): RemoteFlags<E> {
    return this.#combine(other, (a, b) => a & b);
  }

  /** This value without the flags of another. */
  difference(other: RemoteFlags<E>): RemoteFlags<E> {
    return this.#combine(other, (a, b) => a & ~b);
  }

  /** Whether this value holds every flag of another. */
  contains(other: RemoteFlags<E>): boolean {
    return (this.value & this.#operand(other)) === other.value;
  }

  #combine(other: RemoteFlags<E>, operation: (a: number, b: number) => number): RemoteFlags<E> {
    return this.enumeration.fromNumber(
      operation(this.value, this.#operand(other)),
    ) as RemoteFlags<E>;
  }

  #operand(other: RemoteFlags<E>): number {
    if (!(other instanceof RemoteFlags) || other.enumeration !== this.enumeration) {
      throw new TypeError(
        `${String(other)} is not a value of ${this.enumeration.service}.${this.enumeration.name}`,
      );
    }
    return other.value;
  }
}

/** An enumeration a service defines, with its values by name and by number. The values of a
 * flags enumeration are FlagsValues, and its combinations of them too. */
export class Enumeration {
  readonly service: string;
  readonly name: string;
  readonly flags: boolean;
  /** The values, by name in lower camel case. */
  readonly values: Readonly<Record<string, RemoteEnum>>;
  readonly #byNumber = new Map<number, RemoteEnum>();
  // The flags any declared value holds
  readonly #mask: number = 0;

  constructor(
    service: string,
    name: string,
    values: readonly { name: string; value: number }[],
    flags = false,
  ) {
    this.service = service;
    this.name = name;
    this.flags = flags;
    const cls = flags ? RemoteFlags : RemoteEnum;
    const byName: Record<string, RemoteEnum> = {};
    for (const x of values) {
      const value = new cls(this, memberName(x.name), x.value);
      byName[value.name] = value;
      this.#byNumber.set(x.value, value);
      this.#mask |= x.value;
    }
    this.values = Object.freeze(byName);
  }

  /** The value with the given number, or the combination of flags it holds. Throws an
   * EncodingError for a number the enumeration does not declare, or with a flag it does not
   * declare. */
  fromNumber(value: number): RemoteEnum {
    const result = this.#byNumber.get(value);
    if (result !== undefined) {
      return result;
    }
    if (!this.flags || (value & ~this.#mask) !== 0) {
      throw new EncodingError(`${this.service}.${this.name} has no value ${value}`);
    }
    // A combination is named by the single flags it holds
    const names = [...this.#byNumber.values()]
      .filter((x) => x.value !== 0 && (x.value & (x.value - 1)) === 0 && (value & x.value) !== 0)
      .map((x) => x.name);
    const combination = new RemoteFlags(this, names.join("|"), value);
    this.#byNumber.set(value, combination);
    return combination;
  }
}

/** A field of a structure, with the type the codec encodes it as. */
export interface Field {
  readonly name: string;
  readonly type: Type;
}

/** A field of a structure, by name. A deprecated field has the warning for a read of it. */
export interface FieldDeclaration {
  readonly name: string;
  readonly deprecation?: string;
}

/** The service, name and fields of a structure, and the class of its values. A generated module
 * declares one that every connection shares, where the server's definition matches it. */
export class StructDeclaration {
  readonly service: string;
  readonly name: string;
  /** The fields, in the order the structure declares them. */
  readonly fields: readonly FieldDeclaration[];
  /** Warns of a read of a deprecated field. */
  readonly warn: (message: string) => void;
  /** The class of the structure's values. */
  readonly valueClass: new (
    fields: Readonly<Record<string, unknown>>,
  ) => RemoteStruct;

  constructor(
    service: string,
    name: string,
    fields: readonly FieldDeclaration[],
    warn: (message: string) => void = () => {},
  ) {
    this.service = service;
    this.name = name;
    this.fields = Object.freeze([...fields]);
    this.warn = warn;
    const declaration = this;
    const cls = class extends RemoteStruct {
      constructor(values: Readonly<Record<string, unknown>>) {
        super(declaration, values);
      }
    };
    Object.defineProperty(cls, "name", { value: name });
    nameValue(cls, { kind: "struct", declaration: this });
    this.valueClass = cls;
  }

  /** Whether two declarations are of one structure with the same fields, as the declarations of
   * one server's structure are on every connection. */
  static same(a: StructDeclaration, b: StructDeclaration): boolean {
    return (
      a === b || (a.service === b.service && a.name === b.name && sameNames(a.fields, b.fields))
    );
  }
}

/** A structure a service defines, with the types of its fields. */
export class Struct {
  readonly declaration: StructDeclaration;
  /** The fields, in the order the structure declares them. */
  readonly fields: readonly Field[];

  constructor(declaration: StructDeclaration, fields: readonly Field[]) {
    this.declaration = declaration;
    this.fields = fields;
  }

  get service(): string {
    return this.declaration.service;
  }

  get name(): string {
    return this.declaration.name;
  }

  /** The class of the structure's values. */
  get valueClass(): new (
    fields: Readonly<Record<string, unknown>>,
  ) => RemoteStruct {
    return this.declaration.valueClass;
  }
}

/** The base class of the values of structures. A value is frozen, with a property for each
 * field of its structure in lower camel case. The type parameter names the structure, such as
 * `"SpaceCenter.BoundingBox"`. */
export class RemoteStruct<S extends string = string> {
  declare readonly [valueBrand]?: S;
  readonly #struct: StructDeclaration;
  readonly #values: Readonly<Record<string, unknown>>;

  constructor(struct: StructDeclaration, values: Readonly<Record<string, unknown>>) {
    this.#struct = struct;
    if (typeof values !== "object" || values === null) {
      throw new TypeError(`A ${struct.service}.${struct.name} needs an object of its fields`);
    }
    for (const key of Object.keys(values)) {
      if (!struct.fields.some((field) => field.name === key)) {
        throw new TypeError(`A ${struct.service}.${struct.name} has no field ${key}`);
      }
    }
    const copy: Record<string, unknown> = {};
    for (const field of struct.fields) {
      if (!(field.name in values)) {
        throw new TypeError(`A ${struct.service}.${struct.name} needs the field ${field.name}`);
      }
      const value = values[field.name];
      copy[field.name] = value;
      const { deprecation } = field;
      Object.defineProperty(
        this,
        field.name,
        deprecation === undefined
          ? { value, enumerable: true }
          : {
              get: () => {
                struct.warn(deprecation);
                return value;
              },
              enumerable: true,
            },
      );
    }
    this.#values = copy;
    Object.freeze(this);
  }

  /** The structure of a value. */
  static structOf(value: RemoteStruct): StructDeclaration {
    return value.#struct;
  }

  /** The value of a field, with no warning for a deprecated one. */
  static fieldOf(value: RemoteStruct, name: string): unknown {
    return value.#values[name];
  }
}

function sameNames(a: readonly { name: string }[], b: readonly { name: string }[]): boolean {
  return a.length === b.length && a.every((x, i) => x.name === b[i].name);
}

/** A type a client cannot use: a type code from a later version of the protocol, or a type that
 * names a class, enumeration or structure no service defines. */
export class UnknownTypeError extends Error {}

/** A parameter of a call, named in lower camel case. */
export interface CallParameter {
  readonly name: string;
  readonly type: Type;
  readonly optional: boolean;
}

/** The types of the parameters of a call, with the instance of a class member first, and the
 * type of its result. */
export interface CallTypes {
  readonly parameters: readonly CallParameter[];
  readonly result: Type | null;
}

/** A method, static method or property accessor, with the types of a call of its procedure. */
export interface Callable {
  readonly kind: MemberKind;
  readonly name: string;
  readonly definition: Deprecatable;
  /** The name of the procedure, as a call names it. */
  readonly procedure: string;
  readonly internal: boolean;
  /** Null for a member with a type the client cannot use. */
  readonly types: CallTypes | null;
}

/** The methods, of the given kind, and the property accessors of a service or class. An
 * instance member takes an instance of the given type first. */
export function callables(
  types: Types,
  methodKind: "method" | "static",
  methods: readonly Procedure[],
  properties: readonly Property[],
  instance?: ProtobufType,
): Callable[] {
  const result: Callable[] = methods.map((x) => ({
    kind: methodKind,
    name: x.name,
    definition: x,
    procedure: x.procedure,
    internal: x.internal,
    types: methodTypes(types, x, instance),
  }));
  for (const x of properties) {
    for (const [kind, accessor] of accessors(x)) {
      result.push({
        kind,
        name: x.name,
        definition: accessor,
        procedure: accessor.procedure,
        internal: false,
        types: accessorTypes(types, x, kind, instance),
      });
    }
  }
  return result;
}

/** The methods, static methods and property accessors of a class of a service. */
export function classCallables(types: Types, service: string, cls: Class): Callable[] {
  const instance = instanceType(service, cls.name);
  return [
    ...callables(types, "method", cls.methods, cls.properties, instance),
    ...callables(types, "static", cls.staticMethods, []),
  ];
}

/** The callables of a service and of its classes, each with the name of its class, or null
 * for a member of the service. */
export function serviceCallables(types: Types, service: Service): [string | null, Callable][] {
  const result: [string | null, Callable][] = callables(
    types,
    "method",
    service.procedures,
    service.properties,
  ).map((x) => [null, x]);
  for (const cls of service.classes) {
    result.push(
      ...classCallables(types, service.name, cls).map((x): [string, Callable] => [cls.name, x]),
    );
  }
  return result;
}

function methodTypes(types: Types, method: Procedure, instance?: ProtobufType): CallTypes | null {
  return knownTypes(() => ({
    parameters: [
      ...instanceParameter(types, instance),
      ...method.parameters.map((x) => ({
        name: camelCase(x.name),
        type: types.get(typed(x.type, `Parameter ${x.name}`)),
        optional: x.hasDefaultValue,
      })),
    ],
    result: method.returnType === undefined ? null : types.get(method.returnType),
  }));
}

function accessorTypes(
  types: Types,
  prop: Property,
  kind: "getter" | "setter",
  instance?: ProtobufType,
): CallTypes | null {
  return knownTypes(() => {
    const value = types.get(typed(prop.type, `Property ${prop.name}`));
    const parameters = instanceParameter(types, instance);
    return kind === "getter"
      ? { parameters, result: value }
      : {
          parameters: [...parameters, { name: "value", type: value, optional: false }],
          result: null,
        };
  });
}

function instanceParameter(types: Types, instance: ProtobufType | undefined): CallParameter[] {
  return instance === undefined
    ? []
    : [{ name: "this", type: types.get(instance), optional: false }];
}

function typed(type: ProtobufType | undefined, what: string): ProtobufType {
  if (type === undefined) {
    throw new UnknownTypeError(`${what} has no type`);
  }
  return type;
}

function knownTypes(build: () => CallTypes): CallTypes | null {
  try {
    return build();
  } catch (error) {
    if (error instanceof UnknownTypeError) {
      return null;
    }
    throw error;
  }
}

/** Service definitions the client cannot build its services from. */
export class MalformedDefinitionsError extends Error {}

const SCALARS: ReadonlyMap<TypeCode, ScalarKind> = new Map([
  [TypeCode.DOUBLE, "double"],
  [TypeCode.FLOAT, "float"],
  [TypeCode.SINT32, "sint32"],
  [TypeCode.SINT64, "sint64"],
  [TypeCode.UINT32, "uint32"],
  [TypeCode.UINT64, "uint64"],
  [TypeCode.BOOL, "bool"],
  [TypeCode.STRING, "string"],
  [TypeCode.BYTES, "bytes"],
]);

/** The types the services of a server define, and the types built from them. */
export class Types {
  readonly #classes = new Set<string>();
  // The base of each class, by qualified name. A base that no service defines is left out
  readonly #bases = new Map<string, string>();
  readonly #enumerations = new Map<string, Enumeration>();
  readonly #structs = new Map<string, Struct | null>();
  readonly #structDefinitions = new Map<string, Service["structs"][number]>();
  readonly #warn: (message: string) => void;

  /** The types of the given services. A read of a deprecated field of a structure calls
   * `warn`. */
  constructor(services: readonly Service[], warn: (message: string) => void = () => {}) {
    this.#warn = warn;
    for (const service of services) {
      for (const x of service.classes) {
        this.#classes.add(`${service.name}.${x.name}`);
      }
      for (const x of service.enumerations) {
        const declared = registered(service.name, x.name);
        const matches =
          declared?.kind === "enumeration" && sameValues(declared.enumeration, x.values, x.flags);
        this.#enumerations.set(
          `${service.name}.${x.name}`,
          matches ? declared.enumeration : new Enumeration(service.name, x.name, x.values, x.flags),
        );
      }
      for (const x of service.structs) {
        const key = `${service.name}.${x.name}`;
        if (this.#structDefinitions.has(key)) {
          throw new MalformedDefinitionsError(`Structure ${key} is defined twice`);
        }
        this.#structDefinitions.set(key, x);
      }
    }
    for (const service of services) {
      for (const x of service.classes) {
        const base = x.base === undefined ? "" : `${x.base.service}.${x.base.name}`;
        if (this.#classes.has(base)) {
          this.#bases.set(`${service.name}.${x.name}`, base);
        }
      }
    }
    for (const name of this.#bases.keys()) {
      const seen = new Set([name]);
      for (let x = this.#bases.get(name); x !== undefined; x = this.#bases.get(x)) {
        if (seen.has(x)) {
          throw new MalformedDefinitionsError(`Class ${name} derives from itself`);
        }
        seen.add(x);
      }
    }
  }

  /** The base of a class, given by its qualified name, or undefined for none. */
  base(name: string): string | undefined {
    return this.#bases.get(name);
  }

  /** The bases of a class, given by its qualified name, nearest first. */
  *ancestors(name: string): Generator<string> {
    for (let x = this.#bases.get(name); x !== undefined; x = this.#bases.get(x)) {
      yield x;
    }
  }

  /** The classes the services define that have a base, by qualified name. */
  derivedClasses(): IterableIterator<string> {
    return this.#bases.keys();
  }

  /** Whether a class is a class, given by its qualified name, or derives from it. */
  derives(name: string, base: string): boolean {
    return name === base || [...this.ancestors(name)].includes(base);
  }

  /** The type for a protobuf type. Throws an UnknownTypeError for a type the client cannot
   * use, and a MalformedDefinitionsError for a malformed one. */
  get(type: ProtobufType): Type {
    const nullable = type.nullable;
    const scalar = SCALARS.get(type.code);
    if (scalar !== undefined) {
      return { kind: scalar, nullable };
    }
    const key = `${type.service}.${type.name}`;
    switch (type.code) {
      case TypeCode.EVENT:
        return { kind: "event", nullable };
      case TypeCode.PROCEDURE_CALL:
        return { kind: "call", nullable };
      case TypeCode.CLASS:
        if (!this.#classes.has(key)) {
          throw new UnknownTypeError(`No class ${key}`);
        }
        return { kind: "class", service: type.service, name: type.name, nullable };
      case TypeCode.ENUMERATION: {
        const enumeration = this.#enumerations.get(key);
        if (enumeration === undefined) {
          throw new UnknownTypeError(`No enumeration ${key}`);
        }
        return { kind: "enumeration", enumeration, nullable };
      }
      case TypeCode.STRUCT:
        return { kind: "struct", struct: this.struct(key), nullable };
      case TypeCode.LIST:
      case TypeCode.SET:
        return {
          kind: type.code === TypeCode.LIST ? "list" : "set",
          item: this.get(this.#item(type, 0, 1)),
          nullable,
        };
      case TypeCode.TUPLE:
        return { kind: "tuple", items: type.types.map((x) => this.get(x)), nullable };
      case TypeCode.DICTIONARY:
        return {
          kind: "dictionary",
          key: this.get(this.#item(type, 0, 2)),
          value: this.get(this.#item(type, 1, 2)),
          nullable,
        };
      default:
        throw new UnknownTypeError(`Unknown type code ${type.code}`);
    }
  }

  /** The structure with the given key, `Service.Name`. A structure with a field of a type the
   * client cannot use is unusable too. */
  struct(key: string): Struct {
    const known = this.#structs.get(key);
    if (known === null) {
      throw new UnknownTypeError(`Structure ${key} has a field of an unknown type`);
    }
    if (known !== undefined) {
      return known;
    }
    const definition = this.#structDefinitions.get(key);
    if (definition === undefined) {
      throw new UnknownTypeError(`No structure ${key}`);
    }
    const service = key.slice(0, key.indexOf("."));
    const names = definition.fields.map((field) => {
      const name = memberName(field.name);
      const qualified = `${service}.${typeName(definition.name)}.${name}`;
      return { name, deprecation: deprecationMessage(field, service, qualified) };
    });
    const declared = registered(service, definition.name);
    const declaration =
      declared?.kind === "struct" && sameNames(declared.declaration.fields, names)
        ? declared.declaration
        : new StructDeclaration(service, definition.name, names, this.#warn);
    const fields: Field[] = [];
    const struct = new Struct(declaration, fields);
    // Registered before its fields, as a field can name the structure it belongs to
    this.#structs.set(key, struct);
    try {
      for (const field of definition.fields) {
        if (field.type === undefined) {
          throw new UnknownTypeError(`Field ${field.name} of ${key} has no type`);
        }
        fields.push({ name: memberName(field.name), type: this.get(field.type) });
      }
    } catch (error) {
      this.#structs.set(key, null);
      throw error;
    }
    Object.freeze(fields);
    return struct;
  }

  /** The enumeration with the given service and name, or undefined. */
  enumeration(service: string, name: string): Enumeration | undefined {
    return this.#enumerations.get(`${service}.${name}`);
  }

  #item(type: ProtobufType, index: number, count: number): ProtobufType {
    if (type.types.length !== count) {
      throw new MalformedDefinitionsError(`A collection type has ${type.types.length} item types`);
    }
    return type.types[index];
  }
}

/** Whether an enumeration has the given values, by name in lower camel case and by number. */
function sameValues(
  enumeration: Enumeration,
  values: readonly { name: string; value: number }[],
  flags: boolean,
): boolean {
  const declared = Object.values(enumeration.values);
  return (
    enumeration.flags === flags &&
    declared.length === values.length &&
    values.every((x) => enumeration.values[memberName(x.name)]?.value === x.value)
  );
}
