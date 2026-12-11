import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsRobotic(TestCase):
    # Breaking Ground stock robotic parts. The class is skipped if the expansion is
    # not installed (expansions cannot be installed by the test harness).
    expansions = ["Serenity"]

    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("PartsRobotic")
        cls.parts = cls.vessel.parts

    def wait_converge(self, read, target, tol, timeout=60, message="servo"):
        """Wait until read() is within tol of target. Robust to the delay between
        commanding a servo and it starting to move (is_moving briefly reads False)."""
        self.wait_until(
            lambda: abs(read() - target) <= tol,
            timeout=timeout,
            message="%s to reach %g" % (message, target),
        )

    def test_expansions(self):
        self.assertIn("Serenity", self.connect().space_center.expansions)

    def test_base_classes(self):
        space_center = self.connect().space_center
        servos = (
            self.parts.robotic_hinges
            + self.parts.robotic_pistons
            + self.parts.robotic_rotations
        )
        for servo in servos:
            self.assertIsInstance(servo, space_center.RoboticPositionServo)
            self.assertIsInstance(servo, space_center.RoboticServo)
        for rotor in self.parts.robotic_rotors:
            self.assertIsInstance(rotor, space_center.RoboticServo)
            self.assertNotIsInstance(rotor, space_center.RoboticPositionServo)

    def test_base_class_members(self):
        # Members of the base classes, called through the base classes
        space_center = self.connect().space_center
        rotor = self.parts.robotic_rotors[0]
        self.assertEqual(rotor.part, space_center.RoboticServo.part.__get__(rotor))
        space_center.RoboticServo.locked.__set__(rotor, True)
        self.assertTrue(rotor.locked)
        space_center.RoboticServo.locked.__set__(rotor, False)
        self.assertFalse(rotor.locked)
        hinge = self.parts.robotic_hinges[0]
        space_center.RoboticPositionServo.rate.__set__(hinge, 15)
        self.assertAlmostEqual(15, hinge.rate, places=3)

    def test_hinge(self):
        hinges = self.parts.robotic_hinges
        self.assertGreater(len(hinges), 0)
        hinge = hinges[0]

        # Part identity and equality
        self.assertEqual(hinge, hinge.part.robotic_hinge)
        self.assertIsNone(hinge.part.robotic_piston)

        # Limits are readable and ordered
        self.assertLessEqual(hinge.min_angle, hinge.max_angle)

        # Configurable properties round-trip
        hinge.rate = 20
        self.assertAlmostEqual(20, hinge.rate, places=3)
        hinge.damping = 5
        self.assertAlmostEqual(5, hinge.damping, places=3)

        # Drive a 45 degree move and back home, checking the angle converges
        hinge.locked = False
        hinge.motor_engaged = True
        home = hinge.current_angle
        target = home + 45 if home + 45 <= hinge.max_angle else home - 45
        hinge.target_angle = target
        self.wait_converge(lambda: hinge.current_angle, target, 1, message="hinge")
        hinge.move_home()
        self.wait_converge(lambda: hinge.current_angle, home, 1, message="hinge home")
        # is_moving lags convergence slightly; wait for the servo to settle.
        self.wait_while(lambda: hinge.is_moving, timeout=10, message="hinge to settle")

        # Locking round-trips
        hinge.locked = True
        self.assertTrue(hinge.locked)
        hinge.locked = False
        self.assertFalse(hinge.locked)

    def test_rotation(self):
        rotations = self.parts.robotic_rotations
        self.assertGreater(len(rotations), 0)
        rotation = rotations[0]

        self.assertEqual(rotation, rotation.part.robotic_rotation)
        self.assertLessEqual(rotation.min_angle, rotation.max_angle)

        # allow_full_rotation round-trips
        original = rotation.allow_full_rotation
        rotation.allow_full_rotation = not original
        self.assertEqual(not original, rotation.allow_full_rotation)
        rotation.allow_full_rotation = original

        rotation.rate = 45
        self.assertAlmostEqual(45, rotation.rate, places=3)

        rotation.locked = False
        rotation.motor_engaged = True
        home = rotation.current_angle
        target = home + 45 if home + 45 <= rotation.max_angle else home - 45
        rotation.target_angle = target
        self.wait_converge(
            lambda: rotation.current_angle, target, 1, message="rotation"
        )
        rotation.move_home()
        self.wait_converge(
            lambda: rotation.current_angle, home, 1, message="rotation home"
        )
        self.wait_while(
            lambda: rotation.is_moving, timeout=10, message="rotation to settle"
        )

    def test_piston(self):
        pistons = self.parts.robotic_pistons
        self.assertGreater(len(pistons), 0)
        piston = pistons[0]

        self.assertEqual(piston, piston.part.robotic_piston)
        self.assertLessEqual(piston.min_extension, piston.max_extension)

        piston.rate = 1.0
        self.assertAlmostEqual(1.0, piston.rate, places=3)

        piston.locked = False
        piston.motor_engaged = True
        home = piston.current_extension
        piston.target_extension = piston.max_extension
        self.wait_converge(
            lambda: piston.current_extension,
            piston.max_extension,
            0.05,
            message="piston",
        )
        piston.move_home()
        self.wait_converge(
            lambda: piston.current_extension, home, 0.05, message="piston home"
        )
        self.wait_while(
            lambda: piston.is_moving, timeout=10, message="piston to settle"
        )

    def test_rotor(self):
        rotors = self.parts.robotic_rotors
        self.assertGreater(len(rotors), 0)
        rotor = rotors[0]

        self.assertEqual(rotor, rotor.part.robotic_rotor)

        # Static properties
        self.assertGreater(rotor.max_torque, 0)

        original_inverted = rotor.inverted
        rotor.inverted = not original_inverted
        self.assertEqual(not original_inverted, rotor.inverted)
        rotor.inverted = original_inverted

        # Spin up towards the target RPM. A rotor needs a non-zero torque limit and no
        # brake to actually turn.
        rotor.locked = False
        rotor.torque_limit = 100
        self.assertAlmostEqual(100, rotor.torque_limit, places=3)
        rotor.brake_percentage = 0
        self.assertAlmostEqual(0, rotor.brake_percentage, places=3)
        rotor.target_rpm = 50
        rotor.motor_engaged = True
        self.wait_until(
            lambda: rotor.current_rpm > 1, timeout=30, message="rotor to spin up"
        )

        # Bring it back to rest by driving the target RPM to zero (the motor actively
        # holds it there; a free rotor does not spin down on brake alone).
        rotor.target_rpm = 0
        self.wait_until(
            lambda: rotor.current_rpm < 1, timeout=30, message="rotor to stop"
        )

    def test_controller(self):
        controllers = self.parts.robotic_controllers
        self.assertGreater(len(controllers), 0)
        controller = controllers[0]

        self.assertEqual(controller, controller.part.robotic_controller)

        # Enabled round-trips
        controller.enabled = True
        self.assertTrue(controller.enabled)

        # A controller with no configured sequence is not playing
        self.assertFalse(controller.playing)
        self.assertGreaterEqual(controller.length, 0)
        self.assertGreater(controller.play_speed, 0)

        # Adding and clearing an axis for a hinge on the vessel
        hinge = self.parts.robotic_hinges[0]
        module = next(
            m for m in hinge.part.modules if m.name == "ModuleRoboticServoHinge"
        )
        # Axes are named by field name, not by the label shown in the part's
        # menu, so that the names round trip through axes() and do not change
        # with the language the game is running in
        self.assertTrue(controller.add_axis(module, "targetAngle"))
        self.assertTrue(controller.has_part(hinge.part))
        self.assertTrue(controller.add_key_frame(module, "targetAngle", 0, 0))
        self.assertIn(
            (module, "targetAngle"),
            [(axis.module, axis.field_name) for axis in controller.axes()],
        )
        self.assertTrue(controller.clear_axis(module, "targetAngle"))

        # The display name is not accepted
        self.assertFalse(controller.add_axis(module, "Target Angle"))


