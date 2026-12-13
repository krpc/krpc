use krpc::krpc::ObjectDestroyedError;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let all = vessel.parts()?.all()?;
    let part = &all[0];
    // [docs]
    match part.temperature() {
        Err(e) if e.is::<ObjectDestroyedError>() => {
            println!("that part is gone")
        }
        Err(e) => return Err(e),
        Ok(temperature) => println!("{temperature}"),
    }
    // [/docs]
    Ok(())
}
