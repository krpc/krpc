use std::collections::HashMap;

use krpc::krpc::{Expression, Type};
use krpc::space_center::{Engine, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);

    // A function taking an engine, returning true if it is out of fuel
    let engine_type = t.class_type("SpaceCenter", "Engine")?;
    let engine = e.parameter("engine", &engine_type)?;
    let has_fuel = e.call_with_arguments(
        &Engine::has_fuel_call_template(),
        &HashMap::from([(0, engine.clone())]),
    )?;
    let out_of_fuel = e.lambda(&[engine], &e.not(&has_fuel)?)?;

    // Whether any engine satisfies it
    let engines = e.call(&parts.engines_call())?;
    let expr = e.any(&engines, &out_of_fuel)?;

    let event = expr.event()?;
    event.wait()?;
    println!("An engine has run out of fuel");
    Ok(())
}
