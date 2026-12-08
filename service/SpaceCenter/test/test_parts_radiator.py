import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsRadiator(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsRadiator")
        parts = vessel.parts
        cls.control = vessel.control
        cls.state = cls.connect().space_center.DeployableState
        cls.radiators = parts.radiators
        cls.radiator = parts.with_name("foldingRadMed")[0].radiator
        cls.radiator_break = parts.with_name("foldingRadSmall")[0].radiator
        cls.fixed_radiator = parts.with_name("radPanelSm")[0].radiator

    def test_fixed_radiator(self):
        self.assertFalse(self.fixed_radiator.deployable)
        self.assertTrue(self.fixed_radiator.deployed)
        self.assertEqual(self.state.deployed, self.fixed_radiator.state)

    def test_extendable_radiator(self):
        self.assertTrue(self.radiator.deployable)
        self.assertFalse(self.radiator.deployed)
        self.assertEqual(self.state.retracted, self.radiator.state)
        self.radiator.deployed = True
        while self.radiator.state == self.state.retracted:
            self.wait()
        self.assertFalse(self.radiator.deployed)
        self.assertEqual(self.state.deploying, self.radiator.state)
        while self.radiator.state == self.state.deploying:
            self.wait()
        self.assertTrue(self.radiator.deployed)
        self.assertEqual(self.state.deployed, self.radiator.state)
        self.radiator.deployed = False
        while self.radiator.state == self.state.deployed:
            self.wait()
        self.assertFalse(self.radiator.deployed)
        self.assertEqual(self.state.retracting, self.radiator.state)
        while self.radiator.state == self.state.retracting:
            self.wait()
        self.assertFalse(self.radiator.deployed)
        self.assertEqual(self.state.retracted, self.radiator.state)

    def test_control_radiators(self):
        self.assertFalse(self.control.radiators)
        self.control.radiators = True
        for radiator in self.radiators:
            if radiator.deployable:
                while radiator.state == self.state.deploying:
                    self.wait()
            self.assertTrue(radiator.deployed)
        self.assertTrue(self.control.radiators)
        self.control.radiators = False
        for radiator in self.radiators:
            if radiator.deployable:
                while radiator.state != self.state.retracted:
                    self.wait()
                self.assertFalse(radiator.deployed)
        self.assertFalse(self.control.radiators)


class TestPartsRadiatorBreak(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsRadiator")
        parts = vessel.parts
        cls.control = vessel.control
        cls.state = cls.connect().space_center.DeployableState
        cls.radiator = parts.with_name("foldingRadSmall")[0].radiator

    def test_break_radiator(self):
        self.assertEqual(self.state.retracted, self.radiator.state)
        self.radiator.deployed = True
        while self.radiator.state == self.state.deploying:
            self.wait()
        self.control.activate_next_stage()
        while self.radiator.state != self.state.broken:
            self.wait()
        self.assertEqual(self.state.broken, self.radiator.state)


class TestPartsRadiatorEditor(EditorCraft, TestCase):
    craft = "PartsRadiator"

    def test_deploy(self):
        state = self.connect().space_center.DeployableState
        radiator = self.parts.with_name("foldingRadMed")[0].radiator
        fixed = self.parts.with_name("radPanelSm")[0].radiator
        self.assertTrue(fixed.deployed)
        self.assertFalse(fixed.deployable)
        self.assertEqual(state.retracted, radiator.state)
        radiator.deployed = True
        self.wait_until(lambda: radiator.deployed, message="the radiator to deploy")
        radiator.deployed = False
        self.wait_until(
            lambda: radiator.state == state.retracted,
            message="the radiator to retract",
        )


if __name__ == "__main__":
    unittest.main()
