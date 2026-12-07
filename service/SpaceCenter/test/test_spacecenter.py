from __future__ import annotations

import math
import threading
import unittest
from typing import TYPE_CHECKING

from krpctools.game.geometry import norm, normalize
from krpctools.game.ksp import Mixin, TestCase

if TYPE_CHECKING:
    from krpc.ksp.spacecenter import SpaceCenter, Vessel


class TestSpaceCenter(TestCase):
    @classmethod
    def setUpClass(cls):
        cls.launch("Basic")
        cls.set_circular_orbit("Kerbin", 1000000)
        cls.launch("Basic", save=None, keep_other_vessels=True)
        cls.set_circular_orbit("Kerbin", 1010000)
        cls.sc = cls.connect().space_center
        cls.vessel = cls.sc.active_vessel
        cls.other_vessel = next(v for v in cls.sc.vessels if v != cls.vessel)
        cls.vessel.name = "Vessel"
        cls.other_vessel.name = "OtherVessel"
        cls.ref_vessel = cls.vessel.reference_frame
        bodies = cls.sc.bodies
        cls.sun = bodies["Sun"]
        cls.kerbin = bodies["Kerbin"]
        cls.mun = bodies["Mun"]
        cls.ref_sun = cls.sun.reference_frame
        cls.ref_kerbin = cls.kerbin.reference_frame
        cls.ref_mun = cls.mun.reference_frame
        cls.ref_nr_sun = cls.sun.non_rotating_reference_frame
        cls.ref_nr_kerbin = cls.kerbin.non_rotating_reference_frame
        cls.ref_nr_mun = cls.mun.non_rotating_reference_frame

    def test_game_mode(self):
        self.assertEqual(self.sc.GameMode.sandbox, self.sc.game_mode)

    def test_career_parameters(self):
        self.assertRaises(RuntimeError, getattr, self.sc, "science")
        self.assertRaises(RuntimeError, getattr, self.sc, "funds")
        self.assertRaises(RuntimeError, getattr, self.sc, "reputation")

    def test_launchable_vessels(self):
        # The test harness stages the craft launched by setUpClass into the
        # save's Ships/VAB directory
        self.assertIn("Basic", self.sc.launchable_vessels("VAB"))
        # The save includes KSP's stock craft, for example in the SPH
        self.assertIn("Aeris 4A", self.sc.launchable_vessels("SPH"))
        # An unknown directory yields an empty list rather than an error
        self.assertEqual([], self.sc.launchable_vessels("NoSuchDirectory"))

    def test_launch_sites(self):
        sites = {site.name: site for site in self.sc.launch_sites}
        self.assertEqual(self.sc.EditorFacility.vab, sites["LaunchPad"].editor_facility)
        self.assertEqual(self.sc.EditorFacility.sph, sites["Runway"].editor_facility)
        for site in sites.values():
            self.assertIsNotNone(site.body)
        self.assertEqual(self.kerbin, sites["LaunchPad"].body)
        # The spawn points of the launch pad and runway, at the space center
        pad = sites["LaunchPad"]
        self.assertAlmostEqual(-0.0972, pad.latitude, delta=0.001)
        self.assertAlmostEqual(-74.5577, pad.longitude, delta=0.001)
        self.assertAlmostEqual(70, pad.altitude, delta=5)
        runway = sites["Runway"]
        self.assertAlmostEqual(-0.0486, runway.latitude, delta=0.001)
        self.assertAlmostEqual(-74.7247, runway.longitude, delta=0.001)
        self.assertAlmostEqual(70, runway.altitude, delta=5)

    def test_active_vessel(self):
        active = self.sc.active_vessel
        self.assertEqual("Vessel", active.name)

        self.sc.active_vessel = self.other_vessel

        active = self.sc.active_vessel
        self.assertEqual("OtherVessel", active.name)

        other_vessel = next(v for v in self.sc.vessels if v != active)
        self.sc.active_vessel = other_vessel

        active = self.sc.active_vessel
        self.assertEqual("Vessel", active.name)

        self.vessel = active
        self.other_vessel = next(v for v in self.sc.vessels if v != active)

    def test_vessels(self):
        active = self.sc.active_vessel
        active.name = "Active"
        vessels = self.sc.vessels
        self.assertCountEqual(["Active", "OtherVessel"], [v.name for v in vessels])
        self.assertEqual(self.sc.vessels, vessels)

    def test_bodies(self):
        self.assertEqual(
            set(
                [
                    "Sun",
                    "Moho",
                    "Eve",
                    "Gilly",
                    "Kerbin",
                    "Mun",
                    "Minmus",
                    "Duna",
                    "Ike",
                    "Dres",
                    "Jool",
                    "Laythe",
                    "Vall",
                    "Tylo",
                    "Bop",
                    "Pol",
                    "Eeloo",
                ]
            ),
            set(self.sc.bodies.keys()),
        )

    def test_target_body(self):
        self.assertIsNone(self.sc.target_body)
        self.sc.target_body = self.mun
        self.wait()
        self.assertEqual(self.mun, self.sc.target_body)
        self.assertIsNone(self.sc.target_vessel)
        self.assertIsNone(self.sc.target_docking_port)
        self.sc.target_body = None
        self.wait()
        self.assertIsNone(self.sc.target_body)
        self.assertIsNone(self.sc.target_vessel)
        self.assertIsNone(self.sc.target_docking_port)

    def test_target_vessel(self):
        self.assertIsNone(self.sc.target_vessel)
        self.sc.target_vessel = self.other_vessel
        self.wait()
        self.assertIsNone(self.sc.target_body)
        self.assertEqual(self.other_vessel, self.sc.target_vessel)
        self.assertIsNone(self.sc.target_docking_port)
        self.sc.target_vessel = None
        self.wait()
        self.assertIsNone(self.sc.target_body)
        self.assertIsNone(self.sc.target_vessel)
        self.assertIsNone(self.sc.target_docking_port)

    def test_clear_target(self):
        self.assertIsNone(self.sc.target_body)
        self.assertIsNone(self.sc.target_vessel)
        self.assertIsNone(self.sc.target_docking_port)

        self.sc.target_body = self.mun
        self.assertEqual(self.mun, self.sc.target_body)
        self.sc.clear_target()

        self.assertIsNone(self.sc.target_body)
        self.assertIsNone(self.sc.target_vessel)
        self.assertIsNone(self.sc.target_docking_port)

        self.sc.target_vessel = self.other_vessel
        self.assertEqual(self.other_vessel, self.sc.target_vessel)
        self.sc.clear_target()

        self.assertIsNone(self.sc.target_body)
        self.assertIsNone(self.sc.target_vessel)
        self.assertIsNone(self.sc.target_docking_port)

    def test_save_and_load(self):
        name = self.vessel.name
        self.sc.save("test_save_and_load")
        self.vessel.name = "vessel_name_before_load"
        self.wait()
        self.assertEqual("vessel_name_before_load", self.vessel.name)
        self.sc.load("test_save_and_load")
        self.assertEqual(name, self.vessel.name)

    def test_ut(self):
        ut = self.sc.ut
        self.wait(1)
        self.assertAlmostEqual(ut + 1, self.sc.ut, delta=0.25)

    def test_g(self):
        self.assertAlmostEqual(6.67408e-11, self.sc.g, delta=0.001e-11)

    def test_ui_visible(self):
        self.assertTrue(self.sc.ui_visible)
        self.sc.ui_visible = False
        self.wait(1)
        self.assertFalse(self.sc.ui_visible)
        self.sc.ui_visible = True
        self.wait(1)
        self.assertTrue(self.sc.ui_visible)

    def test_map_filter(self):
        MapFilterType = self.sc.MapFilterType
        values = (
            MapFilterType.none,
            MapFilterType.debris,
            MapFilterType.probes | MapFilterType.ships,
            MapFilterType.all,
        )
        for value in values:
            self.sc.map_filter = value
            self.assertEqual(value, self.sc.map_filter)

    def test_map_filter_combination(self):
        MapFilterType = self.sc.MapFilterType
        self.sc.map_filter = MapFilterType.probes | MapFilterType.ships
        self.sc.map_filter |= MapFilterType.debris
        value = self.sc.map_filter
        self.assertIn(MapFilterType.probes, value)
        self.assertIn(MapFilterType.debris, value)
        self.assertNotIn(MapFilterType.rovers, value)
        self.sc.map_filter = MapFilterType.all & ~MapFilterType.debris
        self.assertNotIn(MapFilterType.debris, self.sc.map_filter)
        self.assertIn(MapFilterType.ships, self.sc.map_filter)
        self.sc.map_filter = MapFilterType.all

    def test_navball(self):
        self.assertTrue(self.sc.navball)
        self.sc.navball = False
        self.wait(1)
        self.assertFalse(self.sc.navball)
        self.sc.navball = True
        self.wait(1)
        self.assertTrue(self.sc.navball)

    def test_transform_position_same_reference_frame(self):
        self.assertAlmostEqual(
            (1, 2, 3),
            self.sc.transform_position((1, 2, 3), self.ref_vessel, self.ref_vessel),
        )

    def test_transform_position_between_celestial_bodies(self):
        pos = self.sc.transform_position((0, 0, 0), self.ref_kerbin, self.ref_mun)
        self.assertAlmostEqual(norm(pos), self.mun.orbit.radius, places=3)

        pos = self.sc.transform_position((0, 0, 0), self.ref_sun, self.ref_kerbin)
        self.assertAlmostEqual(norm(pos), self.kerbin.orbit.radius, places=3)

    def test_transform_position_between_vessel_and_celestial_body(self):
        pos = self.sc.transform_position((0, 0, 0), self.ref_vessel, self.ref_kerbin)
        self.assertAlmostEqual(norm(pos), self.vessel.orbit.radius, places=2)

    def test_transform_position_between_vessel_and_celestial_bodies(self):
        p0 = self.sc.transform_position((0, 0, 0), self.ref_vessel, self.ref_kerbin)
        p1 = self.sc.transform_position((0, 0, 0), self.ref_vessel, self.ref_sun)
        p2 = self.sc.transform_position((0, 0, 0), self.ref_kerbin, self.ref_sun)

        p3 = tuple(x - y for (x, y) in zip(p1, p2))
        # Each transform is evaluated on its own physics tick, and Kerbin moves
        # at ~9.3 km/s in the Sun's frame, so p1 and p2 embed slightly
        # different times; the tolerance covers several ticks of that motion
        self.assertAlmostEqual(norm(p0), norm(p3), delta=5000)

    def test_transform_direction_round_trip(self):
        direction = normalize((1, 2, 3))
        rotated = self.sc.transform_direction(
            direction, self.ref_vessel, self.ref_kerbin
        )
        # Rotations preserve length
        self.assertAlmostEqual(1, norm(rotated), places=5)
        # Kerbin's frame rotates a little between the two calls, so the round
        # trip is only approximate
        round_trip = self.sc.transform_direction(
            rotated, self.ref_kerbin, self.ref_vessel
        )
        self.assertAlmostEqual(direction, round_trip, places=3)

    def test_transform_direction_same_reference_frame(self):
        direction = normalize((1, 2, 3))
        self.assertAlmostEqual(
            direction,
            self.sc.transform_direction(direction, self.ref_vessel, self.ref_vessel),
        )

    def test_transform_direction_between_celestial_bodies(self):
        up = (0, 1, 0)
        forward = (0, 0, 1)
        self.assertAlmostEqual(
            up, self.sc.transform_direction(up, self.ref_kerbin, self.ref_mun)
        )
        self.assertNotAlmostEqual(
            forward, self.sc.transform_direction(forward, self.ref_kerbin, self.ref_mun)
        )
        self.assertAlmostEqual(
            up, self.sc.transform_direction(up, self.ref_sun, self.ref_kerbin)
        )
        self.assertNotAlmostEqual(
            forward, self.sc.transform_direction(forward, self.ref_sun, self.ref_kerbin)
        )

    def test_transform_direction_between_vessel_and_celestial_body(self):
        up = (0, 1, 0)
        self.assertNotAlmostEqual(
            up, self.sc.transform_direction(up, self.ref_vessel, self.ref_kerbin)
        )

    def test_transform_rotation_same_reference_frame(self):
        r = (1, 0, 0, 0)
        self.assertAlmostEqual(
            r, self.sc.transform_rotation(r, self.ref_vessel, self.ref_vessel)
        )

    def test_transform_rotation_round_trip(self):
        r = (0.5, 0.5, 0.5, 0.5)
        r1 = self.sc.transform_rotation(r, self.ref_vessel, self.ref_kerbin)
        # Quaternions stay unit length under frame conversion
        self.assertAlmostEqual(1, norm(r1), places=5)
        r2 = self.sc.transform_rotation(r1, self.ref_kerbin, self.ref_vessel)
        # q and -q are the same rotation
        if r2[3] * r[3] < 0:
            r2 = tuple(-x for x in r2)
        self.assertAlmostEqual(r, r2, places=3)

    def test_transform_velocity_includes_rotational_velocity(self):
        # A point at rest on Kerbin's equator moves at the surface rotational
        # speed in the non-rotating frame
        radius = self.kerbin.equatorial_radius
        v = self.sc.transform_velocity(
            (radius, 0, 0), (0, 0, 0), self.ref_kerbin, self.ref_nr_kerbin
        )
        expected = radius * self.kerbin.rotational_speed
        self.assertAlmostEqual(expected, norm(v), places=2)

    def test_transform_velocity_same_reference_frame(self):
        vel = (1, 2, 3)
        ref = self.ref_vessel
        self.assertAlmostEqual(
            vel, self.sc.transform_velocity((0, 0, 0), vel, ref, ref)
        )
        self.assertAlmostEqual(
            vel, self.sc.transform_velocity((10, 20, 30), vel, ref, ref)
        )

    def test_transform_velocity_between_vessel_and_celestial_body(self):
        vel = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_vessel, self.ref_nr_kerbin
        )
        self.assertAlmostEqual(norm(vel), self.vessel.orbit.speed, places=3)

    def test_transform_velocity_between_vessel_and_celestial_bodies(self):
        v0 = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_vessel, self.ref_nr_kerbin
        )
        v1 = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_vessel, self.ref_nr_sun
        )
        v2 = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_nr_kerbin, self.ref_nr_sun
        )
        v3 = tuple(x - y for (x, y) in zip(v1, v2))
        self.assertAlmostEqual(norm(v0), norm(v3), places=3)

    def test_transform_velocity_between_celestial_bodies(self):
        v1 = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_nr_mun, self.ref_nr_kerbin
        )
        v2 = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_nr_kerbin, self.ref_nr_mun
        )
        self.assertAlmostEqual(self.mun.orbit.speed, norm(v1), places=3)
        self.assertAlmostEqual(self.mun.orbit.speed, norm(v2), places=3)
        self.assertAlmostEqual(v1, tuple(-x for x in v2), places=3)

        v1 = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_nr_kerbin, self.ref_nr_sun
        )
        v2 = self.sc.transform_velocity(
            (0, 0, 0), (0, 0, 0), self.ref_nr_sun, self.ref_nr_kerbin
        )
        self.assertAlmostEqual(self.kerbin.orbit.speed, norm(v1), places=3)
        self.assertAlmostEqual(self.kerbin.orbit.speed, norm(v2), places=3)
        self.assertAlmostEqual(v1, tuple(-x for x in v2), places=3)

    def test_transform_velocity_with_rotational_velocity(self):
        direction = 100000 + 600000
        vel = self.sc.transform_velocity(
            (direction, 0, 0), (0, 0, 0), self.ref_kerbin, self.ref_nr_kerbin
        )
        self.assertAlmostEqual(
            norm(vel), direction * self.kerbin.rotational_speed, places=3
        )

    def test_raycast_distance(self):
        vessel = self.sc.active_vessel
        ref_frame = vessel.reference_frame
        self.assertEqual(
            float("inf"), self.sc.raycast_distance((10, 0, 0), (1, 0, 0), ref_frame)
        )
        self.assertEqual(
            float("inf"), self.sc.raycast_distance((0, 10, 0), (0, 1, 0), ref_frame)
        )
        self.assertAlmostEqual(
            9.396297,
            self.sc.raycast_distance((-10, 0, 0), (1, 0, 0), ref_frame),
            places=2,
        )
        self.assertAlmostEqual(
            7.80, self.sc.raycast_distance((0, -10, 0), (0, 1, 0), ref_frame), places=2
        )

    def test_raycast_part(self):
        vessel = self.sc.active_vessel
        ref_frame = vessel.reference_frame
        self.assertEqual(None, self.sc.raycast_part((10, 0, 0), (1, 0, 0), ref_frame))
        self.assertEqual(None, self.sc.raycast_part((0, 10, 0), (0, 1, 0), ref_frame))
        part = self.sc.raycast_part((-10, 0, 0), (1, 0, 0), ref_frame)
        self.assertIsNotNone(part)
        self.assertEqual("fuelTank", part.name)  # FL-T400 Fuel Tank
        part = self.sc.raycast_part((0, -10, 0), (0, 1, 0), ref_frame)
        self.assertIsNotNone(part)
        self.assertEqual("liquidEngine2", part.name)  # LV-T45 "Swivel"


