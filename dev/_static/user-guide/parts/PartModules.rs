use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let parts = vessel.parts()?;
    // [docs]
    // Print the fields the right-click menu shows for each engine
    let engines = parts.modules_with_name("ModuleEngines")?;
    for engine in &engines {
        let title = engine.part()?.title()?;
        for field in engine.field_list()? {
            if !field.visible()? {
                continue;
            }
            println!("{title} {} {}", field.gui_name()?, field.value()?);
        }
    }

    // Limit the thrust of each engine to half
    for engine in &engines {
        for field in engine.field_list()? {
            if field.name()? == "thrustPercentage" {
                field.set_float_value(50.0)?;
            }
        }
    }

    // Extend the solar panels, as their Extend button does
    let panels = parts.modules_with_name("ModuleDeployableSolarPanel")?;
    for panel in &panels {
        for event in panel.event_list()? {
            if event.name()? == "Extend" && event.active()? {
                event.trigger()?;
            }
        }
    }
    // [/docs]
    Ok(())
}
