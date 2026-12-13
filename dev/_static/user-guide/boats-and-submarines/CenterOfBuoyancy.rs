use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let frame = vessel.surface_reference_frame()?;
    let flight = vessel.flight(Some(Some(&frame)))?;
    // None while the vessel is out of the water
    let center_of_buoyancy = flight.center_of_buoyancy()?;
    let center_of_mass = flight.center_of_mass()?;
    // [/docs]
    if let Some(center_of_buoyancy) = center_of_buoyancy {
        println!(
            "Trim north = {:.2} m, east = {:.2} m",
            center_of_buoyancy[1] - center_of_mass[1],
            center_of_buoyancy[2] - center_of_mass[2]
        );
    }
    Ok(())
}
