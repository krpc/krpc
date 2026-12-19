use krpc::space_center::{RateFilterMode, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    // [docs]
    let ap = vessel.auto_pilot()?;
    // notch a known 1.4 Hz pitch and yaw bending mode from the start
    ap.set_pitch_yaw_rate_filter_mode(RateFilterMode::Notch)?;
    ap.set_pitch_yaw_oscillation_frequency(1.4)?;
    // [/docs]
    Ok(())
}
