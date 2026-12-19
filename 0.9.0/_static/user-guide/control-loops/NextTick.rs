use krpc::krpc::Krpc;
use krpc::space_center::{SpaceCenter, Vessel};

fn control_law(pitch: f32) -> f32 {
    0.05 * (45.0 - pitch)
}

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let k = Krpc::new(&conn);
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    loop {
        let result = k.next_tick().and_then(|()| steer(&vessel));
        if result.is_err() {
            k.release_tick()?;
            return result;
        }
    }
    // [/docs]
}

fn steer(vessel: &Vessel) -> krpc::Result<()> {
    let pitch = vessel.flight(None)?.pitch()?;
    vessel.control()?.set_pitch(control_law(pitch))
}
