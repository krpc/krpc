use krpc::krpc::{Expression, Type};
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    let mean_altitude = flight.mean_altitude_call();
    // [docs]
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);
    // Truncate the altitude to a whole number of meters
    let altitude = e.call(&mean_altitude)?;
    let int_type = t.int()?;
    let expr = e.cast(&altitude, &int_type)?;
    // [/docs]
    let _ = expr;
    Ok(())
}
