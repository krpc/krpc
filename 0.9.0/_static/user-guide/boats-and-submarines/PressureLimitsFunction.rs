use std::collections::HashMap;

use krpc::krpc::{Expression, Type};
use krpc::space_center::{Part, SpaceCenter};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    // [docs]
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);
    let part_type = t.class_type("SpaceCenter", "Part")?;
    let part = e.parameter("part", &part_type)?;
    let params = [part.clone()];

    // The part's properties, each called on the parameter
    let args = HashMap::from([(0, part)]);
    let static_pressure = e.call_with_arguments(
        &Part::static_pressure_call_template(),
        &args,
    )?;
    let dynamic_pressure = e.call_with_arguments(
        &Part::dynamic_pressure_call_template(),
        &args,
    )?;
    let limit =
        e.call_with_arguments(&Part::max_pressure_call_template(), &args)?;
    let title =
        e.call_with_arguments(&Part::title_call_template(), &args)?;

    let over = e.greater_than(
        &e.add(&static_pressure, &dynamic_pressure)?,
        &limit,
    )?;
    let all = e.call(&parts.all_call())?;
    let titles = e.select(
        &e.where_(&all, &e.lambda(&params, &over)?)?,
        &e.lambda(&params, &title)?,
    )?;
    let over_limit = e.to_list(&titles)?.run::<Vec<String>>(())?;
    // [/docs]
    for name in over_limit {
        println!("{name}");
    }
    Ok(())
}
