use krpc::krpc::Krpc;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect_local(krpc::Options::new())?;
    let status = Krpc::new(&conn).get_status()?;
    println!("{}", status.version);
    Ok(())
}
