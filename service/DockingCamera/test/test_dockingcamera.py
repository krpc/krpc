import functools
import unittest

from krpc.services.stdlib import ImageFormat
from krpctools.game.images import assert_jpeg, assert_png
from krpctools.game.ksp import TestCase

# The part of each kind of camera on the test craft, and its module
CAMERAS = [
    ("OnboardCamera", "PartCameraModule"),
    ("dockingPort3", "DockingCameraModule"),
]


class TestDockingCamera(TestCase):
    mods = ["DockingCamera"]

    @classmethod
    def setUpClass(cls):
        cls.parts = cls.launch("DockingCamera").parts
        cls.dc = cls.connect().docking_camera
        cls.cameras = []
        for part_name, module_name in CAMERAS:
            part = cls.parts.with_name(part_name)[0]
            module = next(m for m in part.modules if m.name == module_name)
            enabled = next(f for f in module.field_list if f.name == "IsEnabled")
            cls.cameras.append((part, enabled))

    def setUp(self):
        for _, enabled in self.cameras:
            self.set_enabled(enabled, False)

    def set_enabled(self, enabled, value):
        enabled.bool_value = value
        self.wait_until(lambda: enabled.bool_value == value)

    @staticmethod
    def image(camera):
        """The camera's image, or None while the camera is off."""
        try:
            return camera.image()
        except RuntimeError as exn:
            if "The camera is off or not started" not in str(exn):
                raise
            return None

    @classmethod
    def is_off(cls, camera):
        return cls.image(camera) is None

    def test_camera(self):
        for part, _ in self.cameras:
            with self.subTest(part=part.name):
                camera = self.dc.camera(part)
                self.assertEqual(part, camera.part)
                self.assertEqual(camera, self.dc.camera(part))

    def test_module(self):
        # A camera is the part's camera module, which part.modules returns
        # as a camera
        space_center = self.connect().space_center
        for part, _ in self.cameras:
            with self.subTest(part=part.name):
                camera = self.dc.camera(part)
                module = next(m for m in part.modules if m.name == camera.name)
                self.assertIsInstance(camera, space_center.Module)
                self.assertIsInstance(module, self.dc.Camera)
                self.assertEqual(camera, module)
                self.assertEqual(part, space_center.Module.part.__get__(camera))
                self.assertEqual(part, module.part)

    def test_not_a_camera(self):
        with self.assertRaises(ValueError):
            self.dc.camera(self.parts.root)

    def test_image_while_off(self):
        for part, _ in self.cameras:
            with self.subTest(part=part.name):
                camera = self.dc.camera(part)
                # The mod destroys its cameras in the module's next update
                self.wait_until(
                    functools.partial(self.is_off, camera),
                    message="the camera to switch off",
                )

    def test_image(self):
        for part, enabled in self.cameras:
            with self.subTest(part=part.name):
                camera = self.dc.camera(part)
                self.set_enabled(enabled, True)
                # The mod creates its cameras in the module's next update
                image = self.wait_until(
                    functools.partial(self.image, camera),
                    message="the camera to switch on",
                )
                assert_png(image, (256, 256))
                assert_jpeg(camera.image(ImageFormat.jpeg))
                with self.assertRaises(ValueError):
                    camera.image(ImageFormat.jpeg, 0)
                # PNG ignores the quality
                assert_png(camera.image(quality=0))
                self.set_enabled(enabled, False)


class TestDockingCameraNotInstalled(TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save()

    def test_not_installed(self):
        conn = self.connect()
        vessel = conn.space_center.active_vessel
        assert vessel is not None
        with self.assertRaisesRegex(
            RuntimeError, "DockingCamera is not available: not installed"
        ):
            conn.docking_camera.camera(vessel.parts.root)


class TestDockingCameraEditor(TestCase):
    mods = ["DockingCamera"]

    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.enter_editor("VAB", craft="DockingCamera")
        conn = cls.connect()
        cls.dc = conn.docking_camera
        cls.parts = conn.space_center.editor.vessel.parts
        cls.unsupported = conn.krpc.UnsupportedSceneException

    @classmethod
    def tearDownClass(cls):
        cls.leave_editor()

    def test_image_needs_flight(self):
        for part_name, _ in CAMERAS:
            with self.subTest(part=part_name):
                camera = self.dc.camera(self.parts.with_name(part_name)[0])
                self.assertRaises(self.unsupported, camera.image)


if __name__ == "__main__":
    unittest.main()
