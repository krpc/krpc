import { connect } from "@krpc-org/krpc";

const conn = await connect();
const spaceCenter = conn.spaceCenter;
// [docs]
const vessel = await (await spaceCenter.getEditor()).getVessel();
const parts = await vessel.getParts();
for (const bay of await parts.getCargoBays()) {
  await bay.setOpen(true);
  console.log(await (await bay.getPart()).getTitle());
}
// [/docs]
await conn.close();
