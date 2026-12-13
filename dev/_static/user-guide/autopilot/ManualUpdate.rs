use krpc::krpc::Krpc;
use krpc::space_center::{AutoPilotUpdateMode, SpaceCenter};

fn control_law(pitch: f32) -> f32 {
    pitch + 0.05 * (45.0 - pitch)
}

fn log_error(error_angle: f32, pitch: f32) {
    println!("{error_angle} {pitch}");
}

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let k = Krpc::new(&conn);
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let ap = vessel.auto_pilot()?;
    ap.set_engaged(true)?;
    let flight = vessel.flight(None)?;
    let control = vessel.control()?;
    // [docs]
    ap.set_update_mode(AutoPilotUpdateMode::Manual)?;
    // Each tick runs in a closure, so that the tick is released on an error
    let tick = || -> krpc::Result<()> {
        let pitch = flight.pitch()?;
        ap.target_pitch_and_heading(control_law(pitch), 90.0)?;
        ap.update()?;
        let error_angle = ap.error()?;
        let control_pitch = control.pitch()?;
        log_error(error_angle, control_pitch);
        Ok(())
    };
    loop {
        k.hold_tick()?;
        let result = tick();
        k.release_tick()?;
        result?;
    }
    // [/docs]
}
