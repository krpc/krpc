use krpc::space_center::SpaceCenter;

#[tokio::main]
async fn main() -> krpc::Result<()> {
    let conn =
        krpc::Connection::connect_async(krpc::Options::new()).await?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel_call().await?;
    let vessel = vessel.expect("no vessel");
    let flight_info = vessel.flight_call(None).await?;
    // Send the three calls, then wait for the three results
    let (altitude, speed, mass) = tokio::try_join!(
        flight_info.mean_altitude_call(),
        flight_info.speed_call(),
        vessel.mass_call(),
    )?;
    println!("{altitude} m, {speed} m/s, {mass} kg");
    Ok(())
}
