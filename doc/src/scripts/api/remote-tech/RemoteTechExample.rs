use krpc::remote_tech::RemoteTech;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("RemoteTech Example");
    let conn = krpc::Connection::connect(options)?;
    let sc = SpaceCenter::new(&conn);
    let vessel = sc.active_vessel()?.expect("no vessel");
    let rt = RemoteTech::new(&conn);

    // Set a dish target
    let part = vessel.parts()?.with_title("Reflectron KR-7")?.remove(0);
    let antenna = rt.antenna(&part)?;
    antenna.set_target_body(&sc.bodies()?["Jool"])?;

    // Get info about the vessels communications
    let comms = rt.comms(&vessel)?;
    println!("Signal delay = {:.4} seconds", comms.signal_delay()?);
    Ok(())
}
