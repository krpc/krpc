// [docs]
use krpc::krpc::Krpc;
use krpc::space_center::{Control, SpaceCenter, Vessel};

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("pitch hold");
    let conn = krpc::Connection::connect(options)?;
    let k = Krpc::new(&conn);
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let control = vessel.control()?;
    let result = hold(&k, &vessel, &control);
    k.release_tick()?;
    control.set_pitch(0.0)?;
    result
}

fn hold(k: &Krpc, vessel: &Vessel, control: &Control) -> krpc::Result<()> {
    let target_pitch: f32 = 45.0;
    for _ in 0..500 {
        k.next_tick()?;
        let pitch = vessel.flight(None)?.pitch()?;
        let pitch_error = target_pitch - pitch;
        let input = (0.05 * pitch_error).clamp(-1.0, 1.0);
        control.set_pitch(input)?;
    }
    Ok(())
}
// [/docs]
