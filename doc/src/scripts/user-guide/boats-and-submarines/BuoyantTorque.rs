use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let body = vessel.orbit()?.body()?;
    let frame = vessel.surface_reference_frame()?;
    let flight = vessel.flight(Some(Some(&frame)))?;
    let density = body.ocean_density()?;
    let gravity = body.surface_gravity()?;
    // [docs]
    let torque = flight.buoyant_torque_at(density, gravity)?;
    // [/docs]
    println!(
        "Torque = ({:.0}, {:.0}, {:.0}) N m",
        torque[0], torque[1], torque[2]
    );
    Ok(())
}
