use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    let engines = parts.engines()?;

    let mut active_engines = Vec::new();
    for engine in engines {
        if engine.active()? && engine.has_fuel()? {
            active_engines.push(engine);
        }
    }

    println!("Active engines:");
    for engine in &active_engines {
        let part = engine.part()?;
        let title = part.title()?;
        let stage = part.stage()?;
        println!("   {title} in stage {stage}");
    }

    let mut thrust = 0.0;
    let mut fuel_consumption = 0.0;
    for engine in &active_engines {
        let available = engine.available_thrust()?;
        let isp = engine.specific_impulse()?;
        thrust += f64::from(available);
        fuel_consumption += f64::from(available / isp);
    }
    let isp = thrust / fuel_consumption;
    println!("Combined Isp = {isp:.0} seconds");
    Ok(())
}
