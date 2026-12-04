import unittest

from krpctools.game.ksp import TestCase
from service.MechJeb.test.mechjeb_test_case import MechJebTestCase


class TestMechJeb(MechJebTestCase):
    def test_ready(self):
        self.assertTrue(self.mj.ready)

    def test_autowarp(self):
        mj = self.mj
        windows = [
            mj.maneuver_planner,
            mj.ascent_guidance.settings,
            mj.landing_guidance,
            mj.rendezvous_autopilot,
        ]
        old = mj.maneuver_planner.autowarp
        try:
            for window in windows:
                window.autowarp = not old
                self.assertEqual([not old] * 4, [w.autowarp for w in windows])
                window.autowarp = old
        finally:
            mj.maneuver_planner.autowarp = old

    def test_base_classes(self):
        mj = self.conn.mech_jeb
        modules = [
            self.mj.aircraft_autopilot,
            self.mj.ascent_guidance,
            self.mj.docking_autopilot,
            self.mj.landing_guidance,
            self.mj.rendezvous_autopilot,
            self.mj.utilities.staging,
        ]
        for module in modules:
            self.assertIsInstance(module, mj.ComputerModule)
            # A member of the base class, called through the base class
            self.assertEqual(module.enabled, mj.ComputerModule.enabled.__get__(module))
        self.assertNotIsInstance(self.mj.smart_ass, mj.ComputerModule)
        planner = self.mj.maneuver_planner
        timed = [planner.operation_apoapsis, planner.operation_circularize]
        untimed = [planner.operation_course_correction, planner.operation_moon_return]
        for operation in timed + untimed:
            self.assertIsInstance(operation, mj.Operation)
            self.assertEqual(
                operation.error_message, mj.Operation.error_message.__get__(operation)
            )
        for operation in timed:
            self.assertIsInstance(operation, mj.TimedOperation)
            self.assertIsNotNone(mj.TimedOperation.time_selector.__get__(operation))
        for operation in untimed:
            self.assertNotIsInstance(operation, mj.TimedOperation)


class TestMechJebNotInstalled(TestCase):
    def test_not_installed(self):
        conn = self.connect()
        with self.assertRaisesRegex(
            RuntimeError, "MechJeb is not available: not installed"
        ):
            _ = conn.mech_jeb.smart_ass


if __name__ == "__main__":
    unittest.main()
