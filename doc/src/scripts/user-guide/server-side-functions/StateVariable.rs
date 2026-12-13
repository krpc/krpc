use std::thread;
use std::time::Duration;

use krpc::krpc::Expression;
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let e = Expression::bind(&conn);

    // [docs]
    // let mut updates = 0, kept from one evaluation to the next
    let updates = e.state_variable("updates", &e.constant_int(0)?)?;
    // if vessel.thrust() > 0.0 { updates += 1 }
    // return updates
    let thrust = e.call(&vessel.thrust_call())?;
    let firing = e.greater_than(&thrust, &e.constant_float(0.0)?)?;
    let increment =
        e.assign(&updates, &e.add(&updates, &e.constant_int(1)?)?)?;
    let counter = e.block(&[e.if_then(&firing, &increment)?, updates])?;

    let stream = counter.stream::<i32>()?;
    // [/docs]
    loop {
        println!("Updates with the engines firing: {}", stream.get()?);
        thread::sleep(Duration::from_secs(1));
    }
}
