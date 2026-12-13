use std::time::Duration;

use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let abort = vessel.control()?.abort_call().stream()?;
    // Read the first value, so that the wait is for a change
    abort.get()?;
    // Wait up to 10 seconds for the abort button to change
    if abort.changed_timeout(Duration::from_secs(10))? {
        println!("Abort is {}", abort.get()?);
    } else {
        println!("No change in 10 seconds");
    }
    Ok(())
}
