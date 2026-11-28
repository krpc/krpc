import os
import shutil
import tempfile
import unittest
import unittest.mock
from importlib.resources import files

from krpctools.game import install
from krpctools.game.ksp import KSP
from krpctools.game.ksp.game import server_settings
from krpctools.game.windows import positions


def _shipped_settings():
    return files("krpctools.game.ksp").joinpath("settings.cfg").read_text()


class TestServerSettings(unittest.TestCase):
    def test_defaults_unchanged(self):
        text = _shipped_settings()
        self.assertEqual(text, server_settings(text, None, None))

    def test_address(self):
        text = server_settings(_shipped_settings(), "127.0.0.3", None)
        self.assertNotIn("127.0.0.1", text)
        self.assertEqual(3, text.count("value = 127.0.0.3"))

    def test_local_socket_path(self):
        text = server_settings(_shipped_settings(), "127.0.0.3", "/run/krpc-2.sock")
        start = text.index("ProtocolBuffersOverLocalSocket")
        server = text[start : text.index("mainWindowPosition")]
        self.assertIn("key = localsocket_path", server)
        self.assertIn("value = /run/krpc-2.sock", server)
        self.assertEqual(text.count("{"), text.count("}"))


class TestCopyInstall(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.install = os.path.join(self.dir, "KSP")
        for path in [
            "buildID.txt",
            "settings.cfg",
            "KSP.log",
            "Logs/x.log",
            "KSP_Data/data",
            "GameData/Squad/part.cfg",
            "GameData/SquadExpansion/part.cfg",
            "GameData/kRPC/KRPC.dll",
            "GameData/MechJeb2/MechJeb2.dll",
            "saves/default/persistent.sfs",
            "saves/krpctest/persistent.sfs",
            "saves/krpctest/Ships/SPH/Aeris 4A.craft",
        ]:
            self.write(os.path.join(self.install, path), path)
        self.ksp = KSP(directory=self.install)

    def tearDown(self):
        shutil.rmtree(self.dir, ignore_errors=True)

    @staticmethod
    def write(path, text):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(text)

    def listing(self, root):
        return sorted(
            os.path.relpath(os.path.join(directory, name), root).replace(os.sep, "/")
            for directory, _, names in os.walk(root)
            for name in names
        )

    def test_copy_leaves_out_mods_and_logs(self):
        self.ksp.use_instance(2)
        copy = os.path.join(self.dir, "KSP-copies", "2")
        self.assertEqual(copy, self.ksp.game_dir())
        self.assertEqual(
            [
                "GameData/Squad/part.cfg",
                "GameData/SquadExpansion/part.cfg",
                "KSP_Data/data",
                "buildID.txt",
                "saves/default/persistent.sfs",
                "saves/krpctest/Ships/SPH/Aeris 4A.craft",
                "saves/krpctest/persistent.sfs",
                "settings.cfg",
            ],
            self.listing(copy),
        )

    def test_instance_address_and_socket(self):
        with unittest.mock.patch.dict(os.environ, {"XDG_RUNTIME_DIR": "/run/user/1"}):
            self.ksp.use_instance(2, os.path.join(self.dir, "copies"))
        self.assertEqual("127.0.0.3", self.ksp.address)
        self.assertEqual("127.0.0.3", self.ksp.server_address)
        self.assertTrue(self.ksp.stops_with_process)
        self.assertEqual("/run/user/1/krpc-2.sock", self.ksp.local_socket_path)

    def test_instance_socket_without_a_runtime_directory(self):
        with (
            unittest.mock.patch.dict(os.environ, {"XDG_RUNTIME_DIR": ""}),
            unittest.mock.patch("getpass.getuser", return_value="jeb"),
        ):
            self.ksp.use_instance(2, os.path.join(self.dir, "copies"))
        self.assertEqual("/tmp/krpc-jeb-2.sock", self.ksp.local_socket_path)

    def test_first_instance_is_the_install(self):
        self.ksp.use_instance(0)
        self.assertEqual(self.install, self.ksp.game_dir())
        self.assertEqual("127.0.0.1", self.ksp.address)
        self.assertIsNone(self.ksp.server_address)
        self.assertIsNone(self.ksp.local_socket_path)

    def test_copy_of_an_install_without_settings(self):
        os.remove(os.path.join(self.install, "settings.cfg"))
        self.ksp.use_instance(1, os.path.join(self.dir, "copies"))
        copy = os.path.join(self.dir, "copies", "1")
        self.assertFalse(os.path.exists(os.path.join(copy, "settings.cfg")))

    def test_copy_kept_and_settings_updated(self):
        copy = os.path.join(self.dir, "copies", "1")
        KSP(directory=self.install).use_instance(1, os.path.join(self.dir, "copies"))
        self.write(os.path.join(copy, "marker"), "kept")
        self.write(os.path.join(self.install, "settings.cfg"), "new settings")
        KSP(directory=self.install).use_instance(1, os.path.join(self.dir, "copies"))
        self.assertTrue(os.path.exists(os.path.join(copy, "marker")))
        with open(os.path.join(copy, "settings.cfg"), encoding="utf-8") as f:
            self.assertEqual("new settings", f.read())

    def test_copy_takes_new_craft(self):
        copy = os.path.join(self.dir, "copies", "1")
        KSP(directory=self.install).use_instance(1, os.path.join(self.dir, "copies"))
        shutil.rmtree(os.path.join(copy, "saves", "krpctest", "Ships"))
        self.write(
            os.path.join(
                self.install, "saves", "krpctest", "Ships", "VAB", "New.craft"
            ),
            "new craft",
        )
        KSP(directory=self.install).use_instance(1, os.path.join(self.dir, "copies"))
        ships = os.path.join(copy, "saves", "krpctest", "Ships")
        self.assertTrue(os.path.exists(os.path.join(ships, "SPH", "Aeris 4A.craft")))
        self.assertTrue(os.path.exists(os.path.join(ships, "VAB", "New.craft")))

    def test_copy_remade_for_another_build(self):
        copy = os.path.join(self.dir, "copies", "1")
        KSP(directory=self.install).use_instance(1, os.path.join(self.dir, "copies"))
        self.write(os.path.join(copy, "marker"), "stale")
        self.write(os.path.join(self.install, "buildID.txt"), "another build")
        KSP(directory=self.install).use_instance(1, os.path.join(self.dir, "copies"))
        self.assertFalse(os.path.exists(os.path.join(copy, "marker")))


class TestWindowPositions(unittest.TestCase):
    def test_one_window_at_the_corner(self):
        self.assertEqual([(10, 20)], positions(1, (960, 720), (10, 20, 3840, 2120)))

    def test_grid_fits(self):
        # Four 960x720 windows fit side by side or in two rows. Two rows leave more room.
        self.assertEqual(
            [(0, 40), (960, 40), (0, 760), (960, 760)],
            positions(4, (960, 720), (0, 40, 3840, 2120)),
        )

    def test_six_windows_in_two_rows_of_three(self):
        # On a 4K monitor below a 40 pixel panel
        self.assertEqual(
            [(0, 40), (960, 40), (1920, 40), (0, 760), (960, 760), (1920, 760)],
            positions(6, (960, 720), (0, 40, 3840, 2080)),
        )

    def test_grid_shape_follows_the_area(self):
        self.assertEqual(
            [(0, 0), (100, 0), (200, 0)], positions(3, (100, 100), (0, 0, 1000, 100))
        )

    def test_windows_overlap_on_a_small_area(self):
        # Three columns of 960 on 1920: each column steps by 480, and the last one ends
        # at the edge
        self.assertEqual(
            [(0, 0), (480, 0), (960, 0)], positions(3, (960, 720), (0, 0, 1920, 720))
        )

    def test_window_larger_than_the_area(self):
        self.assertEqual([(0, 0), (0, 0)], positions(2, (2000, 2000), (0, 0, 100, 100)))


class TestGameSettings(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        with open(os.path.join(self.dir, "settings.cfg"), "w", encoding="utf-8") as f:
            f.write("the player's settings")
        self.ksp = KSP(directory=self.dir)

    def tearDown(self):
        shutil.rmtree(self.dir, ignore_errors=True)

    def settings(self):
        with open(os.path.join(self.dir, "settings.cfg"), encoding="utf-8") as f:
            return f.read()

    def test_installs_the_tests_settings(self):
        self.ksp.install_game_settings()
        self.assertIn("SCREEN_RESOLUTION_WIDTH = 960", self.settings())

    def test_first_install_keeps_the_players_settings(self):
        self.ksp.install_game_settings()
        self.ksp.install_game_settings()
        with open(os.path.join(self.dir, "settings.cfg.bak"), encoding="utf-8") as f:
            self.assertEqual("the player's settings", f.read())

    def test_keep_game_settings(self):
        self.ksp.game_settings = False
        with (
            unittest.mock.patch.object(KSP, "install_krpc"),
            unittest.mock.patch.object(KSP, "install_addon"),
            unittest.mock.patch.object(
                KSP, "krpc_source", return_value=(self.dir, None)
            ),
        ):
            self.ksp.install_mods = False
            self.ksp.check_install = False
            install.install(self.ksp)
        self.assertEqual("the player's settings", self.settings())

    def test_keep_game_settings_restores_the_players_settings(self):
        self.ksp.install_game_settings()
        self.ksp.restore_game_settings()
        self.assertEqual("the player's settings", self.settings())
        self.assertFalse(os.path.exists(os.path.join(self.dir, "settings.cfg.bak")))


if __name__ == "__main__":
    unittest.main()
