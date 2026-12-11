import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsResourceHarvester(TestCase):
    @classmethod
    def setUpClass(cls):
        # Always reload the save and relaunch so the drills are tested on a
        # pristine vessel rather than whatever state a previous test left behind.
        # Launch from the VAB and teleport the craft to the Greater Flats on Minmus,
        # a flat expanse with good ore concentration where the drills can actually
        # extract (the KSC launchpad has negligible ore).
        cls.vessel = cls.launch("PartsHarvester", always_load=True)
        cls.set_landed("Minmus", -4.794139, -11.575088)
        space_center = cls.connect().space_center
        cls.state = space_center.DeployableState
        parts = cls.vessel.parts
        cls.control = cls.vessel.control
        cls.drills = parts.resource_harvesters
        cls.drill_part = parts.with_name("RadialDrill")[0]
        cls.drill = cls.drill_part.resource_harvester

    def drill_length(self):
        lower, upper = self.drill_part.bounding_box(self.drill_part.reference_frame)
        return max(b - a for a, b in zip(lower, upper))

    def check_inactive_properties(self):
        self.assertEqual(0, self.drill.thermal_efficiency)
        self.assertEqual(0, self.drill.extraction_rate)
        self.assertGreater(self.drill.core_temperature, 0)
        self.assertEqual(500, self.drill.optimum_core_temperature)

    def test_operate(self):
        self.assertEqual(self.state.retracted, self.drill.state)
        self.assertFalse(self.drill.deployed)
        self.assertFalse(self.drill.active)
        self.check_inactive_properties()
        retracted_length = self.drill_length()

        self.drill.deployed = True
        self.wait()

        self.assertEqual(self.state.deploying, self.drill.state)
        self.assertFalse(self.drill.deployed)
        self.assertFalse(self.drill.active)
        self.check_inactive_properties()

        while self.drill.state == self.state.deploying:
            self.wait()

        self.assertEqual(self.state.deployed, self.drill.state)
        self.assertTrue(self.drill.deployed)
        self.assertFalse(self.drill.active)
        self.check_inactive_properties()
        # The bounding box follows the drill as it extends
        self.assertGreater(self.drill_length(), retracted_length + 0.1)

        ore_before = self.vessel.resources.amount("Ore")
        self.drill.active = True
        self.wait(3)

        self.assertEqual(self.state.deployed, self.drill.state)
        self.assertTrue(self.drill.deployed)
        self.assertTrue(self.drill.active)
        self.assertGreater(self.vessel.resources.amount("Ore"), ore_before)
        self.assertGreater(self.drill.extraction_rate, 0)
        self.assertGreater(self.drill.thermal_efficiency, 0)
        self.assertLess(self.drill.thermal_efficiency, 1)
        self.assertGreater(self.drill.core_temperature, 0)
        self.assertEqual(500, self.drill.optimum_core_temperature)

        self.drill.active = False
        self.wait(3)

        self.assertEqual(self.state.deployed, self.drill.state)
        self.assertTrue(self.drill.deployed)
        self.assertFalse(self.drill.active)
        self.check_inactive_properties()

        self.drill.deployed = False
        self.wait()

        self.assertEqual(self.state.retracting, self.drill.state)
        self.assertFalse(self.drill.deployed)
        self.assertFalse(self.drill.active)
        self.check_inactive_properties()

        while self.drill.state == self.state.retracting:
            self.wait()

        self.assertEqual(self.state.retracted, self.drill.state)
        self.assertFalse(self.drill.deployed)
        self.assertFalse(self.drill.active)
        self.check_inactive_properties()
        self.assertAlmostEqual(retracted_length, self.drill_length(), delta=0.05)

    def test_activate_when_not_deployed(self):
        self.assertFalse(self.drill.deployed)
        self.assertFalse(self.drill.active)
        self.drill.active = True
        self.assertFalse(self.drill.deployed)
        self.assertFalse(self.drill.active)

    def test_activate_while_deploying(self):
        # An activation requested during the deploy animation is deferred and
        # applied when the deploy completes, rather than silently dropped.
        self.assertEqual(self.state.retracted, self.drill.state)
        self.drill.deployed = True
        self.drill.active = True
        self.wait()
        self.assertEqual(self.state.deploying, self.drill.state)
        self.assertFalse(self.drill.active)
        self.wait_until(
            lambda: self.drill.active,
            message="drill to activate after its deploy completes",
        )
        self.assertTrue(self.drill.active)
        # Return the drill to its retracted state for the other tests
        self.drill.active = False
        self.wait_until(
            lambda: self.drill.state == self.state.deployed,
            message="drill to deactivate",
        )
        self.drill.deployed = False
        self.wait_until(
            lambda: self.drill.state == self.state.retracted, message="drill to retract"
        )

    def test_control(self):
        for drill in self.drills:
            self.assertEqual(self.state.retracted, drill.state)
            self.assertFalse(drill.deployed)
            self.assertFalse(drill.active)

        self.control.resource_harvesters = True
        self.wait()

        self.assertFalse(self.control.resource_harvesters)
        for drill in self.drills:
            self.assertEqual(self.state.deploying, drill.state)
            self.assertFalse(drill.deployed)
            self.assertFalse(drill.active)

        for drill in self.drills:
            while drill.state == self.state.deploying:
                self.wait()

        self.assertTrue(self.control.resource_harvesters)
        for drill in self.drills:
            self.assertEqual(self.state.deployed, drill.state)
            self.assertTrue(drill.deployed)
            self.assertFalse(drill.active)

        ore_before = self.vessel.resources.amount("Ore")
        self.control.resource_harvesters_active = True
        self.wait(3)

        self.assertTrue(self.control.resource_harvesters_active)
        self.assertGreater(self.vessel.resources.amount("Ore"), ore_before)
        for drill in self.drills:
            self.assertEqual(self.state.deployed, drill.state)
            self.assertTrue(drill.deployed)
            self.assertTrue(drill.active)
            self.assertGreater(drill.extraction_rate, 0)
            self.assertGreater(drill.thermal_efficiency, 0)
            self.assertLess(drill.thermal_efficiency, 1)
            self.assertGreater(drill.core_temperature, 0)
            self.assertEqual(500, drill.optimum_core_temperature)

        self.control.resource_harvesters_active = False
        self.wait(3)

        self.assertFalse(self.control.resource_harvesters_active)
        for drill in self.drills:
            self.assertEqual(self.state.deployed, drill.state)
            self.assertTrue(drill.deployed)
            self.assertFalse(drill.active)

        self.control.resource_harvesters = False
        self.wait()

        self.assertFalse(self.control.resource_harvesters)
        for drill in self.drills:
            self.assertEqual(self.state.retracting, drill.state)
            self.assertFalse(drill.deployed)
            self.assertFalse(drill.active)

        for drill in self.drills:
            while drill.state == self.state.retracting:
                self.wait()

        self.assertFalse(self.control.resource_harvesters)
        for drill in self.drills:
            self.assertEqual(self.state.retracted, drill.state)
            self.assertFalse(drill.deployed)
            self.assertFalse(drill.active)


class TestPartsResourceHarvesterEditor(EditorCraft, TestCase):
    craft = "PartsHarvester"

    def test_deploy(self):
        state = self.connect().space_center.DeployableState
        drill = self.parts.with_name("RadialDrill")[0].resource_harvester
        self.assertEqual(500, drill.optimum_core_temperature)
        self.assertEqual(state.retracted, drill.state)
        self.assertFalse(drill.deployed)
        drill.deployed = True
        self.wait_until(lambda: drill.deployed, message="the drill to deploy")
        self.assertEqual(state.deployed, drill.state)
        drill.deployed = False
        self.wait_until(
            lambda: drill.state == state.retracted, message="the drill to retract"
        )
        self.assert_flight_only(drill, "active", "extraction_rate", "core_temperature")


if __name__ == "__main__":
    unittest.main()
