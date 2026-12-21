import math

import ksatest
from test_parachute import SITE, VEHICLES

import krpc


class TestComms(ksatest.TestCase):
    """Launches a small probe core, with one antenna, on a pad with a ground station."""

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        name = cls.conn.testing_tools.register_vehicle(str(VEHICLES / "ProbeCoreTest"))
        cls.vehicle = cls.ksa.launch_vehicle(name, SITE)
        cls.comms = cls.vehicle.comms

    @classmethod
    def tearDownClass(cls):
        cls.load_save()

    def tearDown(self):
        self.ksa.signal_required = True
        self.ksa.comms_range_scale = 1
        self.ksa.ground_station_range_scale = 1
        self.ksa.comms_line_of_sight = True
        self.ksa.comms_relay_power = True
        self.ksa.signal_loss_control = self.ksa.SignalLossControl.attitude_only
        self.vehicle.control.engine_on = False
        ksatest.wait_until(
            lambda: self.comms.signal_status == self.ksa.SignalStatus.connected
        )

    def test_rules(self):
        self.assertTrue(self.ksa.signal_required)
        self.assertEqual(1, self.ksa.comms_range_scale)
        self.assertEqual(1, self.ksa.ground_station_range_scale)
        self.assertTrue(self.ksa.comms_line_of_sight)
        self.assertTrue(self.ksa.comms_relay_power)
        self.assertEqual(
            self.ksa.SignalLossControl.attitude_only, self.ksa.signal_loss_control
        )
        self.ksa.comms_line_of_sight = False
        self.assertFalse(self.ksa.comms_line_of_sight)
        self.ksa.comms_relay_power = False
        self.assertFalse(self.ksa.comms_relay_power)
        self.ksa.signal_loss_control = self.ksa.SignalLossControl.full
        self.assertEqual(self.ksa.SignalLossControl.full, self.ksa.signal_loss_control)
        for value in (0, -1, math.nan, math.inf):
            with self.subTest(value=value), self.assertRaises(ValueError):
                self.ksa.comms_range_scale = value

    def test_ground_stations(self):
        stations = self.vehicle.orbit.body.ground_stations
        self.assertIn(SITE, stations)
        self.assertLessEqual(set(stations), set(self.vehicle.orbit.body.launch_sites))

    def test_signal(self):
        self.assertTrue(self.comms.can_communicate)
        self.assertEqual(self.ksa.SignalStatus.connected, self.comms.signal_status)
        stations = self.vehicle.orbit.body.ground_stations
        self.assertIn(self.comms.ground_station, stations)
        self.assertIsNone(self.comms.relay)
        self.assertIsNone(self.comms.occluder)
        self.assertEqual(1, self.comms.hops)
        self.assertEqual(0, self.comms.relaying_for)
        path = self.comms.path
        self.assertEqual(1, len(path))
        link = path[0]
        self.assertEqual(self.comms.ground_station, link.ground_station)
        self.assertIsNone(link.vehicle)
        self.assertGreaterEqual(link.distance, 0)
        self.assertGreater(link.range, link.distance)
        self.assertEqual(self.ksa.ControlAuthority.full, self.vehicle.control_authority)

    def test_antennas(self):
        antennas = self.vehicle.antennas
        self.assertEqual(1, len(antennas))
        antenna = antennas[0]
        self.assertEqual(self.vehicle.root_part, antenna.part)
        self.assertEqual(antennas, self.vehicle.root_part.antennas)
        self.assertGreater(antenna.range_power, 0)
        self.assertGreaterEqual(antenna.relay_power, 0)
        self.assertFalse(antenna.relaying)
        self.assertAlmostEqual(
            antenna.range_to_ground, self.comms.range_to_ground, delta=1
        )
        # A link's range is the square root of the range powers at its ends, and each
        # scale multiplies a station's power twice
        rng = antenna.range_to_ground
        self.ksa.comms_range_scale = 2
        self.assertAlmostEqual(2 * rng, antenna.range_to_ground, delta=rng * 1e-6)
        self.ksa.comms_range_scale = 1
        self.ksa.ground_station_range_scale = 2
        self.assertAlmostEqual(2 * rng, antenna.range_to_ground, delta=rng * 1e-6)

    def test_not_tracked(self):
        self.ksa.signal_required = False
        self.assertFalse(self.ksa.signal_required)
        ksatest.wait_until(
            lambda: self.comms.signal_status == self.ksa.SignalStatus.not_tracked
        )
        self.assertTrue(self.comms.can_communicate)
        self.assertEqual(self.ksa.ControlAuthority.full, self.vehicle.control_authority)

    def test_no_signal(self):
        self.ksa.comms_range_scale = 1e-12
        ksatest.wait_until(lambda: not self.comms.can_communicate)
        self.assertEqual(self.ksa.SignalStatus.out_of_range, self.comms.signal_status)
        self.assertEqual(0, self.comms.hops)
        self.assertEqual([], self.comms.path)
        self.assertIsNone(self.comms.ground_station)
        ksatest.wait_until(
            lambda: (
                self.vehicle.control_authority
                == self.ksa.ControlAuthority.attitude_only
            )
        )
        self.assertEqual(self.ksa.ControlState.no_signal, self.vehicle.control_state)
        self.assertFalse(self.vehicle.controllable)

    def test_client_control_without_signal(self):
        self.ksa.comms_range_scale = 1e-12
        ksatest.wait_until(
            lambda: (
                self.vehicle.control_authority
                == self.ksa.ControlAuthority.attitude_only
            )
        )
        control = self.vehicle.control
        control.engine_on = True
        ut = self.ksa.ut
        ksatest.wait_until(lambda: self.ksa.ut > ut + 1)
        self.assertTrue(control.engine_on)


class TestCommsDisconnect(ksatest.TestCase):
    """Launches a small probe core, whose controls only a second client sets."""

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        name = cls.conn.testing_tools.register_vehicle(str(VEHICLES / "ProbeCoreTest"))
        cls.vehicle = cls.ksa.launch_vehicle(name, SITE)

    @classmethod
    def tearDownClass(cls):
        cls.ksa.signal_required = True
        cls.ksa.comms_range_scale = 1
        cls.load_save()

    def test_control_released_on_disconnect(self):
        self.ksa.signal_required = True
        self.ksa.comms_range_scale = 1e-12
        ksatest.wait_until(
            lambda: (
                self.vehicle.control_authority
                == self.ksa.ControlAuthority.attitude_only
            )
        )
        conn = krpc.connect(name="second")
        vehicle = conn.ksa.Vehicle(conn, self.vehicle._object_id)
        vehicle.control.engine_on = True
        ut = self.ksa.ut
        ksatest.wait_until(lambda: self.ksa.ut > ut + 1)
        self.assertTrue(self.vehicle.control.engine_on)
        conn.close()
        ksatest.wait_until(lambda: not self.vehicle.control.engine_on)
