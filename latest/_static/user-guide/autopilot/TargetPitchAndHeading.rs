use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let ap = vessel.auto_pilot()?;
    let frame = vessel.surface_reference_frame()?;
    ap.set_reference_frame(&frame)?;
    // 80 degrees above the horizon, facing east
    ap.target_pitch_and_heading(80.0, 90.0)?;
    ap.set_engaged(true)?;
    // blocks until the vessel has settled on the target
    ap.wait(None)?;
    ap.set_engaged(false)?;
    // [/docs]
    Ok(())
}
