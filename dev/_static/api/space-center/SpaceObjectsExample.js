import { connect } from "@krpc-org/krpc";

const conn = await connect({ name: "Space Objects Example" });
for (const vessel of await conn.spaceCenter.getSpaceObjects()) {
  const spaceObject = await vessel.getSpaceObject();
  if (!(await spaceObject.getTracked())) {
    await spaceObject.startTracking();
    console.log("Tracking", await vessel.getName());
  }
}
await conn.close();
