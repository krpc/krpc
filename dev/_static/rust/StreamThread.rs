use std::thread;

use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let abort = vessel.control()?.abort_call().stream()?;
    // Print each change of the abort button from a thread of its own
    let watcher = thread::spawn(move || -> krpc::Result<()> {
        loop {
            abort.changed()?;
            println!("Abort is {}", abort.get()?);
        }
    });
    // The program carries on, and waits for the thread to end
    watcher.join().expect("thread panicked")
}
