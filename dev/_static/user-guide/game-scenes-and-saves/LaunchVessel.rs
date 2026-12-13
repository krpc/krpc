use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    // [docs]
    for name in space_center.launchable_vessels("VAB")? {
        println!("{name}");
    }
    space_center.launch_vessel_from_vab("Kerbal X", Some(true))?;
    let vessel = space_center.active_vessel()?.expect("no vessel");
    println!("{}", vessel.name()?);
    // [/docs]
    Ok(())
}
