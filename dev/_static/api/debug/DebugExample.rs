use krpc::debug::Debug;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Debug Example");
    let conn = krpc::Connection::connect(options)?;
    Debug::new(&conn).set_infinite_propellant(true)?;
    Ok(())
}
