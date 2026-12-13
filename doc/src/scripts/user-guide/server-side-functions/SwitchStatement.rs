use krpc::krpc::{Expression, Type};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);
    let int_type = t.int()?;
    let constant = |value| e.constant_int(value);

    // let mut total = 0;
    // for x in [1, 2, 3] {
    //     match x {
    //         1 | 2 => total += 10,
    //         _ => total += 1,
    //     }
    // }
    let total = e.variable("total", &int_type)?;
    let x = e.variable("x", &int_type)?;
    let values =
        e.create_list(&[constant(1)?, constant(2)?, constant(3)?])?;
    let body = e.match_(
        &x,
        &[vec![constant(1)?, constant(2)?], vec![]],
        &[
            e.assign(&total, &e.add(&total, &constant(10)?)?)?,
            e.assign(&total, &e.add(&total, &constant(1)?)?)?,
        ],
    )?;
    let program = e.block_with_variables(
        &[total.clone(), x.clone()],
        &[
            e.assign(&total, &constant(0)?)?,
            e.for_each(&x, &values, &body)?,
            total,
        ],
    )?;

    let result = program.run::<i32>(())?;
    println!("{result}");
    Ok(())
}
