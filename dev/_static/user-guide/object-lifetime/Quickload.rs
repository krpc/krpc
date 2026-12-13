use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    // [docs]
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let chutes = vessel.parts()?.with_name("parachuteSingle")?;
    let parachute = chutes[0].parachute()?.expect("no parachute");
    space_center.quickload()?;
    // reads the parachute of the loaded game
    let state = parachute.state()?;
    println!("{}", state as i32);
    // [/docs]
    Ok(())
}
