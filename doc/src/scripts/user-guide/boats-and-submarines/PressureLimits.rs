use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    for part in vessel.parts()?.all()? {
        let static_pressure = part.static_pressure()?;
        let dynamic_pressure = part.dynamic_pressure()?;
        let limit = part.max_pressure()?;
        if f64::from(static_pressure + dynamic_pressure) > limit {
            println!("{} is over its pressure limit", part.title()?);
        }
    }
    // [/docs]
    Ok(())
}
