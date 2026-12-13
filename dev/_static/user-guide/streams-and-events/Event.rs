use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    // [docs]
    let altitude_call = flight.mean_altitude_call();
    let e = Expression::bind(&conn);
    let altitude = e.call(&altitude_call)?;
    let limit = e.constant_double(10000.0)?;
    let above = e.greater_than(&altitude, &limit)?;
    let event = above.event()?;
    event.wait()?;
    println!("Above 10 km");
    // [/docs]
    Ok(())
}
