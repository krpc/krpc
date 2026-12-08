import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsSolarPanel(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsSolarPanel")
        parts = vessel.parts
        cls.control = vessel.control
        cls.state = cls.connect().space_center.DeployableState
        cls.panels = parts.solar_panels
        cls.deployable_panel = parts.with_name("largeSolarPanel")[0].solar_panel
        cls.fixed_panel = parts.with_name("solarPanels5")[0].solar_panel

    def test_fixed_panel(self):
        self.assertFalse(self.fixed_panel.deployable)
        self.assertTrue(self.fixed_panel.deployed)
        self.assertEqual(self.state.deployed, self.fixed_panel.state)
        self.assertGreater(self.fixed_panel.energy_flow, 0)
        self.assertGreater(self.fixed_panel.sun_exposure, 0)

    def test_extendable_panel(self):
        panel = self.deployable_panel
        self.assertTrue(panel.deployable)
        self.assertFalse(panel.deployed)
        self.assertEqual(self.state.retracted, panel.state)
        self.assertEqual(0, panel.energy_flow)
        self.assertEqual(0, panel.sun_exposure)
        self.assertFalse(self.control.solar_panels)

        panel.deployed = True
        self.wait()

        self.assertFalse(panel.deployed)
        self.assertEqual(self.state.deploying, panel.state)
        self.assertEqual(0, panel.energy_flow)
        self.assertEqual(0, panel.sun_exposure)
        self.assertFalse(self.control.solar_panels)

        while panel.state == self.state.deploying:
            self.wait()

        self.assertTrue(panel.deployed)
        self.assertEqual(self.state.deployed, panel.state)
        self.wait()
        self.assertGreater(panel.energy_flow, 0)
        self.assertGreater(panel.sun_exposure, 0)

        panel.deployed = False
        self.wait()

        self.assertFalse(panel.deployed)
        self.assertEqual(self.state.retracting, panel.state)
        self.assertEqual(0, panel.energy_flow)
        self.assertEqual(0, panel.sun_exposure)

        while panel.state == self.state.retracting:
            self.wait()

        self.assertFalse(panel.deployed)
        self.assertEqual(self.state.retracted, panel.state)
        self.assertEqual(0, panel.energy_flow)
        self.assertEqual(0, panel.sun_exposure)
        self.assertFalse(self.control.solar_panels)

    def test_control_panels(self):
        self.assertFalse(self.control.solar_panels)
        self.control.solar_panels = True
        for panel in self.panels:
            if panel.deployable:
                while panel.state == self.state.deploying:
                    self.wait()
            self.assertTrue(panel.deployed)
        self.assertTrue(self.control.solar_panels)
        self.control.solar_panels = False
        for panel in self.panels:
            if panel.deployable:
                while panel.state != self.state.retracted:
                    self.wait()
                self.assertFalse(panel.deployed)
        self.assertFalse(self.control.solar_panels)


class TestPartsSolarPanelBreak(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsSolarPanel")
        parts = vessel.parts
        cls.control = vessel.control
        cls.state = cls.connect().space_center.DeployableState
        cls.panel = parts.with_name("solarPanels2")[0].solar_panel

    def test_break_panel(self):
        self.assertEqual(self.state.retracted, self.panel.state)
        self.panel.deployed = True
        while self.panel.state == self.state.deploying:
            self.wait()
        self.control.activate_next_stage()
        self.wait(1)
        self.assertEqual(self.state.broken, self.panel.state)


class TestPartsSolarPanelEditor(EditorCraft, TestCase):
    craft = "Parts"

    def test_deploy_one_part(self):
        # The panel's symmetry counterpart stays retracted
        state = self.connect().space_center.DeployableState
        panel, other = (x.solar_panel for x in self.parts.with_name("solarPanels2"))
        self.assertEqual(state.retracted, panel.state)
        self.assertEqual(state.retracted, other.state)
        try:
            panel.deployed = True
            self.wait_until(lambda: panel.deployed, message="the panel to deploy")
            self.wait(1)
            self.assertEqual(state.retracted, other.state)
        finally:
            panel.deployed = False
        self.wait_until(
            lambda: panel.state == state.retracted, message="the panel to retract"
        )
        self.assert_flight_only(panel, "energy_flow", "sun_exposure")


if __name__ == "__main__":
    unittest.main()
