use krpc::space_center::{Orbit, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    // Call a method on an object
    println!("{:?}", vessel.position(&frame)?);
    // Call a static method, passing the connection first
    let direction = Orbit::reference_plane_direction(&conn, &frame)?;
    println!("{direction:?}");
    Ok(())
}
