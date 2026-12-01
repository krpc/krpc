// The objects of classes derived from a base class, as a connection caches and compares them
import assert from "node:assert/strict";
import { describe, it } from "node:test";
import { deriveClass, ObjectCache, RemoteObject } from "../dist/objects.js";
import { name } from "../dist/registry.js";

/** A class as a connection builds one, with the connection's cache. */
function remoteClass(cache: ObjectCache, service: string, className: string) {
  const cls = class extends RemoteObject {
    constructor(id: bigint) {
      super(cache, service, className, id);
    }
  };
  name(cls, { kind: "class", service, name: className });
  return cls;
}

/** The classes of one connection: Circle derives from Shape, and Other from neither. */
function classes() {
  const cache = new ObjectCache();
  const Shape = remoteClass(cache, "TestService", "Shape");
  const Circle = remoteClass(cache, "TestService", "Circle");
  const Other = remoteClass(cache, "TestService", "Other");
  deriveClass(Circle, Shape);
  return { Shape, Circle, Other };
}

describe("objects", () => {
  it("gives the cached object of a derived class for its base class", () => {
    const { Shape, Circle } = classes();
    const circle = new Circle(1n);
    assert.equal(new Shape(1n), circle);
  });

  it("moves a cached object of a base class to the derived class", () => {
    const { Shape, Circle } = classes();
    const shape = new Shape(1n);
    assert.equal(new Circle(1n), shape);
    assert.ok(shape instanceof Circle);
    assert.ok(RemoteObject.isInstance(shape, "TestService", "Circle"));
    assert.equal(String(shape), "TestService.Circle<1>");
  });

  it("checks an object against its class and its base classes", () => {
    const { Circle } = classes();
    const circle = new Circle(1n);
    assert.ok(RemoteObject.isInstance(circle, "TestService", "Circle"));
    assert.ok(RemoteObject.isInstance(circle, "TestService", "Shape"));
    assert.ok(!RemoteObject.isInstance(circle, "TestService", "Other"));
  });

  it("compares objects of a class and its base class across connections", () => {
    const a = classes();
    const b = classes();
    const circle = new a.Circle(1n);
    assert.ok(RemoteObject.sameObject(circle, new b.Shape(1n)));
    assert.ok(RemoteObject.sameObject(new b.Shape(1n), circle));
    assert.ok(!RemoteObject.sameObject(circle, new b.Other(1n)));
    assert.ok(!RemoteObject.sameObject(circle, new b.Circle(2n)));
  });
});
