import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsAntenna(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsAntenna")
        parts = vessel.parts
        cls.control = vessel.control
        cls.antennas = parts.antennas
        cls.fixed_antenna = parts.with_name("RelayAntenna5")[0].antenna
        cls.deployable_antenna = parts.with_name("HighGainAntenna5")[0].antenna
        cls.state = cls.connect().space_center.DeployableState

    def test_fixed_antenna(self):
        antenna = self.fixed_antenna
        self.assertEqual(self.state.deployed, antenna.state)
        self.assertFalse(antenna.deployable)
        self.assertTrue(antenna.deployed)
        self.assertTrue(antenna.can_transmit)
        self.assertRaises(RuntimeError, setattr, antenna, "deployed", True)
        self.assertEqual(2e9, antenna.power)
        self.assertTrue(antenna.combinable)
        self.assertEqual(0.75, antenna.combinable_exponent)
        self.assertAlmostEqual(0.35, antenna.packet_interval, places=5)
        self.assertEqual(1, antenna.packet_size)
        self.assertEqual(24, antenna.packet_resource_cost)

    def test_deployable_antenna(self):
        antenna = self.deployable_antenna
        self.assertEqual(self.state.retracted, antenna.state)
        self.assertTrue(antenna.deployable)
        self.assertFalse(antenna.deployed)
        self.assertTrue(antenna.can_transmit)
        self.assertEqual(5e6, antenna.power)
        self.assertTrue(antenna.combinable)
        self.assertEqual(0.75, antenna.combinable_exponent)
        self.assertAlmostEqual(0.35, antenna.packet_interval, places=5)
        self.assertEqual(2, antenna.packet_size)
        self.assertEqual(18, antenna.packet_resource_cost)

    def test_real_antennas_members_require_the_mod(self):
        self.assertFalse(self.connect().space_center.real_antennas_available)
        antenna = self.fixed_antenna
        self.assertRaises(RuntimeError, getattr, antenna, "gain")
        self.assertRaises(RuntimeError, getattr, antenna, "target_mode")
        self.assertRaises(RuntimeError, antenna.set_target_azimuth_elevation, 0, 0)
        comms = self.connect().space_center.active_vessel.comms
        link = self.wait_until(
            lambda: comms.control_path, message="the vessel to connect"
        )[0]
        for name in ("forward_data_rate", "reverse_data_rate"):
            self.assertRaises(RuntimeError, getattr, link, name)
        for name in ("start_antenna", "end_antenna"):
            self.assertRaises(RuntimeError, getattr, link, name)

    def test_deploy(self):
        self.assertTrue(self.deployable_antenna.deployable)

        self.assertEqual(self.state.retracted, self.deployable_antenna.state)
        self.assertFalse(self.deployable_antenna.deployed)
        self.assertTrue(self.deployable_antenna.can_transmit)

        self.deployable_antenna.deployed = True

        self.wait()
        self.assertEqual(self.state.deploying, self.deployable_antenna.state)
        while self.deployable_antenna.state == self.state.deploying:
            self.wait()

        self.assertEqual(self.state.deployed, self.deployable_antenna.state)
        self.assertTrue(self.deployable_antenna.deployed)
        self.assertTrue(self.deployable_antenna.can_transmit)

        self.deployable_antenna.deployed = False

        self.wait()
        self.assertEqual(self.state.retracting, self.deployable_antenna.state)
        while self.deployable_antenna.state == self.state.retracting:
            self.wait()

        self.assertEqual(self.state.retracted, self.deployable_antenna.state)
        self.assertFalse(self.deployable_antenna.deployed)
        self.assertTrue(self.deployable_antenna.can_transmit)

    def test_control_deploy(self):
        self.assertFalse(self.control.antennas)
        self.control.antennas = True
        for antenna in self.antennas:
            if antenna.deployable:
                while antenna.state == self.state.deploying:
                    self.wait()
                self.assertTrue(antenna.deployed)
        self.assertTrue(self.control.antennas)
        self.control.antennas = False
        for antenna in self.antennas:
            if antenna.deployable:
                while antenna.state == self.state.retracting:
                    self.wait()
                self.assertFalse(antenna.deployed)
        self.assertFalse(self.control.antennas)

    def test_transmit(self):
        self.fixed_antenna.transmit()

    def test_cancel(self):
        self.fixed_antenna.cancel()

    def test_allow_partial(self):
        self.assertFalse(self.fixed_antenna.allow_partial)
        self.fixed_antenna.allow_partial = True
        self.assertTrue(self.fixed_antenna.allow_partial)
        self.fixed_antenna.allow_partial = False
        self.assertFalse(self.fixed_antenna.allow_partial)


class TestPartsAntennaBreak(TestCase):
    @classmethod
    def setUpClass(cls):
        vessel = cls.launch("PartsAntenna")
        parts = vessel.parts
        cls.control = vessel.control
        cls.state = cls.connect().space_center.DeployableState
        cls.antenna = parts.with_name("longAntenna")[0].antenna

    def test_break(self):
        self.antenna.deployed = True
        while self.antenna.state != self.state.deployed:
            self.wait()
        self.assertTrue(self.antenna.can_transmit)

        self.control.activate_next_stage()
        self.wait(3)

        self.assertEqual(self.state.broken, self.antenna.state)
        self.assertFalse(self.antenna.deployed)
        self.assertFalse(self.antenna.can_transmit)


class TestPartsAntennaEditor(EditorCraft, TestCase):
    craft = "PartsAntenna"

    def test_deploy(self):
        state = self.connect().space_center.DeployableState
        antenna = self.parts.with_name("HighGainAntenna5")[0].antenna
        self.assertTrue(antenna.deployable)
        self.assertEqual(state.retracted, antenna.state)
        self.assertEqual(5e6, antenna.power)
        antenna.deployed = True
        self.wait_until(lambda: antenna.state == state.deployed, message="deployed")
        self.assertTrue(antenna.deployed)
        antenna.deployed = False
        self.wait_until(lambda: antenna.state == state.retracted, message="retracted")
        self.assertFalse(antenna.deployed)

    def test_flight_members(self):
        antenna = self.parts.with_name("RelayAntenna5")[0].antenna
        self.assert_flight_only(antenna, "can_transmit", "allow_partial")
        self.assertRaises(self.unsupported, antenna.transmit)


if __name__ == "__main__":
    unittest.main()
