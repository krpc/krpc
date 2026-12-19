use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    // [docs]
    let parts = space_center.editor()?.vessel()?.parts()?;
    for bay in parts.cargo_bays()? {
        bay.set_open(true)?;
        println!("{}", bay.part()?.title()?);
    }
    // [/docs]
    Ok(())
}
