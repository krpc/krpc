import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsResourceDrain(TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("PartsResourceDrain")
        cls.mode = cls.connect().space_center.DrainMode
        cls.drain = cls.vessel.parts.resource_drains[0]

    def resources(self):
        return {x.name: x for x in self.drain.available_resources}

    def test_settings(self):
        drain = self.drain
        self.assertEqual("ReleaseValve", drain.part.name)
        self.assertLessEqual(drain.min_rate, drain.rate)
        self.assertLessEqual(drain.rate, drain.max_rate)
        mode = drain.drain_mode
        try:
            drain.drain_mode = self.mode.vessel
            self.assertEqual(self.mode.vessel, drain.drain_mode)
            drain.drain_mode = self.mode.part
            self.assertEqual(self.mode.part, drain.drain_mode)
        finally:
            drain.drain_mode = mode

    def test_drain(self):
        drain = self.drain
        resources = self.vessel.resources
        drain.drain_mode = self.mode.part
        available = self.resources()
        self.assertLessEqual({"LiquidFuel", "Oxidizer"}, set(available))
        drain.set_resource(available["LiquidFuel"], True)
        drain.set_resource(available["Oxidizer"], False)
        self.assertTrue(drain.check_resource(available["LiquidFuel"]))
        self.assertFalse(drain.check_resource(available["Oxidizer"]))
        drain.rate = drain.max_rate
        fuel = resources.amount("LiquidFuel")
        oxidizer = resources.amount("Oxidizer")
        try:
            drain.start()
            self.wait_until(
                lambda: resources.amount("LiquidFuel") < fuel - 1,
                message="the fuel to drain",
            )
        finally:
            drain.stop()
        self.assertAlmostEqual(oxidizer, resources.amount("Oxidizer"), places=3)
        self.wait(0.5)
        stopped = resources.amount("LiquidFuel")
        self.wait(0.5)
        self.assertAlmostEqual(stopped, resources.amount("LiquidFuel"), places=3)


class TestPartsResourceDrainEditor(EditorCraft, TestCase):
    craft = "PartsResourceDrain"

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.mode = cls.connect().space_center.DrainMode
        cls.drain = cls.parts.resource_drains[0]

    def test_settings(self):
        drain = self.drain
        mode = drain.drain_mode
        rate = drain.rate
        try:
            drain.drain_mode = self.mode.vessel
            self.assertEqual(self.mode.vessel, drain.drain_mode)
            drain.rate = drain.max_rate
            self.assertAlmostEqual(drain.max_rate, drain.rate, places=3)
        finally:
            drain.drain_mode = mode
            drain.rate = rate

    def test_resources(self):
        drain = self.drain
        drain.drain_mode = self.mode.part
        available = {x.name: x for x in drain.available_resources}
        self.assertLessEqual({"LiquidFuel", "Oxidizer"}, set(available))
        fuel = available["LiquidFuel"]
        enabled = drain.check_resource(fuel)
        try:
            drain.set_resource(fuel, not enabled)
            self.assertEqual(not enabled, drain.check_resource(fuel))
        finally:
            drain.set_resource(fuel, enabled)

    def test_flight_members(self):
        self.assertRaises(self.unsupported, self.drain.start)
        self.assertRaises(self.unsupported, self.drain.stop)


if __name__ == "__main__":
    unittest.main()
