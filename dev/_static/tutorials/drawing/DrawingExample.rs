use std::thread;
use std::time::Duration;

use krpc::drawing::{Drawing, MapMarkerIcon};
use krpc::space_center::{Orbit, SpaceCenter};
use krpc::std_lib::ColorRgb;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Drawing Example");
    let conn = krpc::Connection::connect(options)?;
    let space_center = SpaceCenter::new(&conn);
    let drawing = Drawing::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let bodies = space_center.bodies()?;
    let kerbin = &bodies["Kerbin"];
    let kerbin_frame = kerbin.reference_frame()?;

    // Draw a circular orbit 250 km above Kerbin, as a dashed green path
    // with a label
    let radius = kerbin.equatorial_radius()?;
    let ut = space_center.ut()?;
    let orbit = Orbit::create_from_orbital_elements(
        &conn,
        kerbin,
        radius + 250000.0,
        0.0,
        0.0,
        0.0,
        0.0,
        0.0,
        ut,
    )?;
    let path = drawing.add_orbit(&orbit, None)?;
    path.set_color(&ColorRgb {
        r: 0.0,
        g: 1.0,
        b: 0.0,
    })?;
    path.set_dashed(true)?;
    path.set_label("Target orbit")?;

    // Mark the north pole in the map view, with the game's flag icon
    let site = kerbin.surface_position(90.0, 0.0, &kerbin_frame)?;
    drawing.add_map_marker(
        site,
        &kerbin_frame,
        Some(MapMarkerIcon::Flag),
        Some("North pole"),
        None,
    )?;

    // Draw a yellow arrow from the vessel, pointing prograde
    let orbital_frame = vessel.orbital_reference_frame()?;
    let prograde = [0.0, 1.0, 0.0];
    let arrow = drawing.add_direction_from_com(
        prograde,
        &orbital_frame,
        Some(10.0),
        None,
    )?;
    arrow.set_color(&ColorRgb {
        r: 1.0,
        g: 1.0,
        b: 0.0,
    })?;
    arrow.set_end_arrow(true)?;

    // Label the arrow with the orbital speed of the vessel
    let vessel_orbit = vessel.orbit()?;
    loop {
        let speed = vessel_orbit.speed()?;
        arrow.set_label(&format!("{speed:.0} m/s"))?;
        thread::sleep(Duration::from_secs(1));
    }
}
