use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let flight = vessel.flight(None)?;
    // The call the function makes
    let mean_altitude = flight.mean_altitude_call();
    // Build the function on the server
    let e = Expression::bind(&conn);
    let altitude = e.call(&mean_altitude)?;
    let thousand = e.constant_double(1000.0)?;
    let event = e.greater_than(&altitude, &thousand)?.event()?;
    event.wait()?;
    println!("Altitude reached 1000m");
    // [/docs]
    Ok(())
}
