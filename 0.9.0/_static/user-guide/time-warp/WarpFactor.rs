use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let sc = SpaceCenter::new(&conn);
    // [docs]
    let factor = sc.maximum_rails_warp_factor()?;
    println!("{factor}");
    sc.set_rails_warp_factor(3)?;
    // [/docs]
    Ok(())
}
