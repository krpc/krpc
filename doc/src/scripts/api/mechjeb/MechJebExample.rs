use krpc::krpc::Expression;
use krpc::mech_jeb::MechJeb;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("MechJeb Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let ascent = MechJeb::new(&conn).ascent_guidance()?;

    ascent.set_desired_orbit_altitude(100000.0)?;
    ascent.set_desired_inclination(6.0)?;
    ascent.settings()?.set_autostage(true)?;
    ascent.set_enabled(true)?;

    vessel.control()?.activate_next_stage()?;

    // Wait for the autopilot to disengage
    let e = Expression::bind(&conn);
    let enabled = e.call(&ascent.enabled_call())?;
    e.not(&enabled)?.event()?.wait()?;

    println!("Launch complete");
    Ok(())
}
