use krpc::docking_camera::DockingCamera;
use krpc::space_center::SpaceCenter;

fn main() -> Result<(), Box<dyn std::error::Error>> {
    let options = krpc::Options::new().name("Docking Camera Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let part = vessel.parts()?.with_name("OnboardCamera")?.remove(0);
    let camera = DockingCamera::new(&conn).camera(&part)?;
    std::fs::write("camera.png", camera.image(None, None)?)?;
    Ok(())
}
