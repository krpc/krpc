import { connect } from "@krpc-org/krpc";

const conn = await connect();
const { Expression } = conn.krpc;
const vessel = await conn.spaceCenter.getActiveVessel();
const flight = await vessel.flight();
const meanAltitude = conn.getCall(() => flight.getMeanAltitude());
// [docs]
// Wait until the vessel climbs past 1000 m, then read its altitude
const altitude = await Expression.call(meanAltitude);
const expr = await Expression.block([
  await Expression.waitUntil(
    await Expression.greaterThan(
      altitude,
      await Expression.constantDouble(1000),
    ),
    await Expression.constantInt(0),
  ),
  altitude,
]);
console.log(await conn.run(expr));
// [/docs]
