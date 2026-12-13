use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let abort = vessel.control()?.abort_call().stream()?;
    while !abort.get()? {
        abort.changed()?;
    }
    println!("Abort pressed");
    Ok(())
}
