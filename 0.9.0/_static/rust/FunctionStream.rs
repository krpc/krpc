use std::thread;
use std::time::Duration;

use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let flight = vessel.flight(None)?;
    // Build a function that computes
    // the vessel's altitude in kilometers
    let e = Expression::bind(&conn);
    let altitude = e.call(&flight.mean_altitude_call())?;
    let thousand = e.constant_double(1000.0)?;
    let function = e.divide(&altitude, &thousand)?;
    // Stream the value of the function
    let stream = function.stream::<f64>()?;
    loop {
        println!("Altitude: {} km", stream.get()?);
        thread::sleep(Duration::from_secs(1));
    }
    // [/docs]
}
