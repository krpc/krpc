use krpc::space_center::SpaceCenter;

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let space_center = SpaceCenter::new(&conn);
    let vessel = space_center.active_vessel()?.expect("no vessel");
    let root = vessel.parts()?.root()?;
    let mut stack = vec![(root, 0)];
    while let Some((part, depth)) = stack.pop() {
        let prefix = " ".repeat(depth);
        let attach_mode = if part.axially_attached()? {
            "axial"
        } else {
            "radial"
        };
        println!("{prefix}{} - {attach_mode}", part.title()?);
        for child in part.children()? {
            stack.push((child, depth + 1));
        }
    }
    Ok(())
}
