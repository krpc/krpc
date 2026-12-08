use krpc::space_center::{MapFilterType, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    // Show only probes and ships in map mode
    space_center
        .set_map_filter(MapFilterType::PROBES | MapFilterType::SHIPS)?;
    // Check whether map mode shows debris
    let filter = space_center.map_filter()?;
    println!("{}", filter.contains(MapFilterType::DEBRIS));
    // Show debris as well
    space_center.set_map_filter(filter | MapFilterType::DEBRIS)?;
    Ok(())
}
