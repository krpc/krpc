use std::thread;
use std::time::Duration;

use krpc::infernal_robotics::InfernalRobotics;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("InfernalRobotics Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let ir = InfernalRobotics::new(&conn);

    let group = ir
        .servo_group_with_name(&vessel, "MyGroup")?
        .expect("group not found");

    for servo in group.servos()? {
        println!("{} {}", servo.name()?, servo.position()?);
    }

    group.move_right()?;
    thread::sleep(Duration::from_secs(1));
    group.stop()?;
    Ok(())
}
