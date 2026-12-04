import { namedOf } from "./registry.js";

/** The objects of one connection, by id. A connection holds one object per id, so two results
 * for one server object are the same object, and compare with `===`. */
export class ObjectCache {
  readonly #objects = new Map<bigint, WeakRef<RemoteObject>>();
  readonly #registry = new FinalizationRegistry<bigint>((id) => {
    if (this.#objects.get(id)?.deref() === undefined) {
      this.#objects.delete(id);
    }
  });

  get(id: bigint): RemoteObject | undefined {
    return this.#objects.get(id)?.deref();
  }

  add(id: bigint, obj: RemoteObject): void {
    this.#objects.set(id, new WeakRef(obj));
    this.#registry.register(obj, id);
  }
}

/** The key of the property that tells the objects of two classes apart in their types. The
 * property exists in types only. */
declare const classBrand: unique symbol;

/** The brand of a class named C with the base classes A: the class's own name maps to boolean,
 * and each base's name to true. The brand of a class is then a subtype of the brand of each of
 * its bases. */
export type Brand<C extends string, A extends string> = {
  readonly [K in C | A]: K extends C ? boolean : true;
};

/** The brand a type holds under the key K. */
export type BrandAt<T, K extends PropertyKey> = T extends { readonly [P in K]?: infer B }
  ? NonNullable<B>
  : never;

/** The name a brand gives its own class, the one key that maps to boolean. */
export type BrandName<B> = { [K in keyof B]: boolean extends B[K] ? K : never }[keyof B];

/** The name of the class of an object type, such as `"SpaceCenter.Vessel"`. */
export type ClassName<T> = BrandName<BrandAt<T, typeof classBrand>>;

/** The type of an object of class C, derived from the class of the object type B. */
export type DerivedObject<B extends RemoteObject, C extends string> = Omit<B, typeof classBrand> &
  RemoteObject<C, keyof BrandAt<B, typeof classBrand> & string>;

/** Derives a class from its base class, so its objects have the members of the base class. The
 * constructor of the class does not change. */
export function deriveClass(
  cls: abstract new (...args: never[]) => RemoteObject,
  base: abstract new (...args: never[]) => RemoteObject,
): void {
  Object.setPrototypeOf(cls.prototype, base.prototype);
}

/** The base class of the classes of a server's services. An instance stands for an object on
 * the server, by its id. The first type parameter names the class, such as
 * `"SpaceCenter.Vessel"`, and the second its base classes. */
export class RemoteObject<C extends string = string, A extends string = never> {
  declare readonly [classBrand]?: Brand<C, A>;
  // Assigned only for a new object, as the constructor returns the cached one for a known id
  readonly #id!: bigint;
  #service!: string;
  #className!: string;

  /** The object of the class with the given id, from the connection's cache when it holds
   * one. A cached object of a base class of the class becomes an object of the class. */
  constructor(cache: ObjectCache, service: string, className: string, id: bigint) {
    const existing = cache.get(id);
    if (existing !== undefined) {
      if (RemoteObject.#derivesFrom(existing, service, className)) {
        // biome-ignore lint/correctness/noConstructorReturn: objects are interned by id
        return existing as RemoteObject<C, A>;
      }
      if (new.target.prototype instanceof existing.constructor) {
        Object.setPrototypeOf(existing, new.target.prototype);
        existing.#service = service;
        existing.#className = className;
        // biome-ignore lint/correctness/noConstructorReturn: objects are interned by id
        return existing as RemoteObject<C, A>;
      }
    }
    this.#id = id;
    this.#service = service;
    this.#className = className;
    cache.add(id, this);
  }

  /** Whether the class of an object, or one of its base classes, has a service and name. */
  static #derivesFrom(obj: RemoteObject, service: string, name: string): boolean {
    if (obj.#service === service && obj.#className === name) {
      return true;
    }
    let proto: object | null = Object.getPrototypeOf(obj);
    while (proto !== null && proto !== RemoteObject.prototype) {
      const x = namedOf((proto as { constructor: unknown }).constructor);
      if (x?.kind === "class" && x.service === service && x.name === name) {
        return true;
      }
      proto = Object.getPrototypeOf(proto);
    }
    return false;
  }

  /** The server's id for an object. */
  static idOf(obj: RemoteObject): bigint {
    return obj.#id;
  }

  /** The service and name of an object's class. */
  static classOf(obj: RemoteObject): { readonly service: string; readonly name: string } {
    return { service: obj.#service, name: obj.#className };
  }

  /** Whether two objects stand for one server object: objects with one id, the class of one
   * being the class of the other or derived from it, from any connection. */
  static sameObject(a: RemoteObject, b: RemoteObject): boolean {
    return (
      a.#id === b.#id &&
      (RemoteObject.#derivesFrom(a, b.#service, b.#className) ||
        RemoteObject.#derivesFrom(b, a.#service, a.#className))
    );
  }

  /** Whether an object is an instance of the class of the given service and name, or of a class
   * derived from it, from any connection. */
  static isInstance(obj: unknown, service: string, className: string): obj is RemoteObject {
    return obj instanceof RemoteObject && RemoteObject.#derivesFrom(obj, service, className);
  }

  toString(): string {
    return `${this.#service}.${this.#className}<${this.#id}>`;
  }
}

/** The key of the property that tells the services apart in their types. The property exists in
 * types only. */
declare const serviceBrand: unique symbol;

/** The base class of a server's services. A connection has one instance of it per service. The
 * type parameter names the service, such as `"SpaceCenter"`. */
export class RemoteService<S extends string = string> {
  declare readonly [serviceBrand]?: S;
}

/** The server's id for an object. Throws a TypeError for a value that is not an object of a
 * service's class, such as null. */
export function getObjectId(obj: RemoteObject): bigint {
  if (!(obj instanceof RemoteObject)) {
    throw new TypeError(`${String(obj)} is not an object of a service's class`);
  }
  return RemoteObject.idOf(obj);
}
