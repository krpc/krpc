use std::thread;
use std::time::Duration;

use krpc::krpc::Expression;
use krpc::space_center::{SpaceCenter, VesselSituation};

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Sub-orbital flight");
    let conn = krpc::Connection::connect(options)?;

    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let auto_pilot = vessel.auto_pilot()?;
    let control = vessel.control()?;

    auto_pilot.target_pitch_and_heading(90.0, 90.0)?;
    auto_pilot.set_engaged(true)?;
    control.set_throttle(0.5)?;
    thread::sleep(Duration::from_secs(1));

    println!("Launch!");
    control.activate_next_stage()?;

    let e = Expression::bind(&conn);

    let flight = vessel.flight(None)?;
    let mean_altitude = e.call(&flight.mean_altitude_call())?;
    e.greater_than(&mean_altitude, &e.constant_double(500.0)?)?
        .event()?
        .wait()?;

    println!("Pitching over");
    auto_pilot.set_target_smoothing_time(10.0)?;
    auto_pilot.target_pitch_and_heading(70.0, 90.0)?;

    let resources = vessel.resources()?;
    let liquid_fuel = e.call(&resources.amount_call("LiquidFuel"))?;
    e.less_than(&liquid_fuel, &e.constant_float(0.1)?)?
        .event()?
        .wait()?;

    println!("Flame out");
    control.set_throttle(0.0)?;
    auto_pilot
        .set_reference_frame(&vessel.surface_velocity_reference_frame()?)?;
    auto_pilot.set_target_direction([0.0, 1.0, 0.0])?;

    let orbit = vessel.orbit()?;
    let body = orbit.body()?;
    let body_flight =
        vessel.flight(Some(Some(&body.reference_frame()?)))?;
    let vertical_speed = e.call(&body_flight.vertical_speed_call())?;
    e.less_than(&vertical_speed, &e.constant_double(0.0)?)?
        .event()?
        .wait()?;

    println!("Apoapsis reached, separating");
    control.activate_next_stage()?;
    auto_pilot.set_target_direction([0.0, -1.0, 0.0])?;
    auto_pilot.wait(None)?;
    auto_pilot.set_engaged(false)?;

    let surface_altitude = e.call(&flight.surface_altitude_call())?;
    e.less_than(&surface_altitude, &e.constant_double(2000.0)?)?
        .event()?
        .wait()?;

    println!("Deploying the parachute");
    let parachutes = vessel.parts()?.parachutes()?;
    parachutes[0].set_deploy_altitude(550.0)?;
    control.activate_next_stage()?;

    loop {
        let situation = vessel.situation()?;
        if matches!(
            situation,
            VesselSituation::Landed | VesselSituation::Splashed
        ) {
            break;
        }
        println!("Altitude = {:.1} meters", flight.surface_altitude()?);
        thread::sleep(Duration::from_secs(1));
    }
    println!("Landed!");
    Ok(())
}
