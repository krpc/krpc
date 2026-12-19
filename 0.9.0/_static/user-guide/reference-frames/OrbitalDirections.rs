use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Orbital directions");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let ap = vessel.auto_pilot()?;
    ap.set_reference_frame(&vessel.orbital_reference_frame()?)?;
    ap.set_engaged(true)?;
    let point = |direction: [f64; 3]| -> krpc::Result<()> {
        ap.set_target_direction(direction)?;
        ap.wait(None)
    };
    // Point the vessel in the prograde direction
    point([0.0, 1.0, 0.0])?;
    // Point the vessel in the orbit normal direction
    point([0.0, 0.0, 1.0])?;
    // Point the vessel in the orbit radial direction
    point([-1.0, 0.0, 0.0])?;
    ap.set_engaged(false)?;
    Ok(())
}
