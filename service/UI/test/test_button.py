import unittest

from krpc.services.stdlib import ColorRGBA
from krpctools.game.ksp import TestCase


class TestButton(TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.conn = cls.connect()
        cls.destroyed = cls.conn.krpc.ObjectDestroyedException
        cls.canvas = cls.connect().ui.stock_canvas

    def test_button(self):
        button = self.canvas.add_button("Foo")
        self.assertIsNotNone(button.rect_transform)
        self.assertTrue(button.visible)
        self.assertIsNotNone(button.text)
        self.assertEqual("Foo", button.text.content)
        self.assertFalse(button.clicked)
        button.remove()
        self.assertRaises(self.destroyed, button.remove)

    def test_base_classes(self):
        button = self.canvas.add_button("Foo")
        self.assertIsInstance(button, self.conn.ui.Control)
        self.assertIsInstance(button, self.conn.ui.Object)
        self.assertIsInstance(self.canvas, self.conn.ui.Container)
        button.remove()

    def test_input_controls(self):
        controls = [
            self.canvas.add_toggle("Foo"),
            self.canvas.add_slider(),
            self.canvas.add_input_field(),
            self.canvas.add_dropdown(),
        ]
        for control in controls:
            self.assertIsInstance(control, self.conn.ui.InputControl)
            self.assertIsInstance(control, self.conn.ui.Control)
            # A member of the base class, called through the base class
            self.conn.ui.InputControl.changed.__set__(control, True)
            self.assertTrue(control.changed)
            control.changed = False
            self.assertFalse(self.conn.ui.InputControl.changed.__get__(control))
            control.remove()
        button = self.canvas.add_button("Foo")
        self.assertNotIsInstance(button, self.conn.ui.InputControl)
        button.remove()

    def test_base_class_members(self):
        # A member of a base class, called through the base class on a button
        button = self.canvas.add_button("Foo")
        self.conn.ui.Object.visible.__set__(button, False)
        self.assertFalse(button.visible)
        self.conn.ui.Object.remove(button)
        self.assertRaises(self.destroyed, button.remove)

    def test_the_label_cannot_be_removed_on_its_own(self):
        # The label is part of the button, so it goes when the button goes.
        button = self.canvas.add_button("Foo")
        self.assertRaises(RuntimeError, button.text.remove)
        button.remove()

    def test_pressed(self):
        # Pressing needs a pointer, which a test does not have, so this covers that a
        # button that has never been touched is not reported as held down.
        button = self.canvas.add_button("Foo")
        self.assertFalse(button.pressed)
        button.remove()

    def test_color(self):
        # Tinting the control is how a script shows a state of its own, such as an
        # engaged autopilot, the way the game's own interfaces do.
        button = self.canvas.add_button("Foo")
        self.assertEqual((1, 1, 1, 1), button.color)
        button.color = ColorRGBA(0, 1, 0, 1)
        self.assertEqual((0, 1, 0, 1), button.color)
        button.remove()

    def test_tooltip(self):
        # The tooltip is only shown while the pointer rests on the control, which a
        # test does not have, so this covers the round trip.
        button = self.canvas.add_button("Foo")
        self.assertEqual("", button.tooltip)
        button.tooltip = "Runs the self test"
        self.assertEqual("Runs the self test", button.tooltip)
        button.tooltip = ""
        self.assertEqual("", button.tooltip)
        button.remove()

    def test_interactable(self):
        button = self.canvas.add_button("Foo")
        self.assertTrue(button.interactable)
        button.interactable = False
        self.assertFalse(button.interactable)
        self.assertTrue(button.visible)
        button.interactable = True
        self.assertTrue(button.interactable)
        button.remove()


if __name__ == "__main__":
    unittest.main()
