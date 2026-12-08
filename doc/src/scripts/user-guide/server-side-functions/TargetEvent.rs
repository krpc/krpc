use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessels = space_center.vessels()?;
    let some_vessel = &vessels[0];
    // [docs]
    let e = Expression::bind(&conn);
    let target = e.call(&space_center.target_vessel_call())?;
    let constant = e.constant_object(krpc::object_id(some_vessel))?;
    let expr = e.equal(&target, &constant)?;
    let event = expr.event()?;
    // [/docs]
    let _ = event;
    Ok(())
}
