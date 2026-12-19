use krpc::space_center::SpaceCenter;

#[tokio::main]
async fn main() -> krpc::Result<()> {
    let conn =
        krpc::Connection::connect_async(krpc::Options::new()).await?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel_call().await?;
    let vessel = vessel.expect("no vessel");
    let flight_info = vessel.flight_call(None).await?;
    let abort = vessel.control_call().await?.abort_call();
    let abort = abort.stream_async().await?;
    // Print the altitude from a task of its own
    let altitude = tokio::spawn(async move {
        for _ in 0..10 {
            println!(
                "Altitude: {}",
                flight_info.mean_altitude_call().await?
            );
        }
        krpc::Result::Ok(())
    });
    let pressed = async {
        while !abort.get_async().await? {
            abort.changed_async().await?;
        }
        krpc::Result::Ok(())
    };
    // Wait for the task, or for the abort button
    tokio::select! {
        result = altitude => result.expect("task panicked")?,
        result = pressed => {
            result?;
            println!("Aborted");
        }
    }
    Ok(())
}
