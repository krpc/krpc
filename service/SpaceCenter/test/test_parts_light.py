import unittest

from krpc.services.stdlib import ColorRGB
from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsLight(TestCase):
    @classmethod
    def setUpClass(cls):
        parts = cls.launch("Parts").parts
        cls.light = parts.with_name("spotLight1")[0].light

    def test_light(self):
        self.assertFalse(self.light.active)
        self.assertEqual(0, self.light.power_usage)
        self.light.active = True
        while not self.light.active:
            self.wait()
        self.assertTrue(self.light.active)
        self.wait(0.2)
        self.assertAlmostEqual(0.04, self.light.power_usage)
        self.light.active = False
        while self.light.active:
            self.wait()
        self.assertFalse(self.light.active)
        self.assertEqual(0, self.light.power_usage)

    def test_color(self):
        self.assertEqual((1, 1, 1), self.light.color)
        self.light.active = True
        while not self.light.active:
            self.wait()
        self.light.color = ColorRGB(1, 0, 0)
        self.assertAlmostEqual((1, 0, 0), self.light.color)
        self.wait(0.2)
        self.light.color = ColorRGB(0, 1, 0)
        self.assertAlmostEqual((0, 1, 0), self.light.color)
        self.wait(0.2)
        self.light.color = ColorRGB(0, 0, 1)
        self.assertAlmostEqual((0, 0, 1), self.light.color)
        self.wait(0.2)
        self.light.color = ColorRGB(1, 1, 1)
        self.assertEqual((1, 1, 1), self.light.color)
        self.light.active = False
        while self.light.active:
            self.wait()


class TestPartsLightEditor(EditorCraft, TestCase):
    craft = "Parts"

    def test_light(self):
        light = self.parts.with_name("spotLight1")[0].light
        self.assertFalse(light.active)
        self.assertEqual(0, light.power_usage)
        try:
            light.active = True
            self.wait_until(lambda: light.active, message="the light to switch on")
            self.assertAlmostEqual(0.04, light.power_usage)
        finally:
            light.active = False
        self.wait_while(lambda: light.active, message="the light to switch off")


if __name__ == "__main__":
    unittest.main()
