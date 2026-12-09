// The services a connection builds from the server's definitions
import assert from "node:assert/strict";
import { describe, it } from "node:test";
import { create } from "@bufbuild/protobuf";
import { type CallTemplate, messageOf } from "../dist/calls.js";
import { buildConnection } from "../dist/connection.js";
import { type Service, ServiceSchema, Type_TypeCode } from "../dist/schema/krpc_pb.js";
import type { Session } from "../dist/session.js";
import { MalformedDefinitionsError } from "../dist/types.js";

/** A service of classes, each with a Describe method, from their names and bases, and the
 * reasons the deprecated ones give. The Describe of each class in deprecatedMembers is
 * deprecated too. */
function service(
  classes: [name: string, base: string, reason?: string][],
  deprecatedMembers: string[] = [],
): Service {
  return create(ServiceSchema, {
    id: 1,
    name: "ServiceA",
    classes: classes.map(([name, base, reason], index) => {
      const [baseService = "", baseName = ""] = base.split(".");
      return {
        id: index + 1,
        name,
        baseType:
          base === ""
            ? undefined
            : { code: Type_TypeCode.CLASS, service: baseService, name: baseName },
        deprecated: reason !== undefined,
        deprecatedReason: reason ?? "",
        methods: [
          {
            name: "Describe",
            procedure: `${name}_Describe`,
            returnType: { code: Type_TypeCode.STRING },
            deprecated: deprecatedMembers.includes(name),
            deprecatedReason: deprecatedMembers.includes(name) ? "Use Name" : "",
          },
        ],
      };
    }),
  });
}

/** A session that answers each call with an empty string. */
function fakeSession(): Session {
  return {
    streams: undefined,
    call: () => Promise.resolve({ value: new Uint8Array([0]) }),
  } as unknown as Session;
}

/** The deprecation warnings calling Describe on an object of a class gives, on a connection of
 * its own, as a message warns once per connection. */
async function warningsOf(definitions: Service, name: string): Promise<string[]> {
  const connection = buildConnection(fakeSession(), [definitions]) as unknown as Record<
    string,
    Record<string, new (id: bigint) => { describe(): Promise<string> }>
  >;
  const cls = connection.serviceA?.[name];
  assert.ok(cls !== undefined);
  const warnings: string[] = [];
  const emitWarning = process.emitWarning;
  process.emitWarning = ((message: string) => {
    warnings.push(message);
  }) as typeof process.emitWarning;
  try {
    await new cls(1n).describe();
  } finally {
    process.emitWarning = emitWarning;
  }
  return warnings;
}

/** The deprecation warnings and the procedure of the call template of Describe, reached through
 * a class, on a connection of its own. */
function templateOf(definitions: Service, name: string): { warnings: string[]; procedure: string } {
  const connection = buildConnection(fakeSession(), [definitions]) as unknown as {
    getCallTemplate(member: unknown): CallTemplate;
    serviceA: Record<string, { prototype: Record<string, unknown> }>;
  };
  const cls = connection.serviceA[name];
  assert.ok(cls !== undefined);
  const warnings: string[] = [];
  const emitWarning = process.emitWarning;
  process.emitWarning = ((message: string) => {
    warnings.push(message);
  }) as typeof process.emitWarning;
  try {
    const { procedure } = messageOf(connection.getCallTemplate(cls.prototype.describe));
    return { warnings, procedure };
  } finally {
    process.emitWarning = emitWarning;
  }
}

describe("definitions", () => {
  it("warns of a member a deprecated class inherits as a member of that class only", async () => {
    // Shape <- Circle (deprecated) <- Ring, and Circle <- Oval (deprecated) <- Ellipse
    const definitions = service([
      ["Shape", ""],
      ["Circle", "ServiceA.Shape", "Use Shape"],
      ["Ring", "ServiceA.Circle"],
      ["Oval", "ServiceA.Circle", "Use Ellipse"],
      ["Ellipse", "ServiceA.Oval"],
    ]);
    assert.deepEqual(await warningsOf(definitions, "Circle"), [
      "ServiceA.Circle.describe is deprecated: Use Shape",
    ]);
    assert.deepEqual(await warningsOf(definitions, "Ring"), []);
    assert.deepEqual(await warningsOf(definitions, "Shape"), []);
    assert.deepEqual(await warningsOf(definitions, "Oval"), [
      "ServiceA.Oval.describe is deprecated: Use Ellipse",
    ]);
    assert.deepEqual(await warningsOf(definitions, "Ellipse"), []);
    assert.deepEqual(templateOf(definitions, "Circle"), {
      warnings: ["ServiceA.Circle.describe is deprecated: Use Shape"],
      procedure: "Shape_Describe",
    });
    assert.deepEqual(templateOf(definitions, "Ring"), {
      warnings: [],
      procedure: "Shape_Describe",
    });
    assert.deepEqual(templateOf(definitions, "Oval"), {
      warnings: ["ServiceA.Oval.describe is deprecated: Use Ellipse"],
      procedure: "Shape_Describe",
    });
    assert.deepEqual(templateOf(definitions, "Ellipse"), {
      warnings: [],
      procedure: "Shape_Describe",
    });
  });

  it("warns of a deprecated member below a deprecated class as the member", async () => {
    // Shape <- Circle (deprecated) <- Ring, with Shape's Describe deprecated
    const definitions = service(
      [
        ["Shape", ""],
        ["Circle", "ServiceA.Shape", "Use Shape"],
        ["Ring", "ServiceA.Circle"],
      ],
      ["Shape"],
    );
    assert.deepEqual(await warningsOf(definitions, "Shape"), [
      "ServiceA.Shape.describe is deprecated: Use Name",
    ]);
    assert.deepEqual(await warningsOf(definitions, "Ring"), [
      "ServiceA.Shape.describe is deprecated: Use Name",
    ]);
    assert.deepEqual(templateOf(definitions, "Ring"), {
      warnings: ["ServiceA.Shape.describe is deprecated: Use Name"],
      procedure: "Shape_Describe",
    });
    assert.deepEqual(templateOf(definitions, "Circle"), {
      warnings: ["ServiceA.Circle.describe is deprecated: Use Shape"],
      procedure: "Shape_Describe",
    });
  });

  it("rejects a class that derives from itself", () => {
    const definitions = service([
      ["Shape", "ServiceA.Circle"],
      ["Circle", "ServiceA.Shape"],
    ]);
    assert.throws(
      () => buildConnection(fakeSession(), [definitions]),
      (error: unknown) =>
        error instanceof MalformedDefinitionsError && /derives from itself/.test(error.message),
    );
  });
});
