use krpc::krpc::ArgumentError;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    match space_center.load("missing") {
        Ok(()) => println!("Loaded the save"),
        Err(e) if e.is::<ArgumentError>() => {
            println!("Failed to load the save: {e}")
        }
        Err(e) => return Err(e),
    }
    Ok(())
}
