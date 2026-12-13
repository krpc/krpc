use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    // Launch without recovering the vessel on the launch pad
    space_center.launch_vessel_from_vab("My Rocket", Some(false))?;
    // Read the flight in the frame of the body the vessel orbits
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    let flight_info = vessel.flight(Some(Some(&frame)))?;
    println!("{:?}", flight_info.velocity()?);
    Ok(())
}
