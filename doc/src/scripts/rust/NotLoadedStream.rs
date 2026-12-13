use krpc::krpc::{Expression, Type};
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    // [docs]
    let e = Expression::bind(&conn);
    let double = Type::bind(&conn).double()?;
    // altitude = mean_altitude / 1000, or 0 if the vessel is not loaded
    let altitude = e.variable("altitude", &double)?;
    let mean_altitude = flight.mean_altitude_call();
    let km =
        e.divide(&e.call(&mean_altitude)?, &e.constant_double(1000.0)?)?;
    let zero = e.constant_double(0.0)?;
    let handler = e.assign(&altitude, &zero)?;
    let body = e.assign(&altitude, &km)?;
    let exception = "ObjectNotLoadedException";
    let guarded = e.try_catch(&body, "KRPC", exception, None, &handler)?;
    let altitude_km =
        e.block_with_variables(&[altitude.clone()], &[guarded, altitude])?;

    let stream = altitude_km.stream::<f64>()?;
    // [/docs]
    println!("Altitude: {} km", stream.get()?);
    Ok(())
}
