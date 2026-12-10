import { create } from "@bufbuild/protobuf";
import {
  type Accessor,
  type Procedure,
  type Property,
  type Type,
  Type_TypeCode as TypeCode,
  TypeSchema,
} from "./schema/krpc_pb.js";

/** The kind of member a call reaches. */
export type MemberKind = "method" | "static" | "getter" | "setter";

/** The getter and setter of a property, with the kind of each. */
export function accessors(prop: Property): ["getter" | "setter", Accessor][] {
  const result: ["getter" | "setter", Accessor][] = [];
  if (prop.getter !== undefined) {
    result.push(["getter", prop.getter]);
  }
  if (prop.setter !== undefined) {
    result.push(["setter", prop.setter]);
  }
  return result;
}

/** The type of an instance of a class, the first parameter of a call of its instance members. */
export function instanceType(service: string, name: string): Type {
  return create(TypeSchema, { code: TypeCode.CLASS, service, name });
}

/** The methods, static methods and property accessors of a service or class. */
export function procedures(
  methods: readonly Procedure[],
  statics: readonly Procedure[],
  properties: readonly Property[],
): (Procedure | Accessor)[] {
  const result: (Procedure | Accessor)[] = [...methods, ...statics];
  for (const prop of properties) {
    result.push(...accessors(prop).map(([, x]) => x));
  }
  return result;
}
