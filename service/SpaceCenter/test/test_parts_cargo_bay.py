import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsCargoBay(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsCargoBay")
        sc = cls.connect().space_center
        cls.control = vessel.control
        cls.parts = vessel.parts
        cls.state = sc.DeployableState

    def check_open_close(self, bay):
        self.assertEqual(bay.state, self.state.retracted)
        self.assertFalse(bay.open)
        self.assertFalse(self.control.cargo_bays)

        bay.open = True
        self.wait()

        self.assertEqual(bay.state, self.state.deploying)
        self.assertTrue(bay.open)
        self.assertTrue(self.control.cargo_bays)

        self.wait_while(
            lambda: bay.state == self.state.deploying,
            message="cargo bay to finish opening",
        )

        self.assertEqual(bay.state, self.state.deployed)
        self.assertTrue(bay.open)

        bay.open = False
        self.wait()

        self.assertEqual(bay.state, self.state.retracting)
        self.assertFalse(bay.open)

        self.wait_while(
            lambda: bay.state == self.state.retracting,
            message="cargo bay to finish closing",
        )

        self.assertEqual(bay.state, self.state.retracted)
        self.assertFalse(bay.open)
        self.assertFalse(self.control.cargo_bays)

    def test_cargo_bay(self):
        part = self.parts.with_name("mk3CargoBayS")[0]
        self.check_open_close(part.cargo_bay)

    def test_cargo_ramp(self):
        part = self.parts.with_name("mk3CargoRamp")[0]
        self.check_open_close(part.cargo_bay)

    def test_service_bay(self):
        part = self.parts.with_name("ServiceBay.250.v2")[0]
        self.check_open_close(part.cargo_bay)

    def test_control(self):
        self.assertFalse(self.control.cargo_bays)
        self.control.cargo_bays = True
        self.wait_while(
            lambda: not self.control.cargo_bays,
            message="control to report cargo bays open",
        )
        self.assertTrue(self.control.cargo_bays)
        for bay in self.parts.cargo_bays:
            self.wait_while(
                lambda bay=bay: bay.state != self.state.deployed,
                message="cargo bay to open",
            )
            self.assertTrue(bay.open)
        self.control.cargo_bays = False
        self.wait_while(
            lambda: self.control.cargo_bays,
            message="control to report cargo bays closed",
        )
        self.assertFalse(self.control.cargo_bays)
        for bay in self.parts.cargo_bays:
            self.wait_while(
                lambda bay=bay: bay.state != self.state.retracted,
                message="cargo bay to close",
            )
            self.assertFalse(bay.open)


class TestPartsCargoBayEditor(EditorCraft, TestCase):
    craft = "PartsCargoBay"

    def test_open_and_close(self):
        state = self.connect().space_center.DeployableState
        bay = self.parts.with_name("ServiceBay.250.v2")[0].cargo_bay
        self.assertEqual(state.retracted, bay.state)
        self.assertFalse(bay.open)
        bay.open = True
        self.wait_until(lambda: bay.state == state.deployed, message="the bay to open")
        self.assertTrue(bay.open)
        bay.open = False
        self.wait_until(
            lambda: bay.state == state.retracted, message="the bay to close"
        )
        self.assertFalse(bay.open)


if __name__ == "__main__":
    unittest.main()
