use std::collections::HashMap;

use krpc::krpc::{Expression, Type};
use krpc::space_center::{Parachute, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    // [docs]
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);

    // for parachute in &parachutes {
    //     parachute.deploy()?;
    // }
    let parachute = e.variable(
        "parachute",
        &t.class_type("SpaceCenter", "Parachute")?,
    )?;
    let deploy = e.call_with_arguments(
        &Parachute::deploy_call_template(),
        &HashMap::from([(0, parachute.clone())]),
    )?;
    let parachutes = e.call(&parts.parachutes_call())?;
    let program = e.block_with_variables(
        &[parachute.clone()],
        &[e.for_each(&parachute, &parachutes, &deploy)?],
    )?;

    program.run::<()>(())?;
    // [/docs]
    Ok(())
}