class RailsWarpTestBase(Mixin):
    sc: SpaceCenter
    maximum_rails_warp_factor: int
    rails_rates = [1, 5, 10, 50, 100, 1000, 10000, 100000]

    @classmethod
    def wait_for_free_fall(cls, vessel):
        # Setting the orbit leaves a g-force reading for a few frames, which blocks rails warp
        flight = vessel.flight()
        cls.wait_until(lambda: flight.g_force < 0.01, message="the g-force to settle")

    def wait_for_warp_rate(self, rate):
        # The game eases the warp rate to a new target over a second of game time
        self.wait_until(
            lambda: self.sc.warp_rate == rate,
            timeout=10,
            message="the warp rate to reach %g" % rate,
        )

    def test_can_rails_warp_at(self):
        for factor in range(0, self.maximum_rails_warp_factor + 1):
            self.assertTrue(self.sc.can_rails_warp_at(factor))
        self.assertFalse(self.sc.can_rails_warp_at(-1))
        self.assertFalse(self.sc.can_rails_warp_at(self.maximum_rails_warp_factor + 1))

    def test_maximum_rails_warp_factor(self):
        self.assertEqual(
            self.maximum_rails_warp_factor, self.sc.maximum_rails_warp_factor
        )

    def test_warp_to(self):
        ut = self.sc.ut + (30 * 60)  # 30 minutes in future
        self.sc.warp_to(ut)
        self.assertAlmostEqual(ut, self.sc.ut, delta=2)


