use std::thread;
use std::time::Duration;

use krpc::krpc::Expression;
use krpc::space_center::{Resources, SpaceCenter};

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Launch into orbit");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let control = vessel.control()?;
    let auto_pilot = vessel.auto_pilot()?;
    let orbit = vessel.orbit()?;

    let turn_start_altitude = 250.0;
    let turn_end_altitude = 45000.0;
    let target_altitude = 150000.0;

    // Set up streams for telemetry
    let ut = space_center.ut_call().stream()?;
    let flight = vessel.flight(None)?;
    let altitude = flight.mean_altitude_call().stream()?;
    let apoapsis = orbit.apoapsis_altitude_call().stream()?;
    let stage_5_resources =
        vessel.decouple_stage_at(5)?.resources(Some(false))?;
    let stage_3_resources =
        vessel.decouple_stage_at(3)?.resources(Some(false))?;

    // Pre-launch setup
    control.set_sas(false)?;
    control.set_rcs(false)?;
    control.set_throttle(1.0)?;

    // Activate the first stage
    auto_pilot.set_engaged(true)?;
    auto_pilot.target_pitch_and_heading(90.0, 90.0)?;
    control.activate_next_stage()?;

    // Separate each stage when it runs out of fuel
    let e = Expression::bind(&conn);
    let separate_when_empty = |resources: &Resources,
                               fuel: &str,
                               name: &'static str|
     -> krpc::Result<()> {
        let amount = e.call(&resources.amount_call(fuel))?;
        let event =
            e.less_than(&amount, &e.constant_float(0.1)?)?.event()?;
        let control = control.clone();
        thread::spawn(move || {
            let separate = || -> krpc::Result<()> {
                event.wait()?;
                event.remove()?;
                control.activate_next_stage()?;
                control.activate_next_stage()?;
                println!("{name} stage separated");
                Ok(())
            };
            // An error ends the program, as one in the main thread does
            if let Err(error) = separate() {
                eprintln!("Error: {error}");
                std::process::exit(1);
            }
        });
        Ok(())
    };
    separate_when_empty(&stage_5_resources, "SolidFuel", "First")?;
    separate_when_empty(&stage_3_resources, "LiquidFuel", "Second")?;

    // Main ascent loop
    loop {
        // Gravity turn
        let alt = altitude.get()?;
        if alt > turn_start_altitude && alt < turn_end_altitude {
            let frac = (alt - turn_start_altitude)
                / (turn_end_altitude - turn_start_altitude);
            let turn_angle = frac * 90.0;
            auto_pilot.target_pitch_and_heading(
                (90.0 - turn_angle) as f32,
                90.0,
            )?;
        }

        // Stop the ascent near the target apoapsis
        if apoapsis.get()? > target_altitude * 0.9 {
            println!("Approaching target apoapsis");
            break;
        }

        thread::sleep(Duration::from_millis(50));
    }

    // Fine tune the apoapsis at 25% thrust
    control.set_throttle(0.25)?;
    let apoapsis_altitude = e.call(&orbit.apoapsis_altitude_call())?;
    e.greater_than_or_equal(
        &apoapsis_altitude,
        &e.constant_double(target_altitude)?,
    )?
    .event()?
    .wait()?;
    println!("Target apoapsis reached");
    control.set_throttle(0.0)?;

    // Wait until out of atmosphere
    println!("Coasting out of atmosphere");
    let mean_altitude = e.call(&flight.mean_altitude_call())?;
    e.greater_than_or_equal(&mean_altitude, &e.constant_double(70500.0)?)?
        .event()?
        .wait()?;

    // Plan circularization burn (using vis-viva equation)
    println!("Planning circularization burn");
    let body = orbit.body()?;
    let mu = body.gravitational_parameter()?;
    let r = orbit.apoapsis()?;
    let a1 = orbit.semi_major_axis()?;
    let a2 = r;
    let v1 = (mu * ((2.0 / r) - (1.0 / a1))).sqrt();
    let v2 = (mu * ((2.0 / r) - (1.0 / a2))).sqrt();
    let delta_v = v2 - v1;
    let node = control.add_node(
        ut.get()? + orbit.time_to_apoapsis()?,
        Some(delta_v as f32),
        None,
        None,
    )?;

    // Calculate burn time (using rocket equation)
    let force = f64::from(vessel.available_thrust()?);
    let isp = f64::from(vessel.specific_impulse()?) * 9.82;
    let m0 = f64::from(vessel.mass()?);
    let m1 = m0 / (delta_v / isp).exp();
    let flow_rate = force / isp;
    let burn_time = (m0 - m1) / flow_rate;

    // Orientate ship along the burn
    println!("Orientating ship for circularization burn");
    let frame = body.non_rotating_reference_frame()?;
    auto_pilot.set_reference_frame(&frame)?;
    auto_pilot.set_target_direction(
        node.remaining_burn_vector(Some(Some(&frame)))?,
    )?;
    auto_pilot.wait(None)?;

    // Wait until burn
    println!("Waiting until circularization burn");
    let burn_ut = ut.get()? + orbit.time_to_apoapsis()? - (burn_time / 2.0);
    let lead_time = 5.0;
    space_center.warp_to(burn_ut - lead_time, None, None)?;

    // Execute burn
    println!("Ready to execute burn");
    let time_to_apoapsis = e.call(&orbit.time_to_apoapsis_call())?;
    e.less_than_or_equal(
        &time_to_apoapsis,
        &e.constant_double(burn_time / 2.0)?,
    )?
    .event()?
    .wait()?;
    println!("Executing burn");
    let remaining_burn = node
        .remaining_burn_vector_call(Some(Some(&frame)))
        .stream()?;
    let remaining_delta_v = node.remaining_delta_v_call().stream()?;
    let mut lowest_delta_v = remaining_delta_v.get()?;
    loop {
        let remaining = remaining_delta_v.get()?;
        if remaining <= 0.1 {
            break;
        }
        // Steer along the remaining burn, which turns as the vessel
        // moves around its orbit
        auto_pilot.set_target_direction(remaining_burn.get()?)?;
        // Full throttle, then throttle down for the last few m/s
        let throttle = if remaining <= 5.0 { 0.05 } else { 1.0 };
        control.set_throttle(throttle)?;
        // Stop if the burn overshoots, as the remaining delta-v then grows
        if remaining > lowest_delta_v + 0.1 {
            break;
        }
        lowest_delta_v = lowest_delta_v.min(remaining);
        thread::sleep(Duration::from_millis(50));
    }
    control.set_throttle(0.0)?;
    node.remove()?;

    println!("Launch complete");
    Ok(())
}
