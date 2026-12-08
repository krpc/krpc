use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Buoyancy Trim");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let body = vessel.orbit()?.body()?;
    if !body.has_ocean()? {
        eprintln!("{} has no ocean", body.name()?);
        std::process::exit(1);
    }
    let frame = vessel.surface_reference_frame()?;
    let flight = vessel.flight(Some(Some(&frame)))?;
    // The fully submerged figures, which do not depend on where the
    // vessel is
    let density = body.ocean_density()?;
    let gravity = body.surface_gravity()?;
    let buoyancy = flight.buoyant_force_at(density, gravity)?;
    let torque = flight.buoyant_torque_at(density, gravity)?;
    let weight = f64::from(vessel.mass()?) * gravity;
    let torque_size = torque.iter().map(|x| x * x).sum::<f64>().sqrt();
    let displacement = flight.displacement()?;
    println!("Displacement:  {displacement:.1} m^3");
    println!("Buoyancy:      {buoyancy:.0} N fully submerged");
    println!("Weight:        {weight:.0} N");
    println!("Floats:        {}", buoyancy > weight);
    println!("Torque:        {torque_size:.0} N m fully submerged");
    // The trim, read in the surface reference frame. Its x axis points
    // up, so the y and z axes span the horizontal. A horizontal offset
    // between the two centers tips the hull until they line up again.
    let Some(center_of_buoyancy) = flight.center_of_buoyancy()? else {
        println!("Trim:          vessel is out of the water");
        return Ok(());
    };
    let center_of_mass = flight.center_of_mass()?;
    let submerged = flight.submerged_portion()?;
    let north = center_of_buoyancy[1] - center_of_mass[1];
    let east = center_of_buoyancy[2] - center_of_mass[2];
    println!("Submerged:     {:.0}%", 100.0 * submerged);
    println!("Trim:          {:.2} m horizontally", north.hypot(east));
    println!("Trim north:    {north:+.2} m");
    println!("Trim east:     {east:+.2} m");
    Ok(())
}