class WarpTestBase(RailsWarpTestBase):
    vessel: Vessel | None
    landed: bool

    def test_no_warp(self):
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        self.assertEqual(0, self.sc.rails_warp_factor)
        self.assertEqual(0, self.sc.physics_warp_factor)
        self.assertEqual(1, self.sc.warp_rate)

    def test_rails_warp(self):
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        self.assertEqual(1, self.sc.warp_rate)
        for factor in range(1, self.maximum_rails_warp_factor + 1):
            self.sc.rails_warp_factor = factor
            self.wait_for_warp_rate(self.rails_rates[factor])
            self.assertEqual(self.sc.WarpMode.rails, self.sc.warp_mode)
            self.assertEqual(factor, self.sc.rails_warp_factor)
            self.assertEqual(0, self.sc.physics_warp_factor)

        self.sc.rails_warp_factor = 8
        self.wait(1)
        self.assertEqual(
            self.rails_rates[self.maximum_rails_warp_factor], self.sc.warp_rate
        )
        self.assertEqual(self.maximum_rails_warp_factor, self.sc.rails_warp_factor)
        self.sc.rails_warp_factor = 42
        self.wait(0.5)
        self.assertEqual(
            self.rails_rates[self.maximum_rails_warp_factor], self.sc.warp_rate
        )
        self.assertEqual(self.maximum_rails_warp_factor, self.sc.rails_warp_factor)

        self.sc.rails_warp_factor = 0
        self.wait_for_warp_rate(1)
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        self.assertEqual(0, self.sc.rails_warp_factor)
        self.assertEqual(0, self.sc.physics_warp_factor)

        self.sc.rails_warp_factor = -1
        self.wait(0.5)
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        self.assertEqual(0, self.sc.rails_warp_factor)
        self.assertEqual(0, self.sc.physics_warp_factor)
        self.assertEqual(1, self.sc.warp_rate)

    def test_rails_warp_with_active_engine(self):
        if not self.landed:
            self.vessel.control.throttle = 1
            for engine in self.vessel.parts.engines:
                engine.active = True
            self.wait()
            self.assertEqual(0, self.sc.maximum_rails_warp_factor)
            self.vessel.control.throttle = 0
            for engine in self.vessel.parts.engines:
                engine.active = False
            self.wait(1)
            self.assertEqual(
                self.maximum_rails_warp_factor, self.sc.maximum_rails_warp_factor
            )

    def test_physics_warp(self):
        rates = [1, 2, 3, 4]
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        for factor in range(1, 4):
            self.sc.physics_warp_factor = factor
            self.wait_for_warp_rate(rates[factor])
            self.assertEqual(self.sc.WarpMode.physics, self.sc.warp_mode)
            self.assertEqual(0, self.sc.rails_warp_factor)
            self.assertEqual(factor, self.sc.physics_warp_factor)

        self.sc.physics_warp_factor = 4
        self.wait(0.5)
        self.assertEqual(rates[3], self.sc.warp_rate)
        self.assertEqual(3, self.sc.physics_warp_factor)
        self.sc.physics_warp_factor = 42
        self.wait(0.5)
        self.assertEqual(rates[3], self.sc.warp_rate)
        self.assertEqual(3, self.sc.physics_warp_factor)

        self.sc.physics_warp_factor = 0
        self.wait_for_warp_rate(1)
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        self.assertEqual(0, self.sc.rails_warp_factor)
        self.assertEqual(0, self.sc.physics_warp_factor)

    def test_switch_mode(self):
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        self.sc.rails_warp_factor = 2
        self.wait_for_warp_rate(10)
        self.assertEqual(self.sc.WarpMode.rails, self.sc.warp_mode)
        self.sc.physics_warp_factor = 2
        self.wait_for_warp_rate(3)
        self.assertEqual(self.sc.WarpMode.physics, self.sc.warp_mode)
        self.sc.rails_warp_factor = 0
        self.wait_for_warp_rate(1)
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)


