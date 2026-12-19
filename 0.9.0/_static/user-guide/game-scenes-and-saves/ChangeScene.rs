use std::thread;
use std::time::Duration;

use krpc::krpc::{GameScene, Krpc};

fn main() -> krpc::Result<()> {
    let conn = krpc::Connection::connect(krpc::Options::new())?;
    let k = Krpc::new(&conn);
    // [docs]
    k.set_game_scene(GameScene::SpaceCenter)?;
    while k.game_scene()? != GameScene::SpaceCenter {
        thread::sleep(Duration::from_millis(100));
    }
    // [/docs]
    Ok(())
}
