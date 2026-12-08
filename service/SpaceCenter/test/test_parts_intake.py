import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsIntake(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsIntake")
        parts = vessel.parts
        cls.control = vessel.control
        cls.intakes = parts.intakes
        cls.intake = parts.with_name("airScoop")[0].intake

    def test_properties(self):
        self.assertEqual(15, self.intake.speed)
        self.assertAlmostEqual(4.15, self.intake.flow, delta=0.05)
        self.assertAlmostEqual(0.0031, self.intake.area)

    def test_open_and_close(self):
        self.assertTrue(self.intake.open)
        self.intake.open = False
        self.assertFalse(self.intake.open)
        self.intake.open = True
        self.assertTrue(self.intake.open)

    def test_control_open_and_close(self):
        self.assertTrue(self.control.intakes)
        self.control.intakes = False
        self.wait()
        for intake in self.intakes:
            self.assertFalse(intake.open)
        self.assertFalse(self.control.intakes)
        self.control.intakes = True
        self.wait()
        for intake in self.intakes:
            self.assertTrue(intake.open)
        self.assertTrue(self.control.intakes)


class TestPartsIntakeEditor(EditorCraft, TestCase):
    craft = "PartsIntake"

    def test_open_and_close(self):
        intake = self.parts.with_name("airScoop")[0].intake
        self.assertAlmostEqual(0.0031, intake.area)
        self.assertTrue(intake.open)
        self.check_toggle(intake, "open")
        self.assert_flight_only(intake, "speed", "flow")


if __name__ == "__main__":
    unittest.main()
