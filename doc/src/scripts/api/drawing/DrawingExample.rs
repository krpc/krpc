use std::thread;
use std::time::Duration;

use krpc::drawing::Drawing;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Drawing Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    Drawing::new(&conn).add_direction_from_com(
        [0.0, 1.0, 0.0],
        &vessel.reference_frame()?,
        None,
        None,
    )?;
    thread::sleep(Duration::from_secs(10));
    Ok(())
}
