use krpc::kerbal_engineer_redux::KerbalEngineerRedux;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options =
        krpc::Options::new().name("Kerbal Engineer Redux Example");
    let conn = krpc::Connection::connect(options)?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let ker = KerbalEngineerRedux::new(&conn);

    for stage in ker.stages(&vessel)?.iter().rev() {
        println!(
            "Stage {}: {:.0} m/s, TWR {:.2}",
            stage.number, stage.delta_v, stage.available_twr
        );
    }

    match ker.burn_time(&vessel, 500.0)? {
        None => println!("Not enough delta-v for the burn"),
        Some(burn) => {
            println!("A 500 m/s burn takes {:.1} seconds", burn.duration)
        }
    }
    Ok(())
}
