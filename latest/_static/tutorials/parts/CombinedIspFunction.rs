use std::collections::HashMap;

use krpc::krpc::{Expression, Type};
use krpc::space_center::{Engine, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    // [docs]
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);
    let engine =
        e.parameter("engine", &t.class_type("SpaceCenter", "Engine")?)?;
    let params = [engine.clone()];
    let args = HashMap::from([(0, engine)]);

    // The engine's properties, each called on the parameter
    let active =
        e.call_with_arguments(&Engine::active_call_template(), &args)?;
    let has_fuel =
        e.call_with_arguments(&Engine::has_fuel_call_template(), &args)?;
    let thrust = e.call_with_arguments(
        &Engine::available_thrust_call_template(),
        &args,
    )?;
    let isp = e.call_with_arguments(
        &Engine::specific_impulse_call_template(),
        &args,
    )?;

    // The active engines with fuel
    let fueled =
        e.lambda(&params, &e.conditional_and(&active, &has_fuel)?)?;
    let engines = e.where_(&e.call(&parts.engines_call())?, &fueled)?;

    let total_thrust =
        e.sum(&e.select(&engines, &e.lambda(&params, &thrust)?)?)?;
    let fuel_consumption = e.sum(&e.select(
        &engines,
        &e.lambda(&params, &e.divide(&thrust, &isp)?)?,
    )?)?;

    let combined_isp =
        e.divide(&total_thrust, &fuel_consumption)?.run::<f32>(())?;
    // [/docs]
    println!("Combined Isp = {combined_isp:.0} seconds");
    Ok(())
}
