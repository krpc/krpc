use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let ap = vessel.auto_pilot()?;
    let frame = vessel.surface_reference_frame()?;
    ap.set_reference_frame(&frame)?;
    // start pointing straight up
    ap.target_pitch_and_heading(90.0, 90.0)?;
    ap.set_engaged(true)?;
    ap.wait(None)?;
    // ease a 10 degree pitch-over, 90 to 80, in over 20 seconds
    ap.set_target_smoothing_time(20.0)?;
    ap.target_pitch_and_heading(80.0, 90.0)?;
    // returns once the 80 degree target is reached
    ap.wait(None)?;
    // [/docs]
    Ok(())
}
