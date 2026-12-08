use krpc::krpc::{Expression, Type};
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);

    // above = mean_altitude > 1000, or false if the vessel is not loaded
    let above = e.variable("above", &t.bool()?)?;
    let altitude = e.call(&flight.mean_altitude_call())?;
    let limit = e.constant_double(1000.0)?;
    let try_above =
        e.assign(&above, &e.greater_than(&altitude, &limit)?)?;
    let not_above = e.assign(&above, &e.constant_bool(false)?)?;
    let above_1000m = e.block_with_variables(
        &[above.clone()],
        &[
            e.try_catch(
                &try_above,
                "KRPC",
                "ObjectNotLoadedException",
                None,
                &not_above,
            )?,
            above,
        ],
    )?;

    let event = above_1000m.event()?;
    event.wait()?;
    println!("Altitude reached 1000m");
    Ok(())
}
