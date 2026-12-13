use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    for parachute in parts.parachutes()? {
        parachute.deploy()?;
    }
    Ok(())
}
