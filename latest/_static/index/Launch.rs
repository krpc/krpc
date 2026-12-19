use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Launch");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    let auto_pilot = vessel.auto_pilot()?;
    let control = vessel.control()?;
    let name = vessel.name()?;

    auto_pilot.target_pitch_and_heading(90.0, 90.0)?;
    auto_pilot.set_engaged(true)?;
    control.set_throttle(1.0)?;
    control.activate_next_stage()?;
    println!("{name} has launched");

    let e = Expression::bind(&conn);
    let altitude = e.call(&flight.mean_altitude_call())?;
    let target = e.constant_double(10000.0)?;
    e.greater_than(&altitude, &target)?.event()?.wait()?;

    control.set_throttle(0.0)?;
    auto_pilot.set_engaged(false)?;
    println!("{name} reached 10 km");
    Ok(())
}
