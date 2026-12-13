use krpc::scan_sat::{ScanSat, ScanType};
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("SCANsat Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let scansat = ScanSat::new(&conn);

    for scanner in scansat.scanners(&vessel)? {
        scanner.set_active(true)?;
    }

    let body = vessel.orbit()?.body()?;
    let coverage = scansat.coverage(&body, ScanType::ALTIMETRY)?;
    println!(
        "Altimetry coverage of {}: {:.1}%",
        body.name()?,
        coverage * 100.0
    );

    let flight = vessel.flight(None)?;
    let (latitude, longitude) = (flight.latitude()?, flight.longitude()?);
    match scansat.elevation(&body, latitude, longitude)? {
        None => println!("The terrain below the vessel is not scanned"),
        Some(elevation) => {
            println!("The terrain below the vessel is at {elevation:.0} m")
        }
    }
    Ok(())
}
