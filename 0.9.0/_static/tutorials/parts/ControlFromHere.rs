use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    let ports = parts.with_title("Clamp-O-Tron Docking Port")?;
    parts.set_controlling(Some(&ports[0]))?;
    Ok(())
}
