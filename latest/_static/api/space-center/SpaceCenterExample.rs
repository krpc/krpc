use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("SpaceCenter Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    println!("{}", vessel.name()?);
    Ok(())
}
