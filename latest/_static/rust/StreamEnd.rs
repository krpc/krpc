use krpc::krpc::ObjectDestroyedError;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let part = vessel.parts()?.root()?;
    let temperature = part.temperature_call().stream()?;
    loop {
        match temperature.changed() {
            Ok(()) => println!("Temperature {}", temperature.get()?),
            Err(e) if e.is::<ObjectDestroyedError>() => {
                println!("The part was destroyed");
                return Ok(());
            }
            Err(e) => return Err(e),
        }
    }
}
