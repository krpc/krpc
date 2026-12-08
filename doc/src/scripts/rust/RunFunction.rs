use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    let flight = vessel.flight(Some(Some(&frame)))?;
    // The calls the function makes
    let mean_altitude = flight.mean_altitude_call();
    let speed = flight.speed_call();
    // Build a function that reads the altitude and the speed
    let e = Expression::bind(&conn);
    let values = [e.call(&mean_altitude)?, e.call(&speed)?];
    let function = e.create_tuple(&values)?;
    // Run once, so both values come from the same physics tick
    let (altitude, speed) = function.run::<(f64, f64)>(())?;
    println!("Altitude: {altitude} m, speed: {speed} m/s");
    Ok(())
}
