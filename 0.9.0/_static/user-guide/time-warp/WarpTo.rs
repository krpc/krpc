use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let sc = SpaceCenter::new(&conn);
    let vessel = sc.active_vessel()?.expect("no vessel");
    // [docs]
    let ut = sc.ut()?;
    let time_to_apoapsis = vessel.orbit()?.time_to_apoapsis()?;
    sc.warp_to(ut + time_to_apoapsis - 10.0, Some(100000.0), Some(2.0))?;
    // [/docs]
    Ok(())
}
