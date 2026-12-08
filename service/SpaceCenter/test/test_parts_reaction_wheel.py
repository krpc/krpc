import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsReactionWheel(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsReactionWheel")
        parts = vessel.parts
        cls.control = vessel.control
        cls.wheels = parts.reaction_wheels
        cls.wheel = parts.with_name("asasmodule1-2")[0].reaction_wheel

    def test_reaction_wheel(self):
        pos_torque = (30000, 30000, 30000)
        neg_torque = tuple(-x for x in pos_torque)
        self.assertFalse(self.wheel.broken)
        self.assertEqual(pos_torque, self.wheel.max_torque[0])
        self.assertEqual(pos_torque, self.wheel.available_torque[0])
        self.assertEqual(neg_torque, self.wheel.max_torque[1])
        self.assertEqual(neg_torque, self.wheel.available_torque[1])
        self.assertTrue(self.wheel.active)
        self.wheel.active = False
        self.assertFalse(self.wheel.active)
        self.assertEqual(pos_torque, self.wheel.max_torque[0])
        self.assertEqual(neg_torque, self.wheel.max_torque[1])
        self.assertEqual((0, 0, 0), self.wheel.available_torque[0])
        self.assertEqual((0, 0, 0), self.wheel.available_torque[1])
        self.wheel.active = True
        self.assertTrue(self.wheel.active)
        self.assertEqual(pos_torque, self.wheel.max_torque[0])
        self.assertEqual(pos_torque, self.wheel.available_torque[0])
        self.assertEqual(neg_torque, self.wheel.max_torque[1])
        self.assertEqual(neg_torque, self.wheel.available_torque[1])

    def test_authority_limiter(self):
        pos_torque = (30000, 30000, 30000)
        neg_torque = tuple(-x for x in pos_torque)
        self.assertAlmostEqual(1.0, self.wheel.authority_limiter, places=4)
        self.assertEqual(pos_torque, self.wheel.available_torque[0])
        self.assertEqual(neg_torque, self.wheel.available_torque[1])
        self.wheel.authority_limiter = 0.5
        self.assertAlmostEqual(0.5, self.wheel.authority_limiter, places=4)
        self.assertEqual(pos_torque, self.wheel.max_torque[0])
        self.assertEqual(neg_torque, self.wheel.max_torque[1])
        self.assertAlmostEqual(15000, self.wheel.available_torque[0][0], places=0)
        self.assertAlmostEqual(15000, self.wheel.available_torque[0][1], places=0)
        self.assertAlmostEqual(15000, self.wheel.available_torque[0][2], places=0)
        self.assertAlmostEqual(-15000, self.wheel.available_torque[1][0], places=0)
        self.assertAlmostEqual(-15000, self.wheel.available_torque[1][1], places=0)
        self.assertAlmostEqual(-15000, self.wheel.available_torque[1][2], places=0)
        self.wheel.authority_limiter = 1.0
        self.assertAlmostEqual(1.0, self.wheel.authority_limiter, places=4)
        self.assertEqual(pos_torque, self.wheel.available_torque[0])
        self.assertEqual(neg_torque, self.wheel.available_torque[1])

    def test_control(self):
        self.assertTrue(self.control.reaction_wheels)
        self.control.reaction_wheels = False
        self.wait()
        self.assertFalse(self.control.reaction_wheels)
        for wheel in self.wheels:
            self.assertFalse(wheel.active)
        self.control.reaction_wheels = True
        self.wait()
        self.assertTrue(self.control.reaction_wheels)
        for wheel in self.wheels:
            self.assertTrue(wheel.active)


class TestPartsReactionWheelEditor(EditorCraft, TestCase):
    craft = "PartsReactionWheel"

    def test_reaction_wheel(self):
        wheel = self.parts.with_name("asasmodule1-2")[0].reaction_wheel
        pos_torque = (30000, 30000, 30000)
        self.assertFalse(wheel.broken)
        self.assertTrue(wheel.active)
        self.assertEqual(pos_torque, wheel.available_torque[0])
        try:
            wheel.active = False
            self.assertFalse(wheel.active)
            self.assertEqual((0, 0, 0), wheel.available_torque[0])
        finally:
            wheel.active = True
        self.assertTrue(wheel.active)


if __name__ == "__main__":
    unittest.main()
