use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let resources = vessel.resources()?;
    // [docs]
    let e = Expression::bind(&conn);
    let amount = resources.amount_call("LiquidFuel");
    let expr = e.if_then(
        &e.less_than(&e.call(&amount)?, &e.constant_double(100.0)?)?,
        &e.throw(
            "KRPC",
            "InvalidOperationException",
            &e.constant_string("not enough fuel")?,
        )?,
    )?;
    expr.run::<()>(())?;
    // [/docs]
    Ok(())
}
