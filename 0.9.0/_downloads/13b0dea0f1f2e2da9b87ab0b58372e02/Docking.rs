use std::thread;
use std::time::Duration;

use krpc::drawing::Drawing;
use krpc::space_center::{DockingPortState, SpaceCenter};
use krpc::std_lib::ColorRgb;

fn clamp(x: f64) -> f32 {
    x.clamp(-1.0, 1.0) as f32
}

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Docking");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let drawing = Drawing::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let port = vessel
        .parts()?
        .controlling()?
        .expect("no controlling part")
        .docking_port()?
        .expect("not controlled from a docking port");
    let target = space_center
        .target_docking_port()?
        .expect("no target docking port");
    let frame = target.reference_frame()?;
    let control = vessel.control()?;
    let auto_pilot = vessel.auto_pilot()?;

    // Turn to face the target port
    println!("Turning to face the target");
    control.set_sas(false)?;
    control.set_rcs(true)?;
    auto_pilot.set_reference_frame(&frame)?;
    auto_pilot.set_target_direction([0.0, -1.0, 0.0])?;
    auto_pilot.set_engaged(true)?;
    auto_pilot.wait(None)?;

    // Draw the docking axis, and a line from our port to the target
    let origin = [0.0, 0.0, 0.0];
    let axis = drawing.add_line(origin, [0.0, 50.0, 0.0], &frame, None)?;
    axis.set_color(&ColorRgb {
        r: 0.0,
        g: 1.0,
        b: 0.0,
    })?;
    let approach = drawing.add_line(origin, origin, &frame, None)?;
    approach.set_color(&ColorRgb {
        r: 1.0,
        g: 1.0,
        b: 0.0,
    })?;

    // Approach the target port along its axis
    println!("Approaching");
    let position = port.position_call(&frame).stream()?;
    let velocity = vessel.velocity_call(&frame).stream()?;
    let vessel_frame = vessel.reference_frame()?;
    loop {
        let state = port.state()?;
        if matches!(
            state,
            DockingPortState::Docking | DockingPortState::Docked
        ) {
            break;
        }
        let p = position.get()?;
        approach.set_start(p)?;
        let [x, y, z] = p;

        // Line up on the axis, then close in along it
        let off_axis = x.hypot(z);
        let goal_y = if off_axis < 0.5 { 0.0 } else { y.max(5.0) };
        let (ex, ey, ez) = (-x, goal_y - y, -z);
        let distance = (ex * ex + ey * ey + ez * ez).sqrt();
        let speed = (0.2 * distance).clamp(0.1, 1.0);
        let scale = speed / distance.max(0.01);

        // Thrust towards the velocity we want, in the vessel's frame
        let v = velocity.get()?;
        let thrust = [
            2.0 * (ex * scale - v[0]),
            2.0 * (ey * scale - v[1]),
            2.0 * (ez * scale - v[2]),
        ];
        let t = space_center.transform_direction(
            thrust,
            &frame,
            &vessel_frame,
        )?;
        control.set_right(clamp(t[0]))?;
        control.set_forward(clamp(t[1]))?;
        control.set_up(clamp(-t[2]))?;
        thread::sleep(Duration::from_millis(50));
    }

    // Stop the thrusters, and remove the drawing
    control.set_right(0.0)?;
    control.set_forward(0.0)?;
    control.set_up(0.0)?;
    auto_pilot.set_engaged(false)?;
    drawing.clear(None)?;
    println!("Docked");
    Ok(())
}