class TestPartsRoboticEditor(EditorCraft, TestCase):
    expansions = ["Serenity"]
    craft = "PartsRobotic"

    def check_target_moves_servo(self, servo, attribute, offset):
        """Setting the target moves the servo in the VAB, which changes its bounding box"""
        part = servo.part
        before = part.bounding_box(part.reference_frame)
        original = getattr(servo, attribute)
        try:
            setattr(servo, attribute, original + offset)
            self.assertAlmostEqual(
                original + offset, getattr(servo, attribute), places=3
            )
            self.wait_until(
                lambda: (
                    max(
                        abs(a - b)
                        for x, y in zip(part.bounding_box(part.reference_frame), before)
                        for a, b in zip(x, y)
                    )
                    > 0.01
                ),
                message="the servo to move",
            )
        finally:
            setattr(servo, attribute, original)

    def test_hinge(self):
        hinge = self.parts.robotic_hinges[0]
        self.assertLessEqual(hinge.min_angle, hinge.max_angle)
        hinge.rate = 20
        self.assertAlmostEqual(20, hinge.rate, places=3)
        hinge.damping = 5
        self.assertAlmostEqual(5, hinge.damping, places=3)
        self.check_toggle(hinge, "locked")
        offset = 30 if hinge.target_angle + 30 <= hinge.max_angle else -30
        self.check_target_moves_servo(hinge, "target_angle", offset)
        self.assert_flight_only(hinge, "current_angle", "is_moving")

    def test_rotation(self):
        rotation = self.parts.robotic_rotations[0]
        self.check_toggle(rotation, "allow_full_rotation")
        angle = rotation.target_angle
        try:
            rotation.target_angle = angle + 45
            self.assertAlmostEqual(angle + 45, rotation.target_angle, places=3)
        finally:
            rotation.target_angle = angle

    def test_piston(self):
        piston = self.parts.robotic_pistons[0]
        self.assertLessEqual(piston.min_extension, piston.max_extension)
        offset = piston.max_extension - piston.target_extension
        if offset < 0.1:
            offset = piston.min_extension - piston.target_extension
        self.check_target_moves_servo(piston, "target_extension", offset)

    def test_rotor(self):
        rotor = self.parts.robotic_rotors[0]
        self.assertGreater(rotor.max_torque, 0)
        self.check_toggle(rotor, "inverted")
        rpm = rotor.target_rpm
        try:
            rotor.target_rpm = 50
            self.assertAlmostEqual(50, rotor.target_rpm, places=3)
        finally:
            rotor.target_rpm = rpm
        self.assert_flight_only(rotor, "current_rpm")

    def test_controller(self):
        controller = self.parts.robotic_controllers[0]
        self.assertGreater(controller.play_speed, 0)
        self.assertFalse(controller.playing)
        self.check_toggle(controller, "enabled")


if __name__ == "__main__":
    unittest.main()
