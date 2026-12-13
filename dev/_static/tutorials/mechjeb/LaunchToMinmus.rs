use std::thread;

use krpc::krpc::{Expression, ExpressionBound};
use krpc::mech_jeb::{AscentType, ManeuverPlanner, MechJeb, TimeReference};
use krpc::space_center::{SpaceCenter, Vessel};
use krpc::{Call, Stream};

// Wait until the condition is true
fn wait_for(condition: Expression) -> krpc::Result<()> {
    condition.event()?.wait()
}

// Print each step of the autopilot, from a stream of its status
fn print_steps(status: Call<String>) -> krpc::Result<Stream<String>> {
    let stream = status.stream()?;
    let updates = stream.clone();
    thread::spawn(move || -> krpc::Result<()> {
        let mut last = String::new();
        loop {
            updates.changed()?;
            let value = updates.get()?;
            // The step, without the figures that change on each update
            let line = value.lines().next().unwrap_or("");
            let line = match line
                .find(|c: char| c.is_ascii_digit() || c == '∞')
            {
                Some(i) => &line[..i],
                None => line,
            };
            let step = line.trim_end_matches([' ', ':', '=']);
            if !step.is_empty() && step != last {
                last = step.to_string();
                println!("{step}");
            }
        }
    });
    Ok(stream)
}

// Execute the vessel's maneuver nodes, and wait for the burns
fn execute_nodes(
    e: &ExpressionBound,
    planner: &ManeuverPlanner,
) -> krpc::Result<()> {
    planner.execute_all_nodes()?;
    let executing = e.call(&planner.executing_node_call())?;
    wait_for(e.not(&executing)?)
}

fn print_orbit(vessel: &Vessel) -> krpc::Result<()> {
    let orbit = vessel.orbit()?;
    println!(
        "Orbit of {}, {:.0} km by {:.0} km",
        orbit.body()?.name()?,
        orbit.apoapsis_altitude()? / 1000.0,
        orbit.periapsis_altitude()? / 1000.0
    );
    Ok(())
}

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Launch to Minmus");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let mj = MechJeb::new(&conn);
    let e = Expression::bind(&conn);

    // The target orbit, set as in the Ascent Guidance window
    let ascent = mj.ascent_guidance()?;
    ascent.set_ascent_type(AscentType::Classic)?;
    ascent.set_desired_orbit_altitude(100000.0)?;
    ascent.set_desired_inclination(0.0)?;

    // The Ascent Settings window
    let settings = ascent.settings()?;
    settings.set_autostage(true)?;
    settings.set_limit_angle_of_attack(true)?;
    settings.set_max_angle_of_attack(5.0)?;
    settings.set_autowarp(true)?;

    // Print each step of the autopilot
    let status = print_steps(ascent.status_call())?;

    ascent.set_enabled(true)?;
    let control = vessel.control()?;
    control.activate_next_stage()?;

    // Wait for the autopilot to disengage, once the orbit is circular
    let enabled = e.call(&ascent.enabled_call())?;
    wait_for(e.not(&enabled)?)?;
    status.remove()?;
    print_orbit(&vessel)?;

    let planner = mj.maneuver_planner()?;
    planner.set_autowarp(true)?;

    // Stage once a stage burns out, during the burns too
    let staging = mj.utilities()?.staging()?;
    staging.set_enabled(true)?;

    // Target Minmus, and wait for MechJeb to see the target
    let minmus = &space_center.bodies()?["Minmus"];
    space_center.set_target_body(Some(minmus))?;
    let target_controller = mj.target_controller()?;
    wait_for(e.call(&target_controller.normal_target_exists_call())?)?;

    // Match planes with Minmus, at the nearest relative node
    let plane = planner.operation_plane()?;
    plane
        .time_selector()?
        .set_time_reference(TimeReference::RelNearestAd)?;
    plane.make_nodes()?;
    execute_nodes(&e, &planner)?;

    // The Hohmann transfer, to an encounter with no capture burn
    let transfer = planner.operation_transfer()?;
    transfer
        .time_selector()?
        .set_time_reference(TimeReference::Computed)?;
    transfer.set_capture(false)?;
    transfer.make_nodes()?;
    execute_nodes(&e, &planner)?;

    // Fine tune the encounter, for a periapsis 20 km above Minmus
    let correction = planner.operation_course_correction()?;
    correction.set_final_periapsis_altitude(20000.0)?;
    correction.make_nodes()?;
    execute_nodes(&e, &planner)?;

    // Warp into Minmus' sphere of influence
    let orbit = vessel.orbit()?;
    space_center.warp_to(
        space_center.ut()? + orbit.time_to_soi_change()? + 60.0,
        None,
        None,
    )?;

    // Circularize at the periapsis
    let circularize = planner.operation_circularize()?;
    circularize
        .time_selector()?
        .set_time_reference(TimeReference::Periapsis)?;
    circularize.make_nodes()?;
    execute_nodes(&e, &planner)?;

    space_center.clear_target()?;
    print_orbit(&vessel)?;

    // Stage until the next stage would drop the landing legs. This
    // drops the stages below the lander, and activates the lander's
    // engine.
    staging.set_enabled(false)?;
    let parts = vessel.parts()?;
    let legs = parts.legs()?[0].part()?;
    while control.current_stage()? > legs.decouple_stage()? + 1 {
        control.activate_next_stage()?;
    }

    // Limit the lander's thrust, so its lowest throttle leaves it
    // falling
    for engine in parts.engines()? {
        engine.set_thrust_limit(0.3)?;
    }

    // Land on Minmus' Great Flats, and wait for MechJeb to see the
    // target
    let landing = mj.landing_guidance()?;
    landing.set_target(minmus, 0.0, -6.0)?;
    wait_for(e.call(&target_controller.position_target_exists_call())?)?;

    // The settings of the Landing Guidance window
    landing.set_touchdown_speed(1.0)?;
    landing.set_deploy_gears(true)?;
    landing.set_autowarp(true)?;

    // Print each step of the autopilot
    let status = print_steps(landing.status_call())?;

    landing.land_at_target()?;

    // Wait for the autopilot to disengage, once the vessel has landed
    let enabled = e.call(&landing.enabled_call())?;
    wait_for(e.not(&enabled)?)?;
    status.remove()?;

    space_center.clear_target()?;
    let flight = vessel.flight(None)?;
    println!(
        "Landed at latitude {:.2}, longitude {:.2}",
        flight.latitude()?,
        flight.longitude()?
    );
    Ok(())
}
