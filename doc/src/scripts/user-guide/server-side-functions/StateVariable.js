import { connect } from "@krpc-org/krpc";

const conn = await connect();
const vessel = await conn.spaceCenter.getActiveVessel();
const Expression = conn.krpc.Expression;

// [docs]
// let updates = 0, kept from one evaluation to the next
const updates = await Expression.stateVariable(
  "updates",
  await Expression.constantInt(0),
);
// if (vessel.thrust > 0) updates += 1;
// return updates;
const thrust = await Expression.call(
  conn.getCall(() => vessel.getThrust()),
);
const counter = await Expression.block([
  await Expression.ifThen(
    await Expression.greaterThan(thrust, await Expression.constantFloat(0)),
    await Expression.assign(
      updates,
      await Expression.add(updates, await Expression.constantInt(1)),
    ),
  ),
  updates,
]);

/** @type {import("@krpc-org/krpc").Stream<number>} */
const stream = await conn.addStream(counter);
// [/docs]
stream.addCallback((x) =>
  console.log(`Updates with the engines firing: ${x}`),
);
