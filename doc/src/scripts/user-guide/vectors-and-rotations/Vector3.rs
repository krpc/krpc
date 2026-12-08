use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let v = vessel.flight(None)?.prograde()?;
    println!("({:.2}, {:.2}, {:.2})", v[0], v[1], v[2]);
    Ok(())
}
