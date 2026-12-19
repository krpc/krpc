use std::collections::HashMap;

use krpc::krpc::{Expression, Type};
use krpc::space_center::{Control, SpaceCenter};
use krpc::std_lib::StdLib;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let flight = vessel.flight(None)?;
    let control = vessel.control()?;
    let target_pitch = 45.0;
    // [docs]
    let e = Expression::bind(&conn);
    let t = Type::bind(&conn);

    // control.set_pitch(
    //     (0.05 * (target_pitch - flight.pitch()?)).clamp(-1.0, 1.0))?;
    let pitch = e.call(&flight.pitch_call())?;
    let error = e.subtract(&e.constant_double(target_pitch)?, &pitch)?;
    let command = e.call_with_arguments(
        &StdLib::clamp_call_template(),
        &HashMap::from([
            (0, e.multiply(&e.constant_double(0.05)?, &error)?),
            (1, e.constant_double(-1.0)?),
            (2, e.constant_double(1.0)?),
        ]),
    )?;
    let step = e.call_with_arguments(
        &Control::set_pitch_call_template(),
        &HashMap::from([
            (0, e.constant_object(krpc::object_id(&control))?),
            (1, e.cast(&command, &t.float()?)?),
        ]),
    )?;
    step.compile()?;

    loop {
        step.run::<()>(())?;
    }
    // [/docs]
}
