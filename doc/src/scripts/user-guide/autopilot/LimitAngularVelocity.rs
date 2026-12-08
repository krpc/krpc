use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let ap = vessel.auto_pilot()?;
    // limit the angular velocity by max_angular_velocity only
    ap.set_limit_angular_velocity(false)?;
    ap.set_max_angular_velocity([0.3, 0.5, 0.3])?;
    // [/docs]
    Ok(())
}
