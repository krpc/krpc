use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let path = vessel.comms()?.control_path()?;
    let site_info = path[0].start_call();
    // [docs]
    let e = Expression::bind(&conn);
    // The Name field of a structure a call returns
    let site = e.call(&site_info)?;
    let expr = e.get_field(&site, "Name")?;
    // [/docs]
    let _ = expr;
    Ok(())
}
