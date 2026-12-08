use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    let position = vessel.position(&frame)?;
    println!(
        "({:.1}, {:.1}, {:.1})",
        position[0], position[1], position[2]
    );
    Ok(())
}
