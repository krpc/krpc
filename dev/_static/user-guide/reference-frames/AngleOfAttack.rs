use std::thread;
use std::time::Duration;

use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Angle of attack");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    loop {
        let d = vessel.direction(&frame)?;
        let v = vessel.velocity(&frame)?;
        // Compute the dot product of d and v
        let dot_prod = d[0] * v[0] + d[1] * v[1] + d[2] * v[2];
        // Compute the magnitude of v, as d is a unit vector
        let v_mag = (v[0] * v[0] + v[1] * v[1] + v[2] * v[2]).sqrt();
        // Compute the angle between the vectors
        let angle = if v_mag > 0.0 {
            (dot_prod / v_mag).acos().to_degrees()
        } else {
            0.0
        };
        println!("Angle of attack = {angle:.1} degrees");
        thread::sleep(Duration::from_secs(1));
    }
}
