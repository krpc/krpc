use std::thread;
use std::time::Duration;

use krpc::drawing::Drawing;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Landing Site");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let body = vessel.orbit()?.body()?;
    // Define the landing site as the top of the VAB
    let landing_latitude = -(0.0 + (5.0 / 60.0) + (48.38 / 60.0 / 60.0));
    let landing_longitude = -(74.0 + (37.0 / 60.0) + (12.2 / 60.0 / 60.0));
    let landing_altitude = 111.0;
    // Determine landing site reference frame
    // (orientation: x=zenith, y=north, z=east)
    let landing_reference_frame = body.surface_reference_frame(
        landing_latitude,
        landing_longitude,
        Some(landing_altitude),
    )?;
    // Draw axes
    Drawing::new(&conn).add_axes(
        &landing_reference_frame,
        Some(10.0),
        None,
    )?;
    loop {
        thread::sleep(Duration::from_secs(1));
    }
}
