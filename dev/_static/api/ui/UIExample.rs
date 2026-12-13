use krpc::ui::Ui;

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("User Interface Example");
    let conn = krpc::Connection::connect(options)?;
    Ui::new(&conn).message(
        "Hello, World!",
        Some(10.0),
        None,
        None,
        None,
    )?;
    Ok(())
}
