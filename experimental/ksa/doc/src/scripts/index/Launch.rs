use krpc::krpc::Expression;
use krpc_ksa::ksa::Ksa;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Launch");
    let conn = krpc::Connection::connect(options)?;
    let ksa = Ksa::new(&conn);
    let vehicle = ksa.launch_vehicle("Rocket", "CCSFS LC-39A")?;
    let flight = vehicle.flight()?;
    let auto_pilot = vehicle.auto_pilot()?;
    let control = vehicle.control()?;
    let name = vehicle.name()?;

    auto_pilot.target_pitch_and_heading(90.0, 90.0)?;
    auto_pilot.engage()?;
    control.set_throttle(1.0)?;
    control.activate_next_sequence()?;
    control.set_engine_on(true)?;
    println!("{name} has launched");

    let e = Expression::bind(&conn);
    let altitude = e.call(&flight.mean_altitude_call())?;
    let target = e.constant_double(10000.0)?;
    e.greater_than(&altitude, &target)?.event()?.wait()?;

    control.set_engine_on(false)?;
    auto_pilot.disengage()?;
    println!("{name} reached 10 km");
    Ok(())
}
