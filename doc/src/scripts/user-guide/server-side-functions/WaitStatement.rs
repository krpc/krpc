use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    let mean_altitude = flight.mean_altitude_call();
    // [docs]
    let e = Expression::bind(&conn);
    // Wait until the vessel climbs past 1000 m, then read its altitude
    let altitude = e.call(&mean_altitude)?;
    let expr = e.block(&[
        e.wait_until(
            &e.greater_than(&altitude, &e.constant_double(1000.0)?)?,
            &e.constant_int(0)?,
        )?,
        altitude,
    ])?;
    println!("{}", expr.run::<f64>(())?);
    // [/docs]
    Ok(())
}
