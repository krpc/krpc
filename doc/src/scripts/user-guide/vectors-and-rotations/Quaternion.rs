use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let q = vessel.flight(None)?.rotation()?;
    println!("({:.2}, {:.2}, {:.2}, {:.2})", q[0], q[1], q[2], q[3]);
    Ok(())
}
