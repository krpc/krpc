use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let ap = vessel.auto_pilot()?;
    let frame = vessel.surface_reference_frame()?;
    ap.set_reference_frame(&frame)?;
    // north, in the surface frame, off the flight path
    let up = [0.0, 1.0, 0.0];
    // straight up at the pad, roof toward north
    ap.set_direction_and_up([1.0, 0.0, 0.0], up, None)?;
    ap.set_engaged(true)?;
    ap.wait(None)?;
    // ease over to the eastern horizon; roll stays defined through vertical
    for i in 1..=90 {
        let pitch = f64::from(90 - i).to_radians(); // 89 down to 0 degrees
        let direction = [pitch.sin(), 0.0, pitch.cos()];
        ap.set_direction_and_up(direction, up, None)?;
        ap.wait(None)?;
    }
    // [/docs]
    Ok(())
}
