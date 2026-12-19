use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let body = vessel.orbit()?.body()?;
    let flight = vessel.flight(None)?;
    let displacement = flight.displacement()?;
    let density = body.ocean_density()?;
    let gravity = body.surface_gravity()?;
    let buoyancy = flight.buoyant_force_at(density, gravity)?;
    // [/docs]
    println!(
        "Displacement = {displacement:.1} m^3, buoyancy = {buoyancy:.0} N"
    );
    Ok(())
}