class TestWarpOnLaunchpad(WarpTestBase, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("Basic")
        cls.sc = cls.connect().space_center
        cls.maximum_rails_warp_factor = 7
        cls.landed = True

    def test_warp_to_long(self):
        ut = self.sc.ut + (100 * 60 * 60)  # 100 hours in future
        self.sc.warp_to(ut)
        self.assertAlmostEqual(ut, self.sc.ut, delta=2)


class TestWarpInOrbit(WarpTestBase, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("Basic")
        cls.set_circular_orbit("Kerbin", 200000)
        cls.sc = cls.connect().space_center
        cls.wait_for_free_fall(cls.vessel)
        # The periapsis is above the atmosphere, so the altitude limits do not apply
        cls.maximum_rails_warp_factor = 7
        cls.landed = False

    def test_a_warp_stops_when_its_client_disconnects(self):
        conn = self.connect(use_cached=False)
        target = self.sc.ut + 24 * 60 * 60
        thread = threading.Thread(target=self.warp_until_closed, args=(conn, target))
        thread.start()
        try:
            self.wait_until(lambda: self.sc.warp_rate > 1, message="the warp to start")
        finally:
            conn.close()
            thread.join(timeout=10)
        self.wait_for_warp_rate(1)
        self.assertLess(self.sc.ut, target)

    @staticmethod
    def warp_until_closed(conn, target):
        try:
            conn.space_center.warp_to(target)
        except Exception:  # The connection closes during the call
            pass

    def test_a_stream_of_warp_to_is_refused(self):
        with self.assertRaises(RuntimeError) as caught:
            self.connect().add_stream(self.sc.warp_to, self.sc.ut + 60)
        self.assertIn("is an operation", str(caught.exception))
        self.assertEqual(1, self.sc.warp_rate)


class TestWarpInOrbitThroughAtmosphere(RailsWarpTestBase, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.launch("Basic")
        # At the 200 km apoapsis of an orbit with a 60 km periapsis
        radius = 600000
        apoapsis = radius + 200000
        periapsis = radius + 60000
        semi_major_axis = (apoapsis + periapsis) / 2
        eccentricity = (apoapsis - periapsis) / (apoapsis + periapsis)
        cls.sc = cls.connect().space_center
        cls.set_orbit(
            "Kerbin", semi_major_axis, eccentricity, 0, 0, 0, math.pi, cls.sc.ut
        )
        cls.wait_for_free_fall(cls.sc.active_vessel)
        # Kerbin's altitude limit for factor 5 is 240 km
        cls.maximum_rails_warp_factor = 4

    def test_warp_to(self):
        ut = self.sc.ut + 60
        self.sc.warp_to(ut)
        self.assertAlmostEqual(ut, self.sc.ut, delta=2)


class TestWarpInSpace(WarpTestBase, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("Basic")
        cls.set_circular_orbit("Kerbin", 700000)
        cls.sc = cls.connect().space_center
        cls.wait_for_free_fall(cls.vessel)
        cls.maximum_rails_warp_factor = 7
        cls.landed = False


class WarpOutsideFlightTestBase(RailsWarpTestBase):
    scene_name: str

    @classmethod
    def setUpClass(cls):
        cls.new_save()
        conn = cls.connect()
        cls._set_game_scene(getattr(conn.krpc.GameScene, cls.scene_name))
        cls.sc = conn.space_center
        cls.maximum_rails_warp_factor = 7

    def test_no_warp(self):
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)
        self.assertEqual(0, self.sc.rails_warp_factor)
        self.assertEqual(0, self.sc.warp_factor)
        self.assertEqual(1, self.sc.warp_rate)

    def test_rails_warp(self):
        for factor in range(1, self.maximum_rails_warp_factor + 1):
            self.sc.rails_warp_factor = factor
            self.wait_for_warp_rate(self.rails_rates[factor])
            self.assertEqual(self.sc.WarpMode.rails, self.sc.warp_mode)
            self.assertEqual(factor, self.sc.rails_warp_factor)
            self.assertEqual(factor, self.sc.warp_factor)
        self.sc.rails_warp_factor = 42
        self.wait(0.5)
        self.assertEqual(self.maximum_rails_warp_factor, self.sc.rails_warp_factor)
        self.sc.rails_warp_factor = 0
        self.wait_for_warp_rate(1)
        self.assertEqual(self.sc.WarpMode.none, self.sc.warp_mode)

    def test_physics_warp_is_flight_only(self):
        self.assertRaises(RuntimeError, getattr, self.sc, "physics_warp_factor")
        self.assertRaises(RuntimeError, setattr, self.sc, "physics_warp_factor", 1)


class TestWarpInSpaceCenter(WarpOutsideFlightTestBase, TestCase):
    scene_name = "space_center"


class TestWarpInTrackingStation(WarpOutsideFlightTestBase, TestCase):
    scene_name = "tracking_station"


class TestRevertToLaunch(TestCase):
    # Regression for RevertToLaunch returning before the scene reload had settled. A
    # client reading vessel data on its next call saw the vessel as it was before the
    # revert, and a placeholder mass for every part.

    @classmethod
    def setUpClass(cls):
        cls.launch("Basic")
        cls.sc = cls.connect().space_center

    def test_the_vessel_is_settled_when_the_call_returns(self):
        vessel = self.sc.active_vessel
        masses = sorted(round(part.mass) for part in vessel.parts.all)

        # Fly for a few seconds, so that the state to revert from differs from the launch
        # state in situation, mission elapsed time and the mass of the fuel tank.
        vessel.control.throttle = 1
        vessel.control.activate_next_stage()
        self.wait_until(lambda: vessel.met > 5, message="the vessel to fly")

        self.assertTrue(self.sc.can_revert_to_launch)
        self.sc.revert_to_launch()

        # Read on the calls straight after the revert, with nothing waiting on the reload.
        vessel = self.sc.active_vessel
        self.assertEqual(self.sc.VesselSituation.pre_launch, vessel.situation)
        self.assertLess(vessel.met, 1)
        self.assertEqual(masses, sorted(round(part.mass) for part in vessel.parts.all))


class TestSpaceCenterCareer(TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save("krpctest_career", always_load=True)
        cls.sc = cls.connect().space_center

    def test_game_mode(self):
        self.assertEqual(self.sc.GameMode.career, self.sc.game_mode)

    def test_career_parameters(self):
        self.assertAlmostEqual(7, self.sc.science, places=3)
        self.assertAlmostEqual(100352.04, self.sc.funds, places=3)
        self.assertAlmostEqual(9, self.sc.reputation, places=3)


if __name__ == "__main__":
    unittest.main()
