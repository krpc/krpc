use krpc::space_center::{ReferenceFrame, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let bodies = space_center.bodies()?;
    let body = &bodies["Kerbin"];
    let density = body.ocean_density()?;
    let gravity = body.surface_gravity()?;
    // [docs]
    let editor = space_center.editor()?;
    let vessel = editor.vessel()?;
    let vessel_frame = vessel.reference_frame()?;
    let flight = vessel.flight(Some(Some(&vessel_frame)))?;
    // The vessel frame's z axis points out of the bottom, so up is its
    // -z axis
    let side = 0.5_f64.sqrt();
    let rotation = [0.0, side, 0.0, side];
    let surface = ReferenceFrame::create_relative(
        &conn,
        &vessel_frame,
        None,
        Some(rotation),
        None,
        None,
    )?;
    flight.set_surface_reference_frame(&surface)?;
    let torque = flight.buoyant_torque_at(density, gravity)?;
    // [/docs]
    println!(
        "Torque = ({:.0}, {:.0}, {:.0}) N m",
        torque[0], torque[1], torque[2]
    );
    Ok(())
}
