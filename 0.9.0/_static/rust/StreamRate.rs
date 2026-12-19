use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let altitude = vessel.flight(None)?.mean_altitude_call().stream()?;
    // Update the stream at most 10 times a second
    altitude.set_rate(10.0)?;
    Ok(())
}
