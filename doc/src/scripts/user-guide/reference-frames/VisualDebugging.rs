use std::thread;
use std::time::Duration;

use krpc::drawing::Drawing;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Visual Debugging");
    let conn = krpc::Connection::connect(options)?;
    let drawing = Drawing::new(&conn);
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // Draw the axes of the surface reference frame
    let surface_frame = vessel.surface_reference_frame()?;
    drawing.add_axes(&surface_frame, Some(10.0), None)?;
    // Draw the direction of the surface velocity, as a labeled arrow
    let ref_frame = vessel.surface_velocity_reference_frame()?;
    let line = drawing.add_direction_from_com(
        [0.0, 1.0, 0.0],
        &ref_frame,
        Some(10.0),
        None,
    )?;
    line.set_end_arrow(true)?;
    line.set_label("Surface velocity")?;
    loop {
        thread::sleep(Duration::from_secs(1));
    }
}
