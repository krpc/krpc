use std::thread;

use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let frame = vessel.orbit()?.body()?.reference_frame()?;
    let flight_info = vessel.flight(Some(Some(&frame)))?;
    // Both threads make calls over the same connection
    thread::scope(|scope| {
        let altitude = scope.spawn(|| -> krpc::Result<()> {
            for _ in 0..10 {
                println!("Altitude: {}", flight_info.mean_altitude()?);
            }
            Ok(())
        });
        let speed = scope.spawn(|| -> krpc::Result<()> {
            for _ in 0..10 {
                println!("Speed: {}", flight_info.speed()?);
            }
            Ok(())
        });
        altitude.join().expect("thread panicked")?;
        speed.join().expect("thread panicked")
    })
}
