use krpc::Options;
use krpc::krpc::Krpc;

fn main() -> krpc::Result<()> {
    let options = Options::new()
        .name("My Example Program")
        .address("192.168.1.10")
        .port(1000);
    let conn = krpc::Connection::connect(options)?;
    let status = Krpc::new(&conn).get_status()?;
    println!("{}", status.version);
    Ok(())
}
