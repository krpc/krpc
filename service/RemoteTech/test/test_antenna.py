import unittest

from krpctools.game.ksp import TestCase


class TestAntenna(TestCase):
    mods = ["RemoteTech"]

    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("RemoteTech")
        cls.space_center = cls.connect().space_center
        cls.rt = cls.connect().remote_tech
        cls.other_vessel = next(iter(cls.vessel.parts.decouplers)).decouple()
        cls.antenna = cls.rt.antenna(
            next(iter(cls.vessel.parts.with_name("RTShortDish2")))
        )

    def test_antenna(self):
        self.assertEqual("RTShortDish2", self.antenna.part.name)
        self.assertFalse(self.antenna.has_connection)
        self.assertEqual(self.rt.Target.none, self.antenna.target)

    def test_module(self):
        # An antenna is the part's antenna module, which part.modules returns
        # as an antenna
        Module = self.space_center.Module
        module = next(
            m for m in self.antenna.part.modules if m.name == "ModuleRTAntenna"
        )
        self.assertIsInstance(self.antenna, Module)
        self.assertIsInstance(module, self.rt.Antenna)
        self.assertEqual(self.antenna, module)
        self.assertEqual(self.antenna.part, Module.part.__get__(self.antenna))

    def test_target_active_vessel(self):
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        self.antenna.target = self.rt.Target.active_vessel
        self.wait()
        self.assertEqual(self.rt.Target.active_vessel, self.antenna.target)
        self.wait()
        self.antenna.target = self.rt.Target.none

    def test_target_body(self):
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        self.antenna.target_body = self.space_center.bodies["Jool"]
        self.wait()
        self.assertEqual(self.rt.Target.celestial_body, self.antenna.target)
        self.assertEqual("Jool", self.antenna.target_body.name)
        self.wait()
        self.antenna.target = self.rt.Target.none

    def test_target_ground_station(self):
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        self.antenna.target_ground_station = "Mission Control"
        self.wait()
        self.assertEqual(self.rt.Target.ground_station, self.antenna.target)
        self.assertEqual("Mission Control", self.antenna.target_ground_station)
        self.wait()
        self.antenna.target = self.rt.Target.none

    def test_target_invalid_setter_raises(self):
        # Only none and active_vessel can be assigned directly; other targets
        # are set via the typed target_body/target_ground_station/target_vessel
        # setters
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        with self.assertRaises(ValueError):
            self.antenna.target = self.rt.Target.celestial_body

    def test_target_body_getter_wrong_type_raises(self):
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        with self.assertRaises(RuntimeError):
            _ = self.antenna.target_body

    def test_target_ground_station_getter_wrong_type_raises(self):
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        with self.assertRaises(RuntimeError):
            _ = self.antenna.target_ground_station

    def test_target_vessel_getter_wrong_type_raises(self):
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        with self.assertRaises(RuntimeError):
            _ = self.antenna.target_vessel

    def test_target_unknown_ground_station_raises(self):
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        with self.assertRaises(ValueError):
            self.antenna.target_ground_station = "Nowhere"

    def test_target_vessel(self):
        self.assertEqual("RemoteTech Ship", self.other_vessel.name)
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        self.antenna.target_vessel = self.other_vessel
        self.wait()
        self.assertEqual(self.rt.Target.vessel, self.antenna.target)
        self.assertEqual("RemoteTech Ship", self.antenna.target_vessel.name)
        self.wait()
        self.antenna.target = self.rt.Target.none


class TestAntennaEditor(TestCase):
    mods = ["RemoteTech"]

    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.enter_editor("VAB", craft="RemoteTech")
        conn = cls.connect()
        cls.rt = conn.remote_tech
        cls.unsupported = conn.krpc.UnsupportedSceneException
        parts = conn.space_center.editor.vessel.parts
        cls.antenna = cls.rt.antenna(parts.with_name("RTShortDish2")[0])

    @classmethod
    def tearDownClass(cls):
        cls.leave_editor()

    def test_antenna(self):
        self.assertEqual("RTShortDish2", self.antenna.part.name)
        self.assertEqual(self.rt.Target.none, self.antenna.target)
        for name in ("has_connection", "target_vessel"):
            with self.subTest(member=name):
                self.assertRaises(self.unsupported, getattr, self.antenna, name)


if __name__ == "__main__":
    unittest.main()
