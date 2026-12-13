use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Space Objects Example");
    let conn = krpc::Connection::connect(options)?;
    for vessel in SpaceCenter::new(&conn).space_objects()? {
        let space_object =
            vessel.space_object()?.expect("not a space object");
        if !space_object.tracked()? {
            space_object.start_tracking()?;
            println!("Tracking {}", vessel.name()?);
        }
    }
    Ok(())
}
