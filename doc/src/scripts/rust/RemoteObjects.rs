use std::thread;
use std::time::Duration;

use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight_info = vessel.flight(None)?;
    // Each read gets the current altitude from the game
    println!("{}", flight_info.mean_altitude()?);
    thread::sleep(Duration::from_secs(1));
    println!("{}", flight_info.mean_altitude()?);
    // Two objects for the same vessel are equal
    let active = space_center.active_vessel()?;
    println!("{}", active == Some(vessel));
    Ok(())
}
