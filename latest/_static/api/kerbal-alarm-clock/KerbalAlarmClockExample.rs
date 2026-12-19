use krpc::kerbal_alarm_clock::{AlarmAction, AlarmType, KerbalAlarmClock};
use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("Kerbal Alarm Clock Example");
    let conn = krpc::Connection::connect(options)?;
    let ut = SpaceCenter::new(&conn).ut()?;

    let alarm = KerbalAlarmClock::new(&conn).create_alarm(
        AlarmType::Raw,
        "My New Alarm",
        ut + 10.0,
    )?;

    alarm.set_notes(
        "10 seconds have now passed since the alarm was created.",
    )?;
    alarm.set_action(AlarmAction::MessageOnly)?;
    Ok(())
}
