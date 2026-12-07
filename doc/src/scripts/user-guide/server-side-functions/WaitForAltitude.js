import { connect, waitTicks, waitUntil } from "@krpc-org/krpc";

const conn = await connect();
const vessel = await conn.spaceCenter.getActiveVessel();
const flight = await vessel.flight();
// [docs]
const altitude = await conn.run(
  ({ flight, waitTicks, waitUntil }) => {
    // Wait on the server for the vessel to climb past 1000 m
    waitUntil(() => flight.meanAltitude > 1000);
    // Then wait 50 physics ticks, one second of game time
    waitTicks(50);
    return flight.meanAltitude;
  },
  { flight, waitTicks, waitUntil },
);
console.log(`Altitude a second after 1000m: ${altitude.toFixed(0)}m`);
// [/docs]
