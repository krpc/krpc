from __future__ import annotations

import math
import unittest
from typing import TYPE_CHECKING

from krpctools.game.ksp import Mixin, TestCase

if TYPE_CHECKING:
    from krpc.ksp.debug import Debug
    from krpc.ksp.spacecenter import CelestialBody, SpaceCenter


class SpawnMixin(Mixin):
    debug_service: Debug
    space_center: SpaceCenter
    kerbin: CelestialBody

    # Elements of an orbit around Kerbin, far outside the active vessel's physics range
    elements = (
        20000000,
        0.1,
        math.radians(10),
        math.radians(20),
        math.radians(30),
        1.5,
    )

    @classmethod
    def set_up(cls):
        conn = cls.connect()
        cls.debug_service = conn.debug
        cls.space_center = conn.space_center
        cls.kerbin = cls.space_center.bodies["Kerbin"]

    def spawn_asteroid(self, size_class):
        return self.debug_service.spawn_asteroid(
            self.kerbin, *self.elements, self.space_center.ut, size_class
        )

    def spawn_comet(self, size_class, comet_type):
        return self.debug_service.spawn_comet(
            self.kerbin, *self.elements, self.space_center.ut, size_class, comet_type
        )

    def check_orbit(self, vessel):
        orbit = vessel.orbit
        self.assertEqual(self.kerbin, orbit.body)
        self.assertAlmostEqual(self.elements[0], orbit.semi_major_axis, delta=1)
        self.assertAlmostEqual(self.elements[1], orbit.eccentricity, places=6)
        self.assertRadiansAlmostEqual(self.elements[2], orbit.inclination, places=6)
        self.assertRadiansAlmostEqual(
            self.elements[3], orbit.longitude_of_ascending_node, places=6
        )
        self.assertRadiansAlmostEqual(
            self.elements[4], orbit.argument_of_periapsis, places=6
        )

    def test_spawn_asteroid(self):
        asteroid = self.spawn_asteroid(self.space_center.SpaceObjectSizeClass.c)
        self.assertEqual(self.space_center.VesselType.space_object, asteroid.type)
        self.check_orbit(asteroid)

    def test_spawn_comet(self):
        comet = self.spawn_comet(self.space_center.SpaceObjectSizeClass.f, "short")
        self.assertEqual(self.space_center.VesselType.space_object, comet.type)
        self.check_orbit(comet)

    def test_spawn_comet_unknown_type(self):
        with self.assertRaisesRegex(ValueError, "No comet type named 'unknown'"):
            self.spawn_comet(self.space_center.SpaceObjectSizeClass.f, "unknown")


class TestDebugSpawn(SpawnMixin, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.remove_other_vessels()
        cls.set_up()

    @classmethod
    def tearDownClass(cls):
        cls.remove_other_vessels()

    def test_spawn_hyperbolic(self):
        # The sign of the semi-major axis comes from the eccentricity, as in SetOrbit
        asteroid = self.debug_service.spawn_asteroid(
            self.kerbin,
            20000000,
            1.5,
            0,
            0,
            0,
            0,
            self.space_center.ut,
            self.space_center.SpaceObjectSizeClass.a,
        )
        orbit = asteroid.orbit
        self.assertAlmostEqual(1.5, orbit.eccentricity, places=6)
        self.assertAlmostEqual(-20000000, orbit.semi_major_axis, delta=1)


class TestDebugSpawnTrackingStation(SpawnMixin, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.remove_other_vessels()
        cls.set_up()
        cls._set_game_scene(cls.connect().krpc.GameScene.tracking_station)

    @classmethod
    def tearDownClass(cls):
        cls._set_game_scene(cls.connect().krpc.GameScene.space_center)


if __name__ == "__main__":
    unittest.main()
