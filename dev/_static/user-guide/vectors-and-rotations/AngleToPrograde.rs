use krpc::space_center::SpaceCenter;
use krpc::std_lib::StdLib;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let std_lib = StdLib::new(&conn);
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.non_rotating_reference_frame()?;
    // [docs]
    let direction = vessel.direction(&frame)?;
    let prograde = vessel.flight(Some(Some(&frame)))?.prograde()?;
    let angle = std_lib.vector_angle(direction, prograde)?;
    let degrees = std_lib.radians_to_degrees(angle)?;
    println!("{degrees}");
    // [/docs]
    Ok(())
}
