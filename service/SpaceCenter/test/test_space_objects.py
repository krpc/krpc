from __future__ import annotations

import math
import unittest
from typing import TYPE_CHECKING

from krpctools.game.ksp import Mixin, TestCase

if TYPE_CHECKING:
    from krpc.ksp.debug import Debug
    from krpc.ksp.spacecenter import CelestialBody, SpaceCenter, Vessel

# Elements of an orbit around Kerbin, far outside the active vessel's physics range
ELEMENTS = (20000000, 0.1, 0, 0, 0, 0)


def spawn_asteroid(debug: Debug, space_center: SpaceCenter, size_class=None) -> Vessel:
    if size_class is None:
        size_class = space_center.SpaceObjectSizeClass.c
    return debug.spawn_asteroid(
        space_center.bodies["Kerbin"], *ELEMENTS, space_center.ut, size_class
    )


class SpaceObjectsMixin(Mixin):
    debug_service: Debug
    space_center: SpaceCenter
    kerbin: CelestialBody

    @classmethod
    def set_up(cls):
        conn = cls.connect()
        cls.debug_service = conn.debug
        cls.space_center = conn.space_center
        cls.kerbin = cls.space_center.bodies["Kerbin"]

    def spawn_asteroid(self, size_class=None) -> Vessel:
        return spawn_asteroid(self.debug_service, self.space_center, size_class)

    def spawn_comet(self, size_class, comet_type) -> Vessel:
        return self.debug_service.spawn_comet(
            self.kerbin, *ELEMENTS, self.space_center.ut, size_class, comet_type
        )

    def test_space_objects(self):
        asteroid = self.spawn_asteroid()
        comet = self.spawn_comet(self.space_center.SpaceObjectSizeClass.f, "short")
        space_objects = self.space_center.space_objects
        self.assertIn(asteroid, space_objects)
        self.assertIn(comet, space_objects)
        vessels = self.space_center.vessels
        self.assertNotIn(asteroid, vessels)
        self.assertNotIn(comet, vessels)

    def test_asteroid(self):
        size_class = self.space_center.SpaceObjectSizeClass.d
        asteroid = self.spawn_asteroid(size_class)
        space_object = asteroid.space_object
        assert space_object is not None
        self.assertEqual(asteroid, space_object.vessel)
        self.assertEqual(self.space_center.SpaceObjectKind.asteroid, space_object.kind)
        self.assertEqual(size_class, space_object.size_class)
        self.assertIsNone(space_object.comet_type)

    def test_comet(self):
        size_class = self.space_center.SpaceObjectSizeClass.g
        comet = self.spawn_comet(size_class, "long")
        space_object = comet.space_object
        assert space_object is not None
        self.assertEqual(comet, space_object.vessel)
        self.assertEqual(self.space_center.SpaceObjectKind.comet, space_object.kind)
        self.assertEqual(size_class, space_object.size_class)
        self.assertEqual("long", space_object.comet_type)

    def test_largest_size_class(self):
        # Only interstellar comets reach class I
        size_class = self.space_center.SpaceObjectSizeClass.i
        space_object = self.spawn_comet(size_class, "interstellar").space_object
        assert space_object is not None
        self.assertEqual(size_class, space_object.size_class)

    def test_untracked(self):
        space_object = self.spawn_asteroid().space_object
        assert space_object is not None
        self.assertFalse(space_object.tracked)
        self.assertGreater(space_object.time_to_signal_loss, 0)
        self.assertFalse(math.isinf(space_object.time_to_signal_loss))
        self.assertGreater(space_object.signal_strength, 0)
        self.assertLessEqual(space_object.signal_strength, 1)

    def test_start_and_stop_tracking(self):
        space_object = self.spawn_asteroid().space_object
        assert space_object is not None
        space_object.start_tracking()
        self.assertTrue(space_object.tracked)
        self.assertTrue(math.isnan(space_object.time_to_signal_loss))
        self.assertGreater(space_object.signal_strength, 0)
        self.assertLessEqual(space_object.signal_strength, 1)

        space_object.stop_tracking()
        self.assertFalse(space_object.tracked)
        # The signal fades from the time tracking stopped, so the time of signal loss is
        # fixed while the game time advances
        ut = self.space_center.ut
        signal_loss = ut + space_object.time_to_signal_loss
        self.assertGreater(signal_loss, ut)
        self.wait_game_time(1)
        ut = self.space_center.ut
        self.assertAlmostEqual(
            signal_loss, ut + space_object.time_to_signal_loss, delta=0.5
        )

    def test_stop_tracking_untracked(self):
        space_object = self.spawn_asteroid().space_object
        assert space_object is not None
        ut = self.space_center.ut
        signal_loss = ut + space_object.time_to_signal_loss
        # The game would restart the fade, moving the time of signal loss on by the wait
        self.wait_game_time(5)
        space_object.stop_tracking()
        self.assertFalse(space_object.tracked)
        ut = self.space_center.ut
        self.assertAlmostEqual(
            signal_loss, ut + space_object.time_to_signal_loss, delta=0.5
        )

    def test_tracking_needs_a_space_object(self):
        asteroid = self.spawn_asteroid()
        space_object = asteroid.space_object
        assert space_object is not None
        asteroid.type = self.space_center.VesselType.probe
        with self.assertRaisesRegex(RuntimeError, "not an asteroid or comet"):
            space_object.start_tracking()
        with self.assertRaisesRegex(RuntimeError, "not an asteroid or comet"):
            space_object.stop_tracking()

    def test_comet_name(self):
        # The game names a comet once it is tracked
        comet = self.spawn_comet(self.space_center.SpaceObjectSizeClass.f, "short")
        self.assertEqual("UnknownComet", comet.name)
        space_object = comet.space_object
        assert space_object is not None
        space_object.start_tracking()
        self.assertNotEqual("UnknownComet", comet.name)


class TestSpaceObjects(SpaceObjectsMixin, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.remove_other_vessels()
        cls.set_up()

    @classmethod
    def tearDownClass(cls):
        cls.remove_other_vessels()

    def test_vessel_is_not_a_space_object(self):
        vessel = self.space_center.active_vessel
        assert vessel is not None
        self.assertIsNone(vessel.space_object)
        self.assertNotIn(vessel, self.space_center.space_objects)


class TestSpaceObjectsTrackingStation(SpaceObjectsMixin, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.remove_other_vessels()
        cls.set_up()
        cls._set_game_scene(cls.connect().krpc.GameScene.tracking_station)

    @classmethod
    def tearDownClass(cls):
        cls._set_game_scene(cls.connect().krpc.GameScene.space_center)


class TestSpaceObjectsCareer(TestCase):
    @classmethod
    def setUpClass(cls):
        cls.new_save("krpctest_career", always_load=True)
        conn = cls.connect()
        cls.space_center = conn.space_center
        asteroid = spawn_asteroid(conn.debug, cls.space_center)
        cls.space_object = asteroid.space_object

    def test_start_tracking_needs_tracking_station_upgrade(self):
        # The save's tracking station is at its lowest level
        with self.assertRaisesRegex(RuntimeError, "tracking station must be upgraded"):
            self.space_object.start_tracking()
        self.assertFalse(self.space_object.tracked)

    def test_stop_tracking(self):
        self.space_object.stop_tracking()
        self.assertFalse(self.space_object.tracked)


if __name__ == "__main__":
    unittest.main()
