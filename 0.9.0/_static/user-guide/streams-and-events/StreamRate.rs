use std::thread;
use std::time::Duration;

use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    // [docs]
    let altitude = flight.mean_altitude_call().stream()?;
    altitude.set_rate(10.0)?;
    loop {
        println!("{}", altitude.get()?);
        thread::sleep(Duration::from_millis(100));
    }
    // [/docs]
}
