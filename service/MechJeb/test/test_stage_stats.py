import math
import unittest

from service.MechJeb.test.mechjeb_test_case import MechJebTestCase

# The standard gravity MechJeb uses, in m/s^2
G0 = 9.80665


class StageStatsTestCase(MechJebTestCase):
    def assert_close(self, expected, actual):
        self.assertAlmostEqual(expected, actual, delta=abs(expected) * 0.01)

    def check_segments(self, segments):
        """The segments are consistent with each other, and describe the vessel now."""
        self.assertGreater(len(segments), 0)
        self.assertAlmostEqual(self.vessel.mass, segments[-1].start_mass, delta=1)
        stages = [segment.stage for segment in segments]
        self.assertEqual(sorted(stages), stages)
        start_time = 0
        end_mass = segments[-1].start_mass
        for segment in reversed(segments):
            self.assertAlmostEqual(start_time, segment.start_time, places=3)
            self.assertAlmostEqual(
                end_mass - segment.staged_mass, segment.start_mass, places=3
            )
            self.assertGreaterEqual(segment.start_mass, segment.end_mass)
            self.assertGreaterEqual(segment.spool_up_time, 0)
            self.assertAlmostEqual(
                segment.specific_impulse
                * G0
                * math.log(segment.start_mass / segment.end_mass),
                segment.delta_v,
                places=2,
            )
            start_time += segment.burn_time
            end_mass = segment.end_mass


class InOrbitTestCase(StageStatsTestCase):
    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.set_circular_orbit("Kerbin", 100000)
        cls.wait_until(lambda: cls.mj.ready)


class TestStageStatsLaunchPad(StageStatsTestCase):
    craft = "Vessel"

    def test_segments(self):
        stats = self.mj.stage_stats
        self.check_segments(stats.vacuum)
        self.check_segments(stats.atmosphere)

    def test_atmosphere(self):
        engine = self.vessel.parts.engines[0]
        stats = self.mj.stage_stats
        vacuum = first_burning_segment(stats.vacuum)
        atmosphere = first_burning_segment(stats.atmosphere)
        self.assert_close(engine.max_vacuum_thrust, vacuum.thrust)
        self.assert_close(engine.max_thrust, atmosphere.thrust)
        self.assertLess(atmosphere.thrust, vacuum.thrust)
        self.assertLess(atmosphere.delta_v, vacuum.delta_v)


class TestStageStatsInOrbit(InOrbitTestCase):
    """A vessel with one engine, which is not activated, and RCS thrusters."""

    craft = "Vessel"

    def test_segments(self):
        stats = self.mj.stage_stats
        self.check_segments(stats.vacuum)
        self.check_segments(stats.atmosphere)

    def test_ut(self):
        before = self.sc.ut
        ut = self.mj.stage_stats.ut
        self.assertGreaterEqual(ut, before)
        self.assertLessEqual(ut, self.sc.ut)

    def test_engine(self):
        engine = self.vessel.parts.engines[0]
        segment = first_burning_segment(self.mj.stage_stats.vacuum)
        self.assertEqual(engine.part.stage, segment.stage)
        self.assert_close(engine.max_vacuum_thrust, segment.thrust)
        self.assert_close(engine.vacuum_specific_impulse, segment.specific_impulse)
        self.assert_close(
            (segment.start_mass - segment.end_mass)
            * engine.vacuum_specific_impulse
            * G0
            / engine.max_vacuum_thrust,
            segment.burn_time,
        )

    def test_delta_v(self):
        segments = self.mj.stage_stats.vacuum
        self.assert_close(
            self.vessel.vacuum_delta_v, sum(segment.delta_v for segment in segments)
        )

    def test_coast(self):
        # The engine is not activated, so the first segment has no thrust
        segment = self.mj.stage_stats.vacuum[-1]
        self.assertEqual(0, segment.thrust)
        self.assertEqual(0, segment.delta_v)
        self.assertEqual(0, segment.spool_up_time)

    def test_rcs(self):
        thrusters = self.vessel.parts.rcs
        resources = self.vessel.resources
        propellant = resources.amount("MonoPropellant") * resources.density(
            "MonoPropellant"
        )
        segment = first_burning_segment(self.mj.stage_stats.vacuum)
        self.assert_close(
            sum(rcs.max_vacuum_thrust for rcs in thrusters), segment.rcs_thrust
        )
        self.assert_close(
            thrusters[0].vacuum_specific_impulse, segment.rcs_specific_impulse
        )
        self.assert_close(propellant, segment.rcs_propellant_mass)
        self.assert_close(
            segment.rcs_specific_impulse
            * G0
            * math.log(segment.start_mass / (segment.start_mass - propellant)),
            segment.rcs_start_delta_v,
        )
        # The vessel is lighter at the end of the burn
        self.assertGreater(segment.rcs_end_delta_v, segment.rcs_start_delta_v)
        self.assertGreater(segment.rcs_burn_time, 0)


class StagingTestCase(InOrbitTestCase):
    craft = "Staging"

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.vessel.control.throttle = 0


class TestStageStatsStaging(StagingTestCase):
    def test_staging(self):
        control = self.vessel.control
        self.check_segments(self.mj.stage_stats.vacuum)
        debris = []
        while not debris and control.current_stage > 0:
            debris = control.activate_next_stage()
            segments = self.mj.stage_stats.vacuum
            self.assertEqual(control.current_stage, segments[-1].stage)
            self.check_segments(segments)
        self.assertGreater(len(debris), 0)


class TestStageStatsSplitStage(StagingTestCase):
    def test_engines_burning_out_apart(self):
        # Four engines with a tank each, dropped together. Two at half thrust burn for
        # twice as long
        engines = [
            engine
            for engine in self.vessel.parts.engines
            if engine.part.name == "liquidEngine"
        ]
        self.assertEqual(4, len(engines))
        for engine in engines[:2]:
            engine.thrust_limit = 0.5
        segments = self.mj.stage_stats.vacuum
        self.check_segments(segments)
        burning = [segment for segment in segments if segment.delta_v > 0]
        self.assertTrue(
            any(
                first.stage == second.stage and first.thrust > second.thrust
                for second, first in zip(burning, burning[1:])
            )
        )


def first_burning_segment(segments):
    """The next segment to have delta-v, the first one a burn uses."""
    return next(segment for segment in reversed(segments) if segment.delta_v > 0)


if __name__ == "__main__":
    unittest.main()
