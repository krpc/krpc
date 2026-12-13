use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Surface prograde");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let ap = vessel.auto_pilot()?;
    ap.set_reference_frame(&vessel.surface_velocity_reference_frame()?)?;
    ap.set_target_direction([0.0, 1.0, 0.0])?;
    ap.set_engaged(true)?;
    ap.wait(None)?;
    ap.set_engaged(false)?;
    Ok(())
}
