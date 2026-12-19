use krpc::krpc::{Expression, Type};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);
    let int_type = t.int()?;

    // let mut total = 0; for x in [1, 2, 3] { total += x }
    let total = e.variable("total", &int_type)?;
    let x = e.variable("x", &int_type)?;
    let values = e.create_list(&[
        e.constant_int(1)?,
        e.constant_int(2)?,
        e.constant_int(3)?,
    ])?;
    let program = e.block_with_variables(
        &[total.clone(), x.clone()],
        &[
            e.assign(&total, &e.constant_int(0)?)?,
            e.for_each(
                &x,
                &values,
                &e.assign(&total, &e.add(&total, &x)?)?,
            )?,
            total,
        ],
    )?;

    let result = program.run::<i32>(())?;
    println!("{result}");
    Ok(())
}
