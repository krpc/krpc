use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Navball directions");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let ap = vessel.auto_pilot()?;
    ap.set_reference_frame(&vessel.surface_reference_frame()?)?;
    ap.set_engaged(true)?;
    let point = |direction: [f64; 3]| -> krpc::Result<()> {
        ap.set_target_direction(direction)?;
        ap.wait(None)
    };
    // Point the vessel north on the navball, with a pitch of 0 degrees
    point([0.0, 1.0, 0.0])?;
    // Point the vessel vertically upwards on the navball
    point([1.0, 0.0, 0.0])?;
    // Point the vessel west (heading of 270 degrees),
    // with a pitch of 0 degrees
    point([0.0, 0.0, -1.0])?;
    ap.set_engaged(false)?;
    Ok(())
}
