use krpc::space_center::{DeployablePart, SolarPanel, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    // [docs]
    let mut deployables: Vec<DeployablePart> = Vec::new();
    deployables.extend(parts.solar_panels()?.into_iter().map(Into::into));
    deployables.extend(parts.antennas()?.into_iter().map(Into::into));

    for deployable in &deployables {
        // Declared by DeployablePart
        println!("{}", deployable.deployed()?);
        if let Some(panel) = krpc::cast::<SolarPanel>(deployable) {
            println!("{}", panel.energy_flow()?);
        }
    }
    // [/docs]
    Ok(())
}
