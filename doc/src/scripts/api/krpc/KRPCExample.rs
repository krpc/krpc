use krpc::krpc::Krpc;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("KRPC Example");
    let conn = krpc::Connection::connect(options)?;
    println!("{}", Krpc::new(&conn).get_status()?.version);
    Ok(())
}
