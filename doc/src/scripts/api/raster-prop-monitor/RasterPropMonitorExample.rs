use krpc::raster_prop_monitor::RasterPropMonitor;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Raster Prop Monitor Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let control = vessel.control()?;
    let rpm = RasterPropMonitor::new(&conn);

    // The first screen in the IVA, and the content of its krpc page
    let monitor = rpm.monitors(&vessel)?.remove(0);
    let display = monitor.display()?;

    // Raster Prop Monitor formats the SAS variable,
    // and keeps it up to date
    display.set_text("SAS: {0:ON;OFF;OFF} $&$ SAS")?;

    // A press of the NAV button shows the page
    monitor.capture_button("buttonR1", "krpc")?;

    // Each press of the ENTER button toggles SAS
    let buttons = monitor.buttons()?;
    let enter = buttons.iter().position(|b| b == "button_ENTER");
    let enter = enter.expect("no ENTER button") as i32;
    let pressed = display.button_pressed(enter)?;
    loop {
        pressed.wait()?;
        control.set_sas(!control.sas()?)?;
    }
}
