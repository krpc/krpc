use std::thread;
use std::time::Duration;

use krpc::space_center::{ReferenceFrame, SpaceCenter};

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Vessel velocity");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let body_frame = vessel.orbit()?.body()?.reference_frame()?;
    let surface_frame = vessel.surface_reference_frame()?;
    let ref_frame = ReferenceFrame::create_hybrid(
        &conn,
        &body_frame,
        Some(Some(&surface_frame)),
        Some(Some(&body_frame)),
        Some(Some(&body_frame)),
    )?;
    loop {
        let velocity = vessel.flight(Some(Some(&ref_frame)))?.velocity()?;
        println!(
            "Surface velocity = ({:.1}, {:.1}, {:.1})",
            velocity[0], velocity[1], velocity[2]
        );
        thread::sleep(Duration::from_secs(1));
    }
}
