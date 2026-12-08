use krpc::space_center::SpaceCenter;
use krpc::trajectories::Trajectories;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Trajectories Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    let position = Trajectories::new(&conn).impact_position(&frame)?;
    println!("{position:?}");
    Ok(())
}
