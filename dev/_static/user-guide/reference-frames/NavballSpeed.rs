use std::thread;
use std::time::Duration;

use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Navball speed");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let obt_frame = vessel.orbit_speed_reference_frame()?;
    let srf_frame = vessel.surface_speed_reference_frame()?;
    loop {
        let obt_speed = vessel.flight(Some(Some(&obt_frame)))?.speed()?;
        let srf_speed = vessel.flight(Some(Some(&srf_frame)))?.speed()?;
        println!(
            "Orbital speed = {obt_speed:.1} m/s, \
             Surface speed = {srf_speed:.1} m/s"
        );
        thread::sleep(Duration::from_secs(1));
    }
}
