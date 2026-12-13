use krpc::space_center::SpaceCenter;

#[tokio::main]
async fn main() -> krpc::Result<()> {
    let conn =
        krpc::Connection::connect_async(krpc::Options::new()).await?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel_call().await?;
    let vessel = vessel.expect("no vessel");
    vessel.set_name_call("My Vessel").await?;
    let flight = vessel.flight_call(None).await?;
    let altitude = flight.mean_altitude_call().stream_async().await?;
    while altitude.get_async().await? < 1000.0 {
        altitude.changed_async().await?;
    }
    println!("Altitude reached 1000m");
    Ok(())
}
