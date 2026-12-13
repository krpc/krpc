use krpc::space_center::{Orbit, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    // The static methods of Orbit, bound to the connection
    let orbit = Orbit::bind(&conn);
    let direction = orbit.reference_plane_direction(&frame)?;
    println!("{direction:?}");
    Ok(())
}
