use krpc::Options;
use krpc::krpc::Krpc;

fn main() -> krpc::Result<()> {
    let options = Options::new().name("My Example Program");
    let conn = krpc::Connection::connect(options)?;
    let status = Krpc::new(&conn).get_status()?;
    println!("{}", status.version);
    conn.close()?;
    Ok(())
}
